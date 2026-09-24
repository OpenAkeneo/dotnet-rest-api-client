using System.Net;
using Microsoft.Extensions.DependencyInjection;
using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient.UnitTests;

/// <summary>
/// Redesign P0 (redesign-plan.md) — the AkeneoClient facade skeleton: DI/factory with named
/// connections, Page&lt;T&gt; continuation, the single Paginator (both strategies, loop-guarded),
/// GetOrDefaultAsync, and the full Products namespace request shapes.
/// </summary>
public class FacadeP0Tests
{
    private static readonly CancellationToken CT = TestContext.Current.CancellationToken;

    private static FakeHttpHandler Handler(params HttpResponseMessage[] responses)
        => new([FakeHttpHandler.TokenResponse(), .. responses]);

    private static AkeneoClient Client(FakeHttpHandler handler)
        => new(Helpers.BuildService(handler));

    private static HttpResponseMessage HalPage(string itemsJson, string? nextHref = null, int? itemsCount = null)
    {
        var links = nextHref is null ? "{}" : $$$"""{"next":{"href":"{{{nextHref}}}"}}""";
        var count = itemsCount is null ? "" : $$$""","items_count":{{{itemsCount}}}""";
        return FakeHttpHandler.Ok($$$"""{"_links":{{{links}}},"_embedded":{"items":[{{{itemsJson}}}]}{{{count}}}}""");
    }

    private static string UrlOf(FakeHttpHandler handler, int apiCallIndex = 0)
        => handler.Captured.Where(r => !r.RequestUri.Contains("/oauth/")).ElementAt(apiCallIndex).RequestUri;

    // -------------------------------------------------------------------------
    // DI: factory, named connections, shared token across both doors
    // -------------------------------------------------------------------------

    [Fact]
    public async Task AddAkeneoClient_FacadeAndFlatContext_ShareOneToken()
    {
        var handler = new FakeHttpHandler(FakeHttpHandler.TokenResponse("shared-token"));

        var services = new ServiceCollection();
        services.AddAkeneoClient(Helpers.Settings());
        // Route both the typed client and the facade's named client through the fake.
        services.AddHttpClient<AkeneoRestApiService>().ConfigurePrimaryHttpMessageHandler(() => handler);
        services.AddHttpClient(AkeneoClientFactory.HttpClientName("default")).ConfigurePrimaryHttpMessageHandler(() => handler);

        using var provider = services.BuildServiceProvider();
        var facade = provider.GetRequiredService<AkeneoClient>();
        var flatService = provider.GetRequiredService<IAkeneoRestApiService>();

        var t1 = await facade.Service.GetTokenAsync(ct: CT);
        var t2 = await flatService.GetTokenAsync(ct: CT);

        Assert.Equal("shared-token", t1);
        Assert.Equal(t1, t2);
        Assert.Equal(1, handler.CallCount); // one token fetch across both doors
    }

    [Fact]
    public async Task NamedConnections_ResolveIndependently_AndUnknownNameThrows()
    {
        var handlerA = new FakeHttpHandler(FakeHttpHandler.TokenResponse("token-a"));

        var services = new ServiceCollection();
        services.AddAkeneoClient("tenant-a", Helpers.Settings("https://a.test"));
        services.AddHttpClient(AkeneoClientFactory.HttpClientName("tenant-a")).ConfigurePrimaryHttpMessageHandler(() => handlerA);

        using var provider = services.BuildServiceProvider();
        var factory = provider.GetRequiredService<IAkeneoClientFactory>();

        var clientA = factory.Get("tenant-a");
        Assert.Equal("token-a", await clientA.Service.GetTokenAsync(ct: CT));
        Assert.Equal("https://a.test", clientA.ConnectionUrl);

        var ex = Assert.Throws<InvalidOperationException>(() => factory.Get("missing"));
        Assert.Contains("missing", ex.Message);
    }

    // -------------------------------------------------------------------------
    // Page<T> continuation + TotalCount
    // -------------------------------------------------------------------------

    [Fact]
    public async Task ListAsync_PageContinuation_FollowsPageNumbers_AndStops()
    {
        var handler = Handler(
            HalPage("""{"uuid":"u1"}""", "/api/rest/v1/products-uuid?page=2", itemsCount: 3),
            HalPage("""{"uuid":"u2"},{"uuid":"u3"}"""));

        var page1 = await Client(handler).Products.ListAsync(new ProductQuery { WithCount = true }, CT);

        Assert.Single(page1);
        Assert.Equal(3, page1.TotalCount);
        Assert.True(page1.HasNext);
        Assert.Contains("page=1", UrlOf(handler, 0));

        var page2 = await page1.GetNextAsync(CT);
        Assert.NotNull(page2);
        Assert.Equal(2, page2!.Count);
        Assert.False(page2.HasNext);
        Assert.Contains("page=2", UrlOf(handler, 1));

        Assert.Null(await page2.GetNextAsync(CT));
    }

    [Fact]
    public async Task StreamAsync_UsesSearchAfter_AdvancesCursor_AndTerminates()
    {
        var handler = Handler(
            HalPage("""{"uuid":"u1"}""", "/api/rest/v1/products-uuid?pagination_type=search_after&search_after=c1"),
            HalPage("""{"uuid":"u2"}"""));

        var items = await Client(handler).Products.StreamAsync(ct: CT).ToListAsync(CT);

        Assert.Equal(["u1", "u2"], items.Select(p => p.Uuid));
        Assert.Contains("pagination_type=search_after", UrlOf(handler, 0));
        Assert.DoesNotContain("page=", UrlOf(handler, 0));
        Assert.Contains("search_after=c1", UrlOf(handler, 1));
    }

    [Fact]
    public async Task StreamAsync_NextLinkWithoutCursor_TerminatesInsteadOfLooping()
    {
        // Loop guard: a next link the strategy cannot advance from must stop, not spin.
        var handler = Handler(HalPage("""{"uuid":"u1"}""", "/api/rest/v1/products-uuid?limit=100"));

        var items = await Client(handler).Products.StreamAsync(ct: CT).ToListAsync(CT);

        Assert.Single(items);
    }

    // -------------------------------------------------------------------------
    // GetOrDefaultAsync semantics
    // -------------------------------------------------------------------------

    [Fact]
    public async Task GetOrDefaultAsync_Returns_Null_On404_AndThrowsOnOtherErrors()
    {
        var uuid = Guid.NewGuid();
        var handler = Handler(
            FakeHttpHandler.Json(HttpStatusCode.NotFound, """{"message":"gone"}"""),
            FakeHttpHandler.Json(HttpStatusCode.Forbidden, """{"message":"nope"}"""));
        var client = Client(handler);

        Assert.Null(await client.Products[uuid].GetOrDefaultAsync(CT));

        var ex = await Assert.ThrowsAsync<AkeneoApiException>(() => client.Products[uuid].GetOrDefaultAsync(CT));
        Assert.Equal(HttpStatusCode.Forbidden, ex.StatusCode);
    }

    // -------------------------------------------------------------------------
    // Products request shapes
    // -------------------------------------------------------------------------

    [Fact]
    public async Task ProductQuery_EmitsEveryConfiguredParameter()
    {
        var handler = Handler(HalPage("""{"uuid":"u1"}"""));
        await Client(handler).Products.ListAsync(new ProductQuery
        {
            Search = """{"enabled":[]}""",
            Scope = "ecommerce",
            Locales = ["en_US", "de_DE"],
            Attributes = ["name", "weight"],
            SearchScope = "ecommerce",
            SearchLocale = "en_US",
            ConvertMeasurements = true,
            WithCount = true,
            WithAttributeOptions = true,
            WithAssetShareLinks = true,
            WithEnabledAssetsOnly = true,
            WithQualityScores = true,
            WithCompletenesses = true,
            WithRootParent = true,
            WithWorkflowExecutionStatuses = true,
            PageSize = 25
        }, CT);

        var url = UrlOf(handler);
        Assert.Contains("/api/rest/v1/products-uuid?", url);
        Assert.Contains("limit=25", url);
        Assert.Contains("search=", url);
        Assert.Contains("scope=ecommerce", url);
        Assert.Contains("locales=en_US%2Cde_DE", url);
        Assert.Contains("attributes=name%2Cweight", url);
        Assert.Contains("search_scope=ecommerce", url);
        Assert.Contains("search_locale=en_US", url);
        Assert.Contains("convert_measurements=true", url);
        Assert.Contains("with_count=true", url);
        Assert.Contains("with_attribute_options=true", url);
        Assert.Contains("with_asset_share_links=true", url);
        Assert.Contains("with_enabled_assets_only=true", url);
        Assert.Contains("with_quality_scores=true", url);
        Assert.Contains("with_completenesses=true", url);
        Assert.Contains("with_root_parent=true", url);
        Assert.Contains("with_workflow_execution_statuses=true", url);
    }

    [Fact]
    public async Task ProductHandles_TargetExpectedUrls_ForBothKeySchemes()
    {
        var uuid = Guid.Parse("11111111-2222-3333-4444-555555555555");
        var handler = Handler(
            FakeHttpHandler.Ok("{}"), FakeHttpHandler.NoContent(), FakeHttpHandler.Ok("{}"), FakeHttpHandler.Created(""),
            FakeHttpHandler.Ok("{}"), FakeHttpHandler.NoContent(), FakeHttpHandler.Ok("{}"), FakeHttpHandler.Created(""));
        var client = Client(handler);

        await client.Products[uuid].GetAsync(CT);
        await client.Products[uuid].DeleteAsync(CT);
        await client.Products[uuid].GetDraftAsync(CT);
        await client.Products[uuid].SubmitProposalAsync(CT);
        await client.Products.BySku("my-sku").GetAsync(CT);
        await client.Products.BySku("my-sku").DeleteAsync(CT);
        await client.Products.BySku("my-sku").GetDraftAsync(CT);
        await client.Products.BySku("my-sku").SubmitProposalAsync(CT);

        Assert.EndsWith($"/products-uuid/{uuid:D}", UrlOf(handler, 0));
        Assert.EndsWith($"/products-uuid/{uuid:D}", UrlOf(handler, 1));
        Assert.EndsWith($"/products-uuid/{uuid:D}/draft", UrlOf(handler, 2));
        Assert.EndsWith($"/products-uuid/{uuid:D}/proposal", UrlOf(handler, 3));
        Assert.EndsWith("/products/my-sku", UrlOf(handler, 4));
        Assert.EndsWith("/products/my-sku", UrlOf(handler, 5));
        Assert.EndsWith("/products/my-sku/draft", UrlOf(handler, 6));
        Assert.EndsWith("/products/my-sku/proposal", UrlOf(handler, 7));
    }

    [Fact]
    public async Task UpsertAsync_PatchesThenFetches_ForBothKeySchemes()
    {
        var handler = Handler(
            FakeHttpHandler.NoContent(), FakeHttpHandler.Ok("""{"uuid":"abc"}"""),
            FakeHttpHandler.NoContent(), FakeHttpHandler.Ok("""{"identifier":"SKU-1"}"""));
        var client = Client(handler);

        var byUuid = await client.Products.UpsertAsync(new ProductUuid { Uuid = "abc" }, CT);
        var bySku = await client.Products.UpsertAsync(new ProductIdentifier { Identifier = "SKU-1" }, CT);

        var patches = handler.Captured.Where(r => r.Method == HttpMethod.Patch).ToList();
        Assert.EndsWith("/products-uuid/abc", patches[0].RequestUri);
        Assert.EndsWith("/products/SKU-1", patches[1].RequestUri);
        Assert.Equal("abc", byUuid.Uuid);
        Assert.Equal("SKU-1", bySku.Identifier);
    }

    [Fact]
    public async Task CreateAsync_NullUuid_ResolvesFromLocation()
    {
        var handler = Handler(
            FakeHttpHandler.CreatedWithLocation("/api/rest/v1/products-uuid/srv-uuid-1"),
            FakeHttpHandler.Ok("""{"uuid":"srv-uuid-1"}"""));

        var created = await Client(handler).Products.CreateAsync(new ProductUuid(), CT);

        Assert.Equal("srv-uuid-1", created.Uuid);
        Assert.EndsWith("/products-uuid/srv-uuid-1", UrlOf(handler, 1));
    }

    [Fact]
    public async Task UpsertManyAsync_ReturnsBulkResult_WithFailures()
    {
        var lines = "{\"line\":1,\"uuid\":\"u1\",\"status_code\":201}\n{\"line\":2,\"uuid\":\"u2\",\"status_code\":422,\"message\":\"bad\"}";
        var handler = Handler(FakeHttpHandler.Text(HttpStatusCode.OK, lines));

        var result = await Client(handler).Products.UpsertManyAsync(
            [new ProductUuid { Uuid = "u1" }, new ProductUuid { Uuid = "u2" }], CT);

        Assert.Equal("application/vnd.akeneo.collection+json", handler.LastApiRequest!.ContentType);
        Assert.Equal(2, result.Count);
        Assert.False(result.AllSucceeded);
        Assert.Equal("u2", Assert.Single(result.Failures).Key);
    }

    // -------------------------------------------------------------------------
    // Variant-tree navigation
    // -------------------------------------------------------------------------

    [Fact]
    public async Task ModelsHandle_And_VariantNavigation_TargetExpectedUrls()
    {
        var handler = Handler(
            FakeHttpHandler.Ok("""{"code":"tshirt"}"""),
            HalPage("""{"uuid":"v1"}"""),
            HalPage("""{"code":"sub1"}"""));
        var client = Client(handler);

        await client.Products.Models["tshirt"].GetAsync(CT);
        var variants = await client.Products.Models["tshirt"].Variants.StreamAsync(CT).ToListAsync(CT);
        var subModels = await client.Products.Models["tshirt"].SubModels.StreamAsync(CT).ToListAsync(CT);

        Assert.EndsWith("/product-models/tshirt", UrlOf(handler, 0));
        // Variants = products filtered server-side by parent; sub-models = product-models likewise.
        // (Compare unescaped: HttpRequestMessage.RequestUri.ToString() display-unescapes %22.)
        var variantsUrl = Uri.UnescapeDataString(UrlOf(handler, 1));
        Assert.Contains("/products-uuid?", variantsUrl);
        Assert.Contains("""{"parent":[{"operator":"=","value":"tshirt"}]}""", variantsUrl);
        var subModelsUrl = Uri.UnescapeDataString(UrlOf(handler, 2));
        Assert.Contains("/product-models?", subModelsUrl);
        Assert.Contains("\"parent\"", subModelsUrl);
        Assert.Single(variants);
        Assert.Single(subModels);
    }

    [Fact]
    public async Task GetParentModelAsync_ReturnsModelForVariant_AndNullForSimple()
    {
        var uuid = Guid.NewGuid();
        var handler = Handler(
            FakeHttpHandler.Ok("""{"uuid":"v1","parent":"tshirt"}"""),
            FakeHttpHandler.Ok("""{"code":"tshirt"}"""),
            FakeHttpHandler.Ok("""{"uuid":"s1","parent":null}"""));
        var client = Client(handler);

        var parent = await client.Products[uuid].GetParentModelAsync(CT);
        Assert.Equal("tshirt", parent!.Code);
        Assert.EndsWith("/product-models/tshirt", UrlOf(handler, 1));

        Assert.Null(await client.Products[uuid].GetParentModelAsync(CT));
    }

    // -------------------------------------------------------------------------
    // Media files
    // -------------------------------------------------------------------------

    [Fact]
    public async Task MediaFiles_MetadataDownloadAndStream_TargetExpectedUrls()
    {
        var handler = Handler(
            FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.Ok("bytes"),
            FakeHttpHandler.Ok("streamed"));
        var client = Client(handler);

        await client.Products.MediaFiles["3/b/photo.jpg"].GetAsync(CT);
        await client.Products.MediaFiles["3/b/photo.jpg"].DownloadAsync(CT);
        await using (var s = await client.Products.MediaFiles["3/b/photo.jpg"].OpenReadAsync(CT))
        using (var reader = new StreamReader(s))
            Assert.Equal("streamed", await reader.ReadToEndAsync(CT));

        Assert.EndsWith("/media-files/3/b/photo.jpg", UrlOf(handler, 0));
        Assert.EndsWith("/media-files/3/b/photo.jpg/download", UrlOf(handler, 1));
        Assert.EndsWith("/media-files/3/b/photo.jpg/download", UrlOf(handler, 2));
    }

    // -------------------------------------------------------------------------
    // Async extensions
    // -------------------------------------------------------------------------

    [Fact]
    public async Task AsyncExtensions_ToListCountFirstOrDefault_Work()
    {
        static async IAsyncEnumerable<int> Source()
        {
            yield return 1;
            yield return 2;
            await Task.CompletedTask;
        }

        Assert.Equal([1, 2], await Source().ToListAsync(CT));
        Assert.Equal(2, await Source().CountAsync(CT));
        Assert.Equal(1, await Source().FirstOrDefaultAsync(CT));
        Assert.Equal(0, await EmptySource().FirstOrDefaultAsync(CT));

        static async IAsyncEnumerable<int> EmptySource()
        {
            await Task.CompletedTask;
            yield break;
        }
    }
}
