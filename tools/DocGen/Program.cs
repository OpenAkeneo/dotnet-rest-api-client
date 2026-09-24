// DocGen — generates the LLM-facing API documentation (llms.txt + docs/api/*.md) from the
// COMPILED library surface (reflection + the compiler-produced XML doc file), so the docs
// cannot drift from what actually ships. Hand-written context lives in docs/api/_fragments/
// and is merged in. Run via: dotnet run --project tools/DocGen -- <repo-root>
// Regenerating and committing the output is a release-gate step (guidelines/TESTING.md §5).
//
// Since 0.10.0 the documented surface is the AkeneoClient facade: one page per root resource
// (client.Products, client.Attributes, …) discovered by walking the resource/handle graph,
// plus a core page (AkeneoClient, Page<T>, queries, values, DI), the transport page, and a
// generated migration page mapping every [Obsolete] AkeneoContext method to its replacement.

using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using OpenAkeneo.RestApiClient;

var repoRoot = args.Length > 0 ? Path.GetFullPath(args[0]) : FindRepoRoot();
var libDir = Path.Combine(repoRoot, "OpenAkeneo.RestApiClient");
var fragmentsDir = Path.Combine(repoRoot, "docs", "api", "_fragments");
var outDocsDir = Path.Combine(repoRoot, "docs", "api");
var outLlms = Path.Combine(repoRoot, "llms.txt");

const string RawBaseUrl = "https://raw.githubusercontent.com/OpenAkeneo/dotnet-rest-api-client/main";

var assembly = typeof(AkeneoClient).Assembly;
var xmlDocPath = Path.ChangeExtension(assembly.Location, ".xml");
var xmlDocs = XmlDocs.Load(xmlDocPath);
var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]
              ?? assembly.GetName().Version?.ToString(3) ?? "0.0.0";

// ---------------------------------------------------------------------------
// 1. Page model: the core page's explicit type set, then one page per
//    AkeneoClient root resource, each claiming the facade types reachable
//    from it (handles, accessors) that no earlier page owns.
// ---------------------------------------------------------------------------
var coreTypes = new[]
{
    typeof(AkeneoClient),
    typeof(IAkeneoClientFactory), typeof(AkeneoClientServiceCollectionExtensions),
    typeof(Page<>), typeof(BulkResult),
    typeof(ListQuery), typeof(SearchListQuery), typeof(AttributeQuery), typeof(CategoryQuery),
    typeof(ProductQuery), typeof(MediaFileQuery), typeof(RecordQuery), typeof(AssetQuery),
    typeof(WorkflowTaskQuery), typeof(RuleQuery),
    typeof(Value), typeof(ValueData), typeof(AttributeValue), typeof(PriceValue), typeof(ProductValuesExtensions),
    typeof(MediaTarget), typeof(Feature),
    typeof(AkeneoAsyncEnumerableExtensions)
};

var claimed = new HashSet<Type>(coreTypes);
var pages = new List<(string Title, string FileName, List<Type> Types)>
{
    ("Client & core types", "client.md", coreTypes.ToList())
};

var rootProperties = typeof(AkeneoClient)
    .GetProperties(BindingFlags.Public | BindingFlags.Instance)
    .Where(p => p.PropertyType.Assembly == assembly
                && p.PropertyType.Namespace == "OpenAkeneo.RestApiClient"
                && p.PropertyType.IsClass)
    .OrderBy(p => p.MetadataToken)
    .ToList();

foreach (var root in rootProperties)
{
    var types = new List<Type>();
    var queue = new Queue<Type>();
    queue.Enqueue(root.PropertyType);
    while (queue.Count > 0)
    {
        var type = queue.Dequeue();
        if (!claimed.Add(type))
            continue;
        types.Add(type);
        foreach (var reachable in ReachableFacadeTypes(type, assembly))
            queue.Enqueue(reachable);
    }
    if (types.Count > 0)
        pages.Add((root.Name, ToKebab(root.Name) + ".md", types));
}

// ---------------------------------------------------------------------------
// 2. Clear previously generated pages (the page set changes across releases),
//    then emit the facade pages.
// ---------------------------------------------------------------------------
Directory.CreateDirectory(outDocsDir);

// migration.md is generated from [Obsolete] messages that the flat surface does not carry
// yet (see the migration section below). Hold its current contents across the sweep so a
// build that cannot regenerate it restores it rather than dropping it.
var migrationFile = Path.Combine(outDocsDir, "migration.md");
var preservedMigration = File.Exists(migrationFile) ? File.ReadAllText(migrationFile) : null;

foreach (var stale in Directory.GetFiles(outDocsDir, "*.md"))
    File.Delete(stale);

var pageIndex = new List<(string Title, string FileName, List<string> Members)>();

foreach (var (title, fileName, types) in pages)
{
    var sb = new StringBuilder();
    var members = new List<string>();
    sb.AppendLine($"# {title} — OpenAkeneo.RestApiClient");
    sb.AppendLine();
    sb.AppendLine(fileName == "client.md"
        ? "The `AkeneoClient` facade root and the shared building blocks every resource uses."
        : $"The `client.{title}` resource: reach entities through handles/indexers and call the verbs on them.");
    sb.AppendLine("All async methods accept an optional trailing `CancellationToken ct` and throw");
    sb.AppendLine($"`AkeneoApiException` on non-success responses. Generated from the compiled v{version} surface — do not edit by hand.");
    AppendFragment(sb, fragmentsDir, Path.GetFileNameWithoutExtension(fileName));
    sb.AppendLine();

    foreach (var type in types)
        RenderType(sb, type, xmlDocs, members);

    WriteNormalized(Path.Combine(outDocsDir, fileName), sb.ToString());
    pageIndex.Add((title, fileName, members.Distinct().ToList()));
}

// Transport page (IAkeneoRestApiService).
{
    var serviceMethods = typeof(IAkeneoRestApiService)
        .GetMethods(BindingFlags.Public | BindingFlags.Instance)
        .Where(m => !m.IsSpecialName)
        .OrderBy(m => m.Name, StringComparer.Ordinal).ThenBy(m => m.GetParameters().Length)
        .ToList();

    var sb = new StringBuilder();
    sb.AppendLine("# Transport (IAkeneoRestApiService) — OpenAkeneo.RestApiClient");
    sb.AppendLine();
    sb.AppendLine("The low-level HTTP service underneath `AkeneoClient` (reachable via `client.Service`).");
    sb.AppendLine("Use it as an escape hatch for raw calls; token management, retries and 401 refresh apply");
    sb.AppendLine("automatically. Generated from the compiled v" + version + " surface — do not edit by hand.");
    AppendFragment(sb, fragmentsDir, "transport");
    sb.AppendLine();
    foreach (var method in serviceMethods)
        RenderMethod(sb, method, xmlDocs, "##");
    WriteNormalized(Path.Combine(outDocsDir, "transport.md"), sb.ToString());
    pageIndex.Add(("Transport", "transport.md", serviceMethods.Select(m => m.Name).Distinct().ToList()));
}

// ---------------------------------------------------------------------------
// 3. Migration page: every [Obsolete] AkeneoContext method → its replacement,
//    generated from the attribute messages so the map cannot drift.
// ---------------------------------------------------------------------------
{
    // Domain grouping comes from a light source scan (reflection cannot recover source files).
    var methodRegex = new Regex(@"^\s*public\s+(?:async\s+)?[^(=\n]*?\s(\w+)\s*\(", RegexOptions.Multiline);
    var domainOf = new Dictionary<string, (string Domain, int Order)>();
    foreach (var file in Directory.GetFiles(libDir, "AkeneoContext*.cs"))
    {
        var name = Path.GetFileNameWithoutExtension(file);
        var domain = name == "AkeneoContext" ? "Client" : name["AkeneoContext.".Length..];
        var source = File.ReadAllText(file);
        foreach (Match m in methodRegex.Matches(source))
            domainOf.TryAdd(m.Groups[1].Value, (domain, m.Index));
    }

    var obsoleteMethods = typeof(AkeneoContext)
        .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
        .Select(m => (Method: m, Attr: m.GetCustomAttribute<ObsoleteAttribute>()))
        .Where(x => x.Attr?.Message is not null)
        .ToList();

    // The replacement column is sourced from [Obsolete] messages. The flat surface is
    // deliberately NOT [Obsolete] yet (see CHANGELOG 0.10.0: it gets one full release cycle
    // before any migration nudge), so on a normal build that reflection finds nothing. A
    // generated-from-nothing page would silently destroy the committed 257-row map, so when
    // there is nothing to generate the existing page is preserved verbatim instead.
    var migrationPath = Path.Combine(outDocsDir, "migration.md");
    if (obsoleteMethods.Count == 0)
    {
        if (preservedMigration is not null)
        {
            File.WriteAllText(migrationPath, preservedMigration);
            var preservedNames = PreservedMigrationMethodNames(preservedMigration);
            Console.WriteLine($"Migration map: no [Obsolete] flat methods — preserved the committed migration.md ({preservedNames.Count} methods).");
            pageIndex.Add(("Migration (flat → facade)", "migration.md", preservedNames));
        }
        else
        {
            Console.WriteLine("Migration map: no [Obsolete] flat methods and no existing migration.md — page skipped.");
        }
    }
    else
    {

    var sb = new StringBuilder();
    sb.AppendLine("# Migrating from AkeneoContext to AkeneoClient — OpenAkeneo.RestApiClient");
    sb.AppendLine();
    sb.AppendLine("The flat `AkeneoContext` surface delegates into the `AkeneoClient` facade. It stays");
    sb.AppendLine("available and is not `[Obsolete]`, but it is frozen — new capabilities land on the");
    sb.AppendLine("facade only. This table maps every flat method to its replacement, generated from the");
    sb.AppendLine($"compiled v{version} `[Obsolete]` messages — do not edit by hand.");
    AppendFragment(sb, fragmentsDir, "migration");
    sb.AppendLine();

    foreach (var group in obsoleteMethods
        .GroupBy(x => domainOf.TryGetValue(x.Method.Name, out var d) ? d.Domain : "Client")
        .OrderBy(g => g.Key, StringComparer.Ordinal))
    {
        sb.AppendLine($"## {Title(group.Key)}");
        sb.AppendLine();
        sb.AppendLine("| AkeneoContext (0.x, `[Obsolete]`) | AkeneoClient replacement (`Client` = `context.Client` or your `AkeneoClient`) |");
        sb.AppendLine("|---|---|");
        foreach (var (method, attr) in group
            .OrderBy(x => domainOf.TryGetValue(x.Method.Name, out var d) ? d.Order : int.MaxValue)
            .ThenBy(x => x.Method.GetParameters().Length))
        {
            var replacement = attr!.Message!;
            replacement = Regex.Replace(replacement, @"^Use\s+", "");
            replacement = Regex.Replace(replacement, @";\s*the flat surface is legacy.*$", "");
            sb.AppendLine($"| `{ShortSignature(method)}` | `{replacement}` |");
        }
        sb.AppendLine();
    }

    WriteNormalized(migrationPath, sb.ToString());
    pageIndex.Add(("Migration (flat → facade)", "migration.md",
        obsoleteMethods.Select(x => x.Method.Name).Distinct().ToList()));
    Console.WriteLine($"Migration map: {obsoleteMethods.Count} obsolete flat methods.");

    }
}

// ---------------------------------------------------------------------------
// 4. Emit llms.txt: hand-written header + generated index.
// ---------------------------------------------------------------------------
{
    var sb = new StringBuilder();
    var header = Path.Combine(fragmentsDir, "llms-header.md");
    sb.AppendLine(File.ReadAllText(header).Replace("{VERSION}", version).TrimEnd());
    sb.AppendLine();
    sb.AppendLine("## API reference by resource");
    sb.AppendLine();
    sb.AppendLine("Each page lists every type and member with exact signatures, purpose and gotchas.");
    sb.AppendLine("Grep the member name inside the page. Raw URLs resolve without authentication.");
    sb.AppendLine();
    foreach (var (title, fileName, members) in pageIndex.OrderBy(d => d.FileName, StringComparer.Ordinal))
    {
        sb.AppendLine($"### [{title}]({RawBaseUrl}/docs/api/{fileName})");
        sb.AppendLine();
        sb.AppendLine(string.Join(", ", members.Select(m => $"`{m}`")));
        sb.AppendLine();
    }
    sb.AppendLine("---");
    sb.AppendLine($"Generated by tools/DocGen from the compiled v{version} assembly. Regenerate with:");
    sb.AppendLine("`dotnet run --project tools/DocGen` (release-gate step, see guidelines/TESTING.md §5).");
    WriteNormalized(outLlms, sb.ToString());
}

Console.WriteLine($"DocGen v{version}: {pageIndex.Count} pages ({pages.Sum(p => p.Types.Count)} facade types).");
Console.WriteLine($"→ {outLlms}");
Console.WriteLine($"→ {outDocsDir}");
return;

// ---------------------------------------------------------------------------
// Discovery
// ---------------------------------------------------------------------------

/// <summary>Facade types (same assembly + namespace) reachable from one type's public surface.</summary>
static IEnumerable<Type> ReachableFacadeTypes(Type type, Assembly assembly)
{
    foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).OrderBy(p => p.MetadataToken))
        if (IsFacadeType(Unwrap(property.PropertyType), assembly))
            yield return Unwrap(property.PropertyType);
    foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).OrderBy(m => m.MetadataToken))
        if (!method.IsSpecialName && IsFacadeType(Unwrap(method.ReturnType), assembly))
            yield return Unwrap(method.ReturnType);
}

static bool IsFacadeType(Type type, Assembly assembly)
    => type.Assembly == assembly && type.Namespace == "OpenAkeneo.RestApiClient" && !type.IsEnum;

/// <summary>Unwraps Task/IAsyncEnumerable/Page/List down to the element type.</summary>
static Type Unwrap(Type type)
{
    while (type.IsGenericType)
    {
        var definition = type.GetGenericTypeDefinition();
        if (definition == typeof(Task<>) || definition == typeof(IAsyncEnumerable<>)
            || definition == typeof(Page<>) || definition == typeof(List<>) || definition == typeof(Nullable<>))
            type = type.GetGenericArguments()[0];
        else
            break;
    }
    return type;
}

// ---------------------------------------------------------------------------
// Rendering
// ---------------------------------------------------------------------------

/// <summary>LF line endings regardless of OS, so output is byte-identical on every CI runner.</summary>
static void WriteNormalized(string path, string content)
    => File.WriteAllText(path, content.Replace("\r\n", "\n"));

static void RenderType(StringBuilder sb, Type type, XmlDocs xmlDocs, List<string> members)
{
    sb.AppendLine($"## `{TypeDisplayName(type)}`");
    sb.AppendLine();
    var typeSummary = xmlDocs.SummaryFor(type);
    if (!string.IsNullOrWhiteSpace(typeSummary))
    {
        sb.AppendLine(typeSummary);
        sb.AppendLine();
    }

    if (type.IsEnum)
    {
        foreach (var name in Enum.GetNames(type))
        {
            var doc = xmlDocs.SummaryForField(type, name);
            sb.AppendLine($"- `{name}`" + (string.IsNullOrWhiteSpace(doc) ? "" : $" — {doc}"));
            members.Add(name);
        }
        sb.AppendLine();
        return;
    }

    var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
        .OrderBy(p => p.MetadataToken)
        .ToList();
    if (properties.Count > 0)
    {
        foreach (var property in properties)
        {
            var indexParameters = property.GetIndexParameters();
            var display = indexParameters.Length > 0
                ? $"this[{string.Join(", ", indexParameters.Select(p => $"{TypeName(p.ParameterType, null)} {p.Name}"))}]"
                : property.Name;
            var doc = xmlDocs.SummaryFor(property);
            sb.AppendLine($"- `{TypeName(property.PropertyType, null)} {display}`" + (string.IsNullOrWhiteSpace(doc) ? "" : $" — {doc}"));
            members.Add(indexParameters.Length > 0 ? "this[]" : property.Name);
        }
        sb.AppendLine();
    }

    var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
        .Where(m => !m.IsSpecialName && m.DeclaringType == type && m.Name != "Dispose"
                    && m.Name is not ("Equals" or "GetHashCode" or "ToString" or "GetType"))
        .OrderBy(m => m.MetadataToken)
        .ToList();
    foreach (var method in methods)
    {
        RenderMethod(sb, method, xmlDocs, "###");
        members.Add(method.Name);
    }
}

static void RenderMethod(StringBuilder sb, MethodInfo method, XmlDocs xmlDocs, string heading)
{
    var doc = xmlDocs.For(method);

    sb.AppendLine($"{heading} `{method.Name}`");
    sb.AppendLine();
    sb.AppendLine("```csharp");
    sb.AppendLine(Signature(method));
    sb.AppendLine("```");
    sb.AppendLine();
    if (!string.IsNullOrWhiteSpace(doc.Summary))
        sb.AppendLine(doc.Summary);

    var parameters = method.GetParameters()
        .Where(p => p.Name != "ct")
        .Select(p => (p.Name, Text: doc.Param(p.Name!)))
        .Where(p => !string.IsNullOrWhiteSpace(p.Text))
        .ToList();
    if (parameters.Count > 0)
    {
        sb.AppendLine();
        foreach (var (name, text) in parameters)
            sb.AppendLine($"- `{name}` — {text}");
    }
    if (!string.IsNullOrWhiteSpace(doc.Returns))
    {
        sb.AppendLine();
        sb.AppendLine($"Returns: {doc.Returns}");
    }
    sb.AppendLine();
}

// Reads the left-hand column of a preserved migration.md so llms.txt keeps indexing the
// flat method names even when the table itself could not be regenerated.
static List<string> PreservedMigrationMethodNames(string migrationContent)
{
    var names = new List<string>();
    foreach (var line in migrationContent.Split('\n'))
    {
        if (!line.StartsWith("| `")) continue;
        var m = Regex.Match(line, @"^\|\s*`([A-Za-z0-9_]+)");
        if (m.Success) names.Add(m.Groups[1].Value);
    }
    return names.Distinct().ToList();
}

static void AppendFragment(StringBuilder sb, string fragmentsDir, string key)
{
    var path = Path.Combine(fragmentsDir, key + ".md");
    if (!File.Exists(path)) return;
    sb.AppendLine();
    sb.AppendLine(File.ReadAllText(path).TrimEnd());
}

static string TypeDisplayName(Type type)
{
    if (!type.IsGenericType) return type.Name;
    var name = type.Name[..type.Name.IndexOf('`')];
    return $"{name}<{string.Join(", ", type.GetGenericArguments().Select(a => a.Name))}>";
}

static string Signature(MethodInfo method)
{
    var nullability = new NullabilityInfoContext();
    var parameters = method.GetParameters().Select(p =>
    {
        var type = TypeName(p.ParameterType, nullability.Create(p));
        var text = $"{type} {p.Name}";
        if (p.HasDefaultValue)
            text += " = " + DefaultValue(p);
        return text;
    });
    var prefix = method.IsStatic ? "static " : "";
    return $"{prefix}{TypeName(method.ReturnType, null)} {method.Name}({string.Join(", ", parameters)})";
}

static string ShortSignature(MethodInfo method)
{
    var parameters = method.GetParameters()
        .Where(p => p.Name != "ct")
        .Select(p => $"{TypeName(p.ParameterType, null)} {p.Name}");
    return $"{method.Name}({string.Join(", ", parameters)})";
}

static string DefaultValue(ParameterInfo p) => p.DefaultValue switch
{
    null when p.ParameterType == typeof(CancellationToken) => "default",
    null => "null",
    bool b => b ? "true" : "false",
    string s => $"\"{s}\"",
    var v when v.GetType() == typeof(CancellationToken) => "default",
    var v => v.ToString() ?? "default"
};

static string TypeName(Type type, NullabilityInfo? nullability)
{
    var suffix = nullability?.ReadState == NullabilityState.Nullable && Nullable.GetUnderlyingType(type) == null ? "?" : "";
    if (type.IsArray)
        return TypeName(type.GetElementType()!, null) + "[]" + suffix;
    var underlying = Nullable.GetUnderlyingType(type);
    if (underlying != null)
        return TypeName(underlying, null) + "?";
    if (type.IsGenericType)
    {
        var name = type.Name[..type.Name.IndexOf('`')];
        var argInfos = nullability?.GenericTypeArguments;
        var argNames = type.GetGenericArguments()
            .Select((t, i) => TypeName(t, argInfos != null && i < argInfos.Length ? argInfos[i] : null));
        return $"{name}<{string.Join(", ", argNames)}>" + suffix;
    }
    return Alias(type) + suffix;
}

static string Alias(Type type) => type == typeof(string) ? "string"
    : type == typeof(int) ? "int"
    : type == typeof(bool) ? "bool"
    : type == typeof(long) ? "long"
    : type == typeof(byte) ? "byte"
    : type == typeof(object) ? "object"
    : type == typeof(void) ? "void"
    : type == typeof(decimal) ? "decimal"
    : type == typeof(double) ? "double"
    : type.Name;

static string ToKebab(string value) =>
    Regex.Replace(value, "(?<=[a-z0-9])(?=[A-Z])", "-").ToLowerInvariant();

static string Title(string domain) =>
    Regex.Replace(domain, "(?<=[a-z0-9])(?=[A-Z])", " ");

static string FindRepoRoot()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir != null && !File.Exists(Path.Combine(dir.FullName, "OpenAkeneo.RestApiClient.sln")))
        dir = dir.Parent;
    return dir?.FullName ?? throw new InvalidOperationException("Repo root not found; pass it as the first argument.");
}

// ---------------------------------------------------------------------------
// XML documentation file access
// ---------------------------------------------------------------------------
sealed class XmlDocs
{
    private readonly Dictionary<string, XElement> _members;

    private XmlDocs(Dictionary<string, XElement> members) => _members = members;

    public static XmlDocs Load(string path)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException(
                $"XML doc file not found: {path}. Build the library with GenerateDocumentationFile first.");
        var members = XDocument.Load(path).Descendants("member")
            .Where(m => m.Attribute("name") != null)
            .GroupBy(m => m.Attribute("name")!.Value)
            .ToDictionary(g => g.Key, g => g.First());
        return new XmlDocs(members);
    }

    public (string Summary, string Returns, Func<string, string> Param) For(MethodInfo method)
    {
        _members.TryGetValue(DocId(method), out var element);
        var summary = Clean(element?.Element("summary"));
        var returns = Clean(element?.Element("returns"));
        return (summary, returns, name => Clean(
            element?.Elements("param").FirstOrDefault(p => p.Attribute("name")?.Value == name)));
    }

    public string SummaryFor(Type type)
    {
        _members.TryGetValue($"T:{DocTypeName(type)}", out var element);
        return Clean(element?.Element("summary"));
    }

    public string SummaryFor(PropertyInfo property)
    {
        var indexParameters = property.GetIndexParameters();
        var paramList = indexParameters.Length == 0
            ? ""
            : "(" + string.Join(",", indexParameters.Select(p => DocTypeName(p.ParameterType))) + ")";
        _members.TryGetValue($"P:{DocTypeName(property.DeclaringType!)}.{property.Name}{paramList}", out var element);
        return Clean(element?.Element("summary"));
    }

    public string SummaryForField(Type type, string fieldName)
    {
        _members.TryGetValue($"F:{DocTypeName(type)}.{fieldName}", out var element);
        return Clean(element?.Element("summary"));
    }

    /// <summary>Builds the compiler's documentation ID (M:Namespace.Type.Method(Params)).</summary>
    private static string DocId(MethodInfo method)
    {
        var parameters = method.GetParameters();
        var paramList = parameters.Length == 0
            ? ""
            : "(" + string.Join(",", parameters.Select(p => DocTypeName(p.ParameterType))) + ")";
        return $"M:{DocTypeName(method.DeclaringType!)}.{method.Name}{paramList}";
    }

    private static string DocTypeName(Type type)
    {
        if (type.IsArray)
            return DocTypeName(type.GetElementType()!) + "[]";
        if (type.IsGenericType && !type.IsGenericTypeDefinition)
        {
            var name = type.GetGenericTypeDefinition().FullName!;
            name = name[..name.IndexOf('`')];
            var args = string.Join(",", type.GetGenericArguments().Select(DocTypeName));
            return $"{name}{{{args}}}";
        }
        if (type.IsGenericTypeDefinition)
            return type.FullName!;
        return type.FullName!;
    }

    /// <summary>Flattens XML doc content to plain markdown-ish text.</summary>
    private static string Clean(XElement? element)
    {
        if (element == null) return "";
        var sb = new StringBuilder();
        Flatten(element, sb);
        return Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
    }

    private static void Flatten(XElement element, StringBuilder sb)
    {
        foreach (var node in element.Nodes())
        {
            switch (node)
            {
                case XText text:
                    sb.Append(text.Value);
                    break;
                case XElement el when el.Name == "see" || el.Name == "seealso":
                    var cref = el.Attribute("cref")?.Value ?? el.Attribute("href")?.Value ?? "";
                    var name = cref.Split('(')[0]; // drop the parameter list of method crefs
                    name = name.Split('.').LastOrDefault(s => s.Length > 0) ?? name;
                    var tick = name.IndexOf('`');  // Page`1 → Page
                    if (tick >= 0) name = name[..tick];
                    sb.Append('`').Append(name).Append('`');
                    break;
                case XElement el when el.Name == "paramref" || el.Name == "typeparamref":
                    sb.Append('`').Append(el.Attribute("name")?.Value).Append('`');
                    break;
                case XElement el when el.Name == "c" || el.Name == "code":
                    sb.Append('`').Append(el.Value).Append('`');
                    break;
                case XElement el:
                    Flatten(el, sb);
                    break;
            }
        }
    }
}
