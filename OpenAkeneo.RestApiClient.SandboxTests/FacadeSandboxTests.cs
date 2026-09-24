using System.Net;
using OpenAkeneo.RestApiClient;
using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient.SandboxTests;

/// <summary>
/// Live coverage for the AkeneoClient facade (redesign P0–P5), reached through the
/// <c>AkeneoContext.Client</c> bridge so the bridge itself is validated too. Follows
/// guidelines/TESTING.md: sequential, <c>oa_test_</c> run-scoped codes deleted in finally,
/// fixed <c>oa_test_perm_*</c> fixtures upserted idempotently, feature-gated skips.
/// </summary>
public class FacadeSandboxTests : IClassFixture<TestBase>
{
    private readonly TestBase _fixture;
    private AkeneoClient Client => _fixture.Context.Client;

    private static readonly string RunId = $"oa_test_{DateTime.UtcNow:yyyyMMddHHmmss}";

    private static readonly byte[] TinyPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

    public FacadeSandboxTests(TestBase fixture) => _fixture = fixture;

    // -------------------------------------------------------------------------
    // Bridge + core plumbing
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Bridge_SharesConnection_AndSystemEndpointsRespond()
    {
        var ct = TestContext.Current.CancellationToken;

        Assert.Equal(_fixture.Context.ConnectionUrl, Client.ConnectionUrl);

        var info = await Client.System.GetInformationAsync(ct);
        Assert.NotNull(info);
        var overview = await Client.System.GetOverviewAsync(ct);
        Assert.NotNull(overview);
    }

    [Fact]
    public async Task GetOrDefaultAsync_ReturnsNull_ForMissingEntities_Live()
    {
        var ct = TestContext.Current.CancellationToken;

        Assert.Null(await Client.Products[Guid.NewGuid()].GetOrDefaultAsync(ct));
        Assert.Null(await Client.Attributes["oa_test_definitely_missing"].GetOrDefaultAsync(ct));
        Assert.Null(await Client.Families["oa_test_definitely_missing"].GetOrDefaultAsync(ct));
    }

    [Fact]
    public async Task PageContinuation_WorksLive_OnAttributes()
    {
        var ct = TestContext.Current.CancellationToken;

        var page1 = await Client.Attributes.ListAsync(new AttributeQuery { PageSize = 1, WithCount = true }, ct);
        Assert.Single(page1);
        Assert.NotNull(page1.TotalCount);

        if (page1.HasNext)
        {
            var page2 = await page1.GetNextAsync(ct);
            Assert.NotNull(page2);
            Assert.Single(page2!);
            Assert.NotEqual(page1[0].Code, page2[0].Code);
        }
    }

    [Fact]
    public async Task Streams_AndReadOnlyResources_RespondLive()
    {
        var ct = TestContext.Current.CancellationToken;

        Assert.NotNull(await Client.Attributes.StreamAsync(ct: ct).FirstOrDefaultAsync(ct));
        Assert.NotEmpty(await Client.Locales.ListAsync(new ListQuery { PageSize = 5 }, ct));
        Assert.NotEmpty(await Client.Currencies.ListAsync(new ListQuery { PageSize = 5 }, ct));
        Assert.NotEmpty(await Client.MeasurementFamilies.ListAsync(ct));
        Assert.NotEmpty(await Client.Channels.ListAsync(new ListQuery { PageSize = 5 }, ct));
    }

    // -------------------------------------------------------------------------
    // Capabilities — live probes against known tenant licensing
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Capabilities_MatchKnownTenantLicensing()
    {
        var ct = TestContext.Current.CancellationToken;

        // Proven live by earlier suites on this tenant.
        Assert.True(await Client.Capabilities.HasAsync(Feature.RulesEngine, ct));
        Assert.True(await Client.Capabilities.HasAsync(Feature.ReferenceEntities, ct));
        Assert.True(await Client.Capabilities.HasAsync(Feature.AssetManager, ct));

        // Must return a verdict without throwing regardless of licensing. Workflows is
        // included here: this tenant lacks the workflow license (facade run 2026-07-06
        // returned false, consistent with the WP4 proposal/draft gap).
        _ = await Client.Capabilities.HasAsync(Feature.Workflows, ct);
        _ = await Client.Capabilities.HasAsync(Feature.CatalogsForApps, ct);
        _ = await Client.Capabilities.HasAsync(Feature.UiExtensions, ct);
        _ = await Client.Capabilities.HasAsync(Feature.DataArchitect, ct);
    }

    // -------------------------------------------------------------------------
    // Products — full lifecycle through the facade
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Product_CreateWithServerUuid_ValueRoundTrip_Delete()
    {
        var ct = TestContext.Current.CancellationToken;

        // Self-contained prerequisite: a permanent text attribute for the value round-trip.
        var group = await ResolveAttributeGroupCodeAsync(ct);
        await Client.Attributes.UpsertAsync(new AkeneoAttribute { Code = "oa_test_perm_text", Type = "pim_catalog_text", Group = group }, ct);

        ProductUuid? created = null;
        try
        {
            created = await Client.Products.CreateAsync(new ProductUuid { Enabled = false }, ct);
            Assert.False(string.IsNullOrEmpty(created.Uuid));
            var uuid = Guid.Parse(created.Uuid!);

            // Typed value write → upsert → typed read-back.
            created.SetValue("oa_test_perm_text", Value.Text("facade round-trip"));
            var updated = await Client.Products.UpsertAsync(created, ct);
            Assert.Equal("facade round-trip", updated.GetString("oa_test_perm_text"));

            var fetched = await Client.Products[uuid].GetOrDefaultAsync(ct);
            Assert.NotNull(fetched);
            Assert.True(fetched!.GetValue("oa_test_perm_text")!.Value.TryAsText(out var text));
            Assert.Equal("facade round-trip", text);

            await Client.Products[uuid].DeleteAsync(ct);
            Assert.Null(await Client.Products[uuid].GetOrDefaultAsync(ct));
            created = null; // deleted
        }
        finally
        {
            if (created?.Uuid is { } leftover)
                await TryAsync(() => Client.Products[Guid.Parse(leftover)].DeleteAsync(ct));
        }
    }

    [Fact]
    public async Task Product_MetricValue_RoundTripsLive()
    {
        var ct = TestContext.Current.CancellationToken;
        var group = await ResolveAttributeGroupCodeAsync(ct);

        await Client.Attributes.UpsertAsync(new AkeneoAttribute
        {
            Code = "oa_test_perm_weight",
            Type = "pim_catalog_metric",
            Group = group,
            MetricFamily = "Weight",
            DefaultMetricUnit = "KILOGRAM",
            DecimalsAllowed = true,
            NegativeAllowed = false
        }, ct);

        var sku = $"{RunId}_metric";
        try
        {
            var product = new ProductIdentifier { Identifier = sku };
            product.SetValue("oa_test_perm_weight", Value.Metric(12.5m, "KILOGRAM"));
            var updated = await Client.Products.UpsertAsync(product, ct);

            Assert.True(updated.GetValue("oa_test_perm_weight")!.Value.TryAsMetric(out var metric));
            Assert.Equal("KILOGRAM", metric.Unit);
            Assert.StartsWith("12.5", metric.Amount);
        }
        finally
        {
            await TryAsync(() => Client.Products.BySku(sku).DeleteAsync(ct));
        }
    }

    [Fact]
    public async Task Product_BySku_Lifecycle_AndUpsertMany()
    {
        var ct = TestContext.Current.CancellationToken;
        var sku1 = $"{RunId}_f1";
        var sku2 = $"{RunId}_f2";
        try
        {
            var result = await Client.Products.UpsertManyAsync(
                [new ProductIdentifier { Identifier = sku1 }, new ProductIdentifier { Identifier = sku2, Enabled = false }], ct);
            Assert.True(result.AllSucceeded, string.Join("; ", result.Failures.Select(f => $"{f.Key}:{f.Message}")));

            var p1 = await Client.Products.BySku(sku1).GetAsync(ct);
            Assert.True(p1.Enabled);   // server default (bool? change, verified through facade)
            var p2 = await Client.Products.BySku(sku2).GetAsync(ct);
            Assert.False(p2.Enabled);
        }
        finally
        {
            await TryAsync(() => Client.Products.BySku(sku1).DeleteAsync(ct));
            await TryAsync(() => Client.Products.BySku(sku2).DeleteAsync(ct));
        }
    }

    [Fact]
    public async Task ProductModels_Navigation_WhenTenantHasModels()
    {
        var ct = TestContext.Current.CancellationToken;

        var models = await Client.Products.Models.ListAsync(new ProductQuery { PageSize = 1 }, ct);
        if (models.Count == 0)
            Assert.Skip("Tenant has no product models.");

        var code = models[0].Code;
        var fetched = await Client.Products.Models[code].GetAsync(ct);
        Assert.Equal(code, fetched.Code);

        // Variants navigation must round-trip. Live fact (2026-07-06): the API's parent
        // filter matches the whole model tree, so for a two-level tree the returned leaf
        // product's direct parent is a SUB-model — assert ancestry, not direct parenthood.
        var variant = await Client.Products.Models[code].Variants.StreamAsync(ct).FirstOrDefaultAsync(ct);
        if (variant?.Uuid is { } variantUuid)
        {
            Assert.False(string.IsNullOrEmpty(variant.Parent));
            var parent = await Client.Products[Guid.Parse(variantUuid)].GetParentModelAsync(ct);
            Assert.NotNull(parent);
            Assert.True(parent!.Code == code || parent.Parent == code,
                $"Variant parent chain ({parent.Code} → {parent.Parent}) does not lead back to {code}.");
        }
    }

    // -------------------------------------------------------------------------
    // Structure domains — idempotent perm-fixture upserts through the facade
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Structure_Upserts_ThroughFacade()
    {
        var ct = TestContext.Current.CancellationToken;
        var group = await ResolveAttributeGroupCodeAsync(ct);

        var attribute = await Client.Attributes.UpsertAsync(
            new AkeneoAttribute { Code = "oa_test_perm_select", Type = "pim_catalog_simpleselect", Group = group }, ct);
        Assert.Equal("oa_test_perm_select", attribute.Code);

        var option = await Client.Attributes["oa_test_perm_select"].Options.UpsertAsync(
            new AttributeOption { Code = "opt_a", Labels = new() { ["en_US"] = "A" } }, ct);
        Assert.Equal("opt_a", option.Code);

        var optionsPage = await Client.Attributes["oa_test_perm_select"].Options.ListAsync(ct: ct);
        Assert.Contains(optionsPage, o => o.Code == "opt_a");

        var g = await Client.Attributes.Groups.UpsertAsync(
            new AttributeGroup { Code = "oa_test_perm_group", Labels = new() { ["en_US"] = "OA test group" } }, ct);
        Assert.Equal("oa_test_perm_group", g.Code);

        var association = await Client.AssociationTypes.UpsertAsync(
            new AssociationType { Code = "OA_TEST_PERM_ASSOC" }, ct);
        Assert.Equal("OA_TEST_PERM_ASSOC", association.Code);
    }

    [Fact]
    public async Task Families_AndVariants_ThroughFacade()
    {
        var ct = TestContext.Current.CancellationToken;
        var identifier = await ResolveIdentifierAttributeCodeAsync(ct);
        var group = await ResolveAttributeGroupCodeAsync(ct);

        await Client.Attributes.UpsertAsync(new AkeneoAttribute { Code = "oa_test_perm_axis", Type = "pim_catalog_simpleselect", Group = group }, ct);
        await Client.Attributes["oa_test_perm_axis"].Options.UpsertAsync(new AttributeOption { Code = "axis_a" }, ct);
        await Client.Attributes.UpsertAsync(new AkeneoAttribute { Code = "oa_test_perm_text", Type = "pim_catalog_text", Group = group }, ct);

        var family = await Client.Families.UpsertAsync(new Family
        {
            Code = "oa_test_perm_vfam",
            AttributeAsLabel = identifier,
            Attributes = [identifier, "oa_test_perm_axis", "oa_test_perm_text"]
        }, ct);
        Assert.Equal("oa_test_perm_vfam", family.Code);

        var variants = await Client.Families["oa_test_perm_vfam"].Variants.ListAsync(ct: ct);
        Assert.NotNull(variants); // perm variant may exist from earlier suites; listing must work either way
    }

    [Fact]
    public async Task Categories_AndMeasurementFamilies_ThroughFacade()
    {
        var ct = TestContext.Current.CancellationToken;

        var roots = await Client.Categories.ListAsync(new CategoryQuery { PageSize = 100 }, ct);
        var root = roots.FirstOrDefault(c => string.IsNullOrEmpty(c.Parent));
        if (root is null)
            Assert.Skip("Tenant has no root category.");

        var category = await Client.Categories.UpsertAsync(
            new Category { Code = "oa_test_perm_cat", Parent = root.Code, Labels = new() { ["en_US"] = "OA test category" } }, ct);
        Assert.Equal("oa_test_perm_cat", category.Code);

        // Typed BulkResult from the facade (the flat surface returns raw JSON here).
        var result = await Client.MeasurementFamilies.UpsertManyAsync(
        [
            new MeasurementFamily
            {
                Code = "oa_test_perm_mf",
                StandardUnitCode = "OA_TEST_UNIT",
                Units = new()
                {
                    ["OA_TEST_UNIT"] = new MeasurementUnit
                    {
                        Code = "OA_TEST_UNIT",
                        Symbol = "oat",
                        ConvertFromStandard = [new MeasurementConversion { Operator = "mul", Value = "1" }]
                    }
                }
            }
        ], ct);
        Assert.True(result.AllSucceeded, string.Join("; ", result.Failures.Select(f => $"{f.Key}:{f.StatusCode} {f.Message}")));
    }

    // -------------------------------------------------------------------------
    // Reference entities through the facade
    // -------------------------------------------------------------------------

    [Fact]
    public async Task ReferenceEntities_TreeAndRecords_ThroughFacade()
    {
        var ct = TestContext.Current.CancellationToken;

        var entity = await Client.ReferenceEntities.UpsertAsync(new ReferenceEntity { Code = "oa_test_perm_re" }, ct);
        Assert.Equal("oa_test_perm_re", entity.Code);

        var records = Client.ReferenceEntities["oa_test_perm_re"].Records;
        var bulk = await records.UpsertManyAsync(
            [new ReferenceEntityRecord { Code = "oa_rec_a" }, new ReferenceEntityRecord { Code = "oa_rec_b" }], ct);
        Assert.True(bulk.AllSucceeded);

        var record = await records["oa_rec_a"].GetAsync(ct);
        Assert.Equal("oa_rec_a", record.Code);

        // Cross-entity endpoint is eventually consistent — records were created in earlier runs
        // too, so a short poll suffices.
        var found = false;
        for (var attempt = 0; attempt < 10 && !found; attempt++)
        {
            found = null != await Client.ReferenceEntities.AllRecords
                .StreamAsync("oa_test_perm_re", ct: ct)
                .FirstOrDefaultAsync(ct);
            if (!found)
                await Task.Delay(TimeSpan.FromSeconds(2), ct);
        }
        Assert.True(found, "Cross-entity records endpoint returned nothing for oa_test_perm_re within the poll window.");
    }

    // -------------------------------------------------------------------------
    // Assets + media through the facade
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Assets_LifecycleAndMediaRoundTrips_ThroughFacade()
    {
        var ct = TestContext.Current.CancellationToken;

        await Client.AssetFamilies.UpsertAsync(new AssetFamily { Code = "oa_test_perm_af" }, ct);

        var assetCode = $"{RunId}_facade_asset";
        try
        {
            var asset = await Client.AssetFamilies["oa_test_perm_af"].Assets.UpsertAsync(new Asset { Code = assetCode }, ct);
            Assert.Equal(assetCode, asset.Code);

            // byte[] upload → byte[] download and stream download round-trips.
            var code = await Client.AssetFamilies.MediaFiles.UploadAsync(TinyPng, "oa_facade.png", "image/png", ct);
            Assert.Equal(TinyPng, await Client.AssetFamilies.MediaFiles.DownloadAsync(code, ct));

            await using (var stream = await Client.AssetFamilies.MediaFiles.OpenReadAsync(code, ct))
            using (var buffer = new MemoryStream())
            {
                await stream.CopyToAsync(buffer, ct);
                Assert.Equal(TinyPng, buffer.ToArray());
            }

            // Stream-overload upload round-trips too.
            using var source = new MemoryStream(TinyPng);
            var code2 = await Client.AssetFamilies.MediaFiles.UploadAsync(source, "oa_facade2.png", "image/png", ct);
            Assert.Equal(TinyPng, await Client.AssetFamilies.MediaFiles.DownloadAsync(code2, ct));

            await Client.AssetFamilies["oa_test_perm_af"].Assets[assetCode].DeleteAsync(ct);
            Assert.Null(await Client.AssetFamilies["oa_test_perm_af"].Assets[assetCode].GetOrDefaultAsync(ct));
        }
        finally
        {
            await TryAsync(() => Client.AssetFamilies["oa_test_perm_af"].Assets[assetCode].DeleteAsync(ct));
        }
    }

    [Fact]
    public async Task ProductMedia_UploadWithTypedTarget_LinksAndDownloads()
    {
        var ct = TestContext.Current.CancellationToken;
        var identifier = await ResolveIdentifierAttributeCodeAsync(ct);
        var group = await ResolveAttributeGroupCodeAsync(ct);

        await Client.Attributes.UpsertAsync(new AkeneoAttribute
        {
            Code = "oa_test_perm_image",
            Type = "pim_catalog_image",
            Group = group,
            AllowedExtensions = ["png", "jpg"]
        }, ct);
        await Client.Families.UpsertAsync(new Family
        {
            Code = "oa_test_perm_family",
            AttributeAsLabel = identifier,
            Attributes = [identifier, "oa_test_perm_image"]
        }, ct);

        var sku = $"{RunId}_media_facade";
        try
        {
            await Client.Products.UpsertAsync(new ProductIdentifier { Identifier = sku, Family = "oa_test_perm_family" }, ct);

            var code = await Client.Products.MediaFiles.UploadAsync(
                TinyPng, "oa_facade.png", "image/png",
                MediaTarget.Product(sku, "oa_test_perm_image"), ct);
            Assert.False(string.IsNullOrEmpty(code));

            var product = await Client.Products.BySku(sku).GetAsync(ct);
            Assert.True(product.GetValue("oa_test_perm_image")!.Value.TryAsText(out var storedCode));
            Assert.Equal(code, storedCode);

            Assert.Equal(TinyPng, await Client.Products.MediaFiles[code].DownloadAsync(ct));
        }
        finally
        {
            await TryAsync(() => Client.Products.BySku(sku).DeleteAsync(ct));
        }
    }

    // -------------------------------------------------------------------------
    // Rules through the facade (reads only — an enabled rule mutates real data)
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Rules_Reads_ThroughFacade()
    {
        var ct = TestContext.Current.CancellationToken;
        try
        {
            var page = await Client.Rules.ListAsync(new RuleQuery { PageSize = 5 }, ct);
            Assert.NotNull(page);
            if (page.Count > 0)
                Assert.Equal(page[0].Code, (await Client.Rules[page[0].Code].GetAsync(ct)).Code);
        }
        catch (AkeneoApiException ex) when (ex.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound or HttpStatusCode.Unauthorized)
        {
            Assert.Skip($"Rules Engine not available with current token: {ex.ApiMessage}");
        }
    }

    // -------------------------------------------------------------------------
    // Helpers (same conventions as the other sandbox suites)
    // -------------------------------------------------------------------------

    private async Task<string> ResolveIdentifierAttributeCodeAsync(CancellationToken ct)
    {
        var sku = await Client.Attributes["sku"].GetOrDefaultAsync(ct);
        if (sku?.Type == "pim_catalog_identifier")
            return sku.Code;

        await foreach (var attribute in Client.Attributes.StreamAsync(ct: ct))
            if (attribute.Type == "pim_catalog_identifier")
                return attribute.Code;

        throw new InvalidOperationException("Tenant has no pim_catalog_identifier attribute.");
    }

    private async Task<string> ResolveAttributeGroupCodeAsync(CancellationToken ct)
    {
        var groups = await Client.Attributes.Groups.ListAsync(new SearchListQuery { PageSize = 100 }, ct);
        var other = groups.FirstOrDefault(g => g.Code == "other") ?? groups.FirstOrDefault();
        return other?.Code ?? throw new InvalidOperationException("Tenant has no attribute groups.");
    }

    private static async Task TryAsync(Func<Task> action)
    {
        try { await action(); }
        catch (AkeneoApiException) { /* cleanup is best effort */ }
    }
}
