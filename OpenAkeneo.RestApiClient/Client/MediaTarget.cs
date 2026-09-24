using System.Text.Json;

namespace OpenAkeneo.RestApiClient
{
    /// <summary>
    /// The typed link target of a media upload — the API requires product and category uploads
    /// to say which attribute value the file attaches to. Using a typed target makes the
    /// missing-required-part failure mode unrepresentable.
    /// </summary>
    public sealed class MediaTarget
    {
        private MediaTarget(string partName, string json)
        {
            PartName = partName;
            Json = json;
        }

        internal string PartName { get; }

        internal string Json { get; }

        /// <summary>Targets a product attribute value (SKU/identifier-keyed, per the API's upload contract).</summary>
        /// <param name="identifier">The product identifier (SKU).</param>
        /// <param name="attribute">The image/file attribute code.</param>
        /// <param name="scope">Channel scope for scopable attributes, or <c>null</c>.</param>
        /// <param name="locale">Locale for localisable attributes, or <c>null</c>.</param>
        public static MediaTarget Product(string identifier, string attribute, string? scope = null, string? locale = null)
        {
            ArgumentException.ThrowIfNullOrEmpty(identifier);
            ArgumentException.ThrowIfNullOrEmpty(attribute);
            return new MediaTarget("product", JsonSerializer.Serialize(new Dictionary<string, string?>
            {
                ["identifier"] = identifier,
                ["attribute"] = attribute,
                ["scope"] = scope,
                ["locale"] = locale
            }));
        }

        /// <summary>Targets a product-model attribute value.</summary>
        /// <param name="code">The product model code.</param>
        /// <param name="attribute">The image/file attribute code.</param>
        /// <param name="scope">Channel scope for scopable attributes, or <c>null</c>.</param>
        /// <param name="locale">Locale for localisable attributes, or <c>null</c>.</param>
        public static MediaTarget ProductModel(string code, string attribute, string? scope = null, string? locale = null)
        {
            ArgumentException.ThrowIfNullOrEmpty(code);
            ArgumentException.ThrowIfNullOrEmpty(attribute);
            return new MediaTarget("product_model", JsonSerializer.Serialize(new Dictionary<string, string?>
            {
                ["code"] = code,
                ["attribute"] = attribute,
                ["scope"] = scope,
                ["locale"] = locale
            }));
        }

        /// <summary>Targets an enriched-category attribute value.</summary>
        /// <param name="code">The category code.</param>
        /// <param name="attributeCode">The category attribute code.</param>
        /// <param name="channel">Channel for scopable attributes, or <c>null</c>.</param>
        /// <param name="locale">Locale for localisable attributes, or <c>null</c>.</param>
        public static MediaTarget Category(string code, string attributeCode, string? channel = null, string? locale = null)
        {
            ArgumentException.ThrowIfNullOrEmpty(code);
            ArgumentException.ThrowIfNullOrEmpty(attributeCode);
            return new MediaTarget("category", JsonSerializer.Serialize(new Dictionary<string, string?>
            {
                ["code"] = code,
                ["attribute_code"] = attributeCode,
                ["channel"] = channel,
                ["locale"] = locale
            }));
        }

        internal IReadOnlyDictionary<string, string> ToExtraParts()
            => new Dictionary<string, string> { [PartName] = Json };

        internal void EnsureKind(string uploadKind, params string[] expectedPartNames)
        {
            if (!expectedPartNames.Contains(PartName))
                throw new ArgumentException(
                    $"A {uploadKind} upload requires a target of kind '{string.Join("' or '", expectedPartNames)}', " +
                    $"but a '{PartName}' target was supplied. Use the matching MediaTarget factory method.",
                    "target");
        }
    }
}
