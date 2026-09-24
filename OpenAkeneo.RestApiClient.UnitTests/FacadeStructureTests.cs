using System.Net;
using OpenAkeneo.RestApiClient.Models;
using static OpenAkeneo.RestApiClient.UnitTests.FacadeTestKit;

namespace OpenAkeneo.RestApiClient.UnitTests;

/// <summary>
/// Facade P2 — request shapes and loop guards for the catalog-structure resources:
/// attributes (+options +groups), families (+variants), categories, channels, locales,
/// currencies, measurement families, association types.
/// </summary>
public class FacadeStructureTests
{
    private static readonly CancellationToken CT = TestContext.Current.CancellationToken;

    // -------------------------------------------------------------------------
    // Attributes + options + groups
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Attributes_ListQueryParameters_AndHandleUrls()
    {
        var handler = Handler(HalPage(), FakeHttpHandler.Ok("{}"), FakeHttpHandler.Json(HttpStatusCode.NotFound, "{}"));
        var client = Client(handler);

        await client.Attributes.ListAsync(new AttributeQuery { Search = "srch", WithCount = true, WithTableSelectOptions = true, PageSize = 10 }, CT);
        await client.Attributes["color"].GetAsync(CT);
        Assert.Null(await client.Attributes["gone"].GetOrDefaultAsync(CT));

        var listUrl = UrlOf(handler, 0);
        Assert.Contains("/api/rest/v1/attributes?", listUrl);
        Assert.Contains("limit=10", listUrl);
        Assert.Contains("search=srch", listUrl);
        Assert.Contains("with_count=true", listUrl);
        Assert.Contains("with_table_select_options=true", listUrl);
        Assert.Contains("page=1", listUrl);
        Assert.EndsWith("/attributes/color", UrlOf(handler, 1));
        Assert.EndsWith("/attributes/gone", UrlOf(handler, 2));
    }

    [Fact]
    public async Task Attributes_UpsertPatchesThenFetches_CreatePostsThenFetches()
    {
        var handler = Handler(
            FakeHttpHandler.NoContent(), FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.Created(""), FakeHttpHandler.Ok("{}"));
        var client = Client(handler);

        await client.Attributes.UpsertAsync(new AkeneoAttribute { Code = "color", Type = "pim_catalog_simpleselect", Group = "other" }, CT);
        await client.Attributes.CreateAsync(new AkeneoAttribute { Code = "size", Type = "pim_catalog_text", Group = "other" }, CT);

        Assert.Equal(HttpMethod.Patch, RequestOf(handler, 0).Method);
        Assert.EndsWith("/attributes/color", UrlOf(handler, 0));
        Assert.EndsWith("/attributes/color", UrlOf(handler, 1)); // fetch-after-patch
        Assert.Equal(HttpMethod.Post, RequestOf(handler, 2).Method);
        Assert.EndsWith("/attributes", UrlOf(handler, 2));
        Assert.EndsWith("/attributes/size", UrlOf(handler, 3)); // fetch-after-create
    }

    [Fact]
    public async Task Attributes_UpsertMany_UsesNdjsonCollectionFormat()
    {
        var handler = Handler(FakeHttpHandler.Text(HttpStatusCode.OK, """{"line":1,"code":"a1","status_code":201}"""));
        var result = await Client(handler).Attributes.UpsertManyAsync(
            [new AkeneoAttribute { Code = "a1", Type = "pim_catalog_text", Group = "other" }], CT);

        Assert.Equal("application/vnd.akeneo.collection+json", RequestOf(handler).ContentType);
        Assert.EndsWith("/api/rest/v1/attributes", UrlOf(handler));
        Assert.True(result.AllSucceeded);
    }

    [Fact]
    public async Task AttributeOptions_FullVerbSet_TargetsNestedUrls()
    {
        var handler = Handler(
            HalPage(), FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.NoContent(), FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.Created(""), FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.Text(HttpStatusCode.OK, """{"line":1,"code":"red","status_code":204}"""));
        var client = Client(handler);
        var options = client.Attributes["color"].Options;

        await options.ListAsync(new ListQuery { WithCount = true }, CT);
        await options["red"].GetAsync(CT);
        await options.UpsertAsync(new AttributeOption { Code = "red" }, CT);
        await options.CreateAsync(new AttributeOption { Code = "blue" }, CT);
        await options.UpsertManyAsync([new AttributeOption { Code = "red" }], CT);

        Assert.Contains("/attributes/color/options?", UrlOf(handler, 0));
        Assert.Contains("with_count=true", UrlOf(handler, 0));
        Assert.EndsWith("/attributes/color/options/red", UrlOf(handler, 1));
        Assert.EndsWith("/attributes/color/options/red", UrlOf(handler, 2));   // PATCH
        Assert.EndsWith("/attributes/color/options", UrlOf(handler, 4));       // POST
        Assert.EndsWith("/attributes/color/options/blue", UrlOf(handler, 5));  // fetch-after-create
        Assert.EndsWith("/attributes/color/options", UrlOf(handler, 6));       // bulk
    }

    [Fact]
    public async Task AttributeGroups_LiveUnderAttributesNamespace()
    {
        var handler = Handler(
            HalPage(), FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.NoContent(), FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.Text(HttpStatusCode.OK, """{"line":1,"code":"g1","status_code":201}"""));
        var client = Client(handler);

        await client.Attributes.Groups.ListAsync(new SearchListQuery { Search = "s" }, CT);
        await client.Attributes.Groups["marketing"].GetAsync(CT);
        await client.Attributes.Groups.UpsertAsync(new AttributeGroup { Code = "marketing" }, CT);
        await client.Attributes.Groups.UpsertManyAsync([new AttributeGroup { Code = "g1" }], CT);

        Assert.Contains("/api/rest/v1/attribute-groups?", UrlOf(handler, 0));
        Assert.Contains("search=s", UrlOf(handler, 0));
        Assert.EndsWith("/attribute-groups/marketing", UrlOf(handler, 1));
        Assert.EndsWith("/attribute-groups/marketing", UrlOf(handler, 2));
        Assert.EndsWith("/attribute-groups", UrlOf(handler, 4));
    }

    // -------------------------------------------------------------------------
    // Families + variants
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Families_AndVariants_TargetExpectedUrls()
    {
        var handler = Handler(
            HalPage(), FakeHttpHandler.Ok("{}"),
            HalPage(), FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.NoContent(), FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.Text(HttpStatusCode.OK, """{"line":1,"code":"v1","status_code":201}"""));
        var client = Client(handler);

        await client.Families.ListAsync(new SearchListQuery { Search = "s", WithCount = true }, CT);
        await client.Families["clothing"].GetAsync(CT);
        await client.Families["clothing"].Variants.ListAsync(ct: CT);
        await client.Families["clothing"].Variants["by_size"].GetAsync(CT);
        await client.Families["clothing"].Variants.UpsertAsync(new FamilyVariant { Code = "by_size" }, CT);
        await client.Families["clothing"].Variants.UpsertManyAsync([new FamilyVariant { Code = "v1" }], CT);

        Assert.Contains("/api/rest/v1/families?", UrlOf(handler, 0));
        Assert.EndsWith("/families/clothing", UrlOf(handler, 1));
        Assert.Contains("/families/clothing/variants?", UrlOf(handler, 2));
        Assert.EndsWith("/families/clothing/variants/by_size", UrlOf(handler, 3));
        Assert.EndsWith("/families/clothing/variants/by_size", UrlOf(handler, 4)); // PATCH
        Assert.EndsWith("/families/clothing/variants", UrlOf(handler, 6));         // bulk
        Assert.Equal("application/vnd.akeneo.collection+json", RequestOf(handler, 6).ContentType);
    }

    // -------------------------------------------------------------------------
    // Categories
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Categories_QueryFlags_AndEnrichedGet()
    {
        var handler = Handler(HalPage(), FakeHttpHandler.Ok("{}"));
        var client = Client(handler);

        await client.Categories.ListAsync(new CategoryQuery { WithPosition = true, WithEnrichedAttributes = true }, CT);
        await client.Categories["master"].GetAsync(withPosition: true, withEnrichedAttributes: true, CT);

        Assert.Contains("with_position=true", UrlOf(handler, 0));
        Assert.Contains("with_enriched_attributes=true", UrlOf(handler, 0));
        Assert.Contains("/categories/master?", UrlOf(handler, 1));
        Assert.Contains("with_position=true", UrlOf(handler, 1));
    }

    [Fact]
    public async Task Categories_MediaDownloads_TargetDownloadUrls()
    {
        var handler = Handler(FakeHttpHandler.Ok("bytes"), FakeHttpHandler.Ok("stream"));
        var client = Client(handler);

        await client.Categories.MediaFiles.DownloadAsync("c/7/banner.png", CT);
        await using (await client.Categories.MediaFiles.OpenReadAsync("c/7/banner.png", CT)) { }

        Assert.EndsWith("/category-media-files/c/7/banner.png/download", UrlOf(handler, 0));
        Assert.EndsWith("/category-media-files/c/7/banner.png/download", UrlOf(handler, 1));
    }

    // -------------------------------------------------------------------------
    // Channels / locales / currencies / measurement families / association types
    // -------------------------------------------------------------------------

    [Fact]
    public async Task ChannelsLocalesCurrencies_TargetExpectedUrls()
    {
        var handler = Handler(
            HalPage(), FakeHttpHandler.Ok("{}"), FakeHttpHandler.NoContent(), FakeHttpHandler.Ok("{}"),
            HalPage(), FakeHttpHandler.Ok("{}"),
            HalPage(), FakeHttpHandler.Ok("{}"));
        var client = Client(handler);

        await client.Channels.ListAsync(ct: CT);
        await client.Channels["ecommerce"].GetAsync(CT);
        await client.Channels.UpsertAsync(new Channel { Code = "b2b" }, CT);
        await client.Locales.ListAsync(ct: CT);
        await client.Locales.GetAsync("en_US", CT);
        await client.Currencies.ListAsync(ct: CT);
        await client.Currencies.GetAsync("EUR", CT);

        Assert.Contains("/api/rest/v1/channels?", UrlOf(handler, 0));
        Assert.EndsWith("/channels/ecommerce", UrlOf(handler, 1));
        Assert.EndsWith("/channels/b2b", UrlOf(handler, 2));
        Assert.Contains("/api/rest/v1/locales?", UrlOf(handler, 4));
        Assert.EndsWith("/locales/en_US", UrlOf(handler, 5));
        Assert.Contains("/api/rest/v1/currencies?", UrlOf(handler, 6));
        Assert.EndsWith("/currencies/EUR", UrlOf(handler, 7));
    }

    [Fact]
    public async Task MeasurementFamilies_ListIsBareArray_UpsertManyParsesPerItemStatuses()
    {
        var handler = Handler(
            FakeHttpHandler.Ok("[]"),
            FakeHttpHandler.Ok("""[{"code":"Weight","status_code":201},{"code":"Bad","status_code":422,"message":"nope"}]"""));
        var client = Client(handler);

        var families = await client.MeasurementFamilies.ListAsync(CT);
        var result = await client.MeasurementFamilies.UpsertManyAsync(
            [new MeasurementFamily { Code = "Weight", StandardUnitCode = "KILOGRAM" }], CT);

        Assert.Empty(families);
        Assert.EndsWith("/api/rest/v1/measurement-families", UrlOf(handler, 0));
        Assert.Equal(HttpMethod.Patch, RequestOf(handler, 1).Method);
        Assert.False(result.AllSucceeded);
        Assert.Equal("Bad", Assert.Single(result.Failures).Key);
        Assert.Equal(1, result[0].Line);
        Assert.Equal(2, result[1].Line); // synthesised absolute lines
    }

    [Fact]
    public async Task AssociationTypes_VerbSet_TargetsExpectedUrls()
    {
        var handler = Handler(
            HalPage(), FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.NoContent(), FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.Created(""), FakeHttpHandler.Ok("{}"));
        var client = Client(handler);

        await client.AssociationTypes.ListAsync(ct: CT);
        await client.AssociationTypes["UPSELL"].GetAsync(CT);
        await client.AssociationTypes.UpsertAsync(new AssociationType { Code = "UPSELL" }, CT);
        await client.AssociationTypes.CreateAsync(new AssociationType { Code = "X_SELL" }, CT);

        Assert.Contains("/api/rest/v1/association-types?", UrlOf(handler, 0));
        Assert.EndsWith("/association-types/UPSELL", UrlOf(handler, 1));
        Assert.EndsWith("/association-types/UPSELL", UrlOf(handler, 2));
        Assert.EndsWith("/association-types", UrlOf(handler, 4));
        Assert.EndsWith("/association-types/X_SELL", UrlOf(handler, 5));
    }

    // -------------------------------------------------------------------------
    // Loop guards: every page-paginated structure streamer terminates
    // -------------------------------------------------------------------------

    [Fact]
    public async Task StructureStreamers_TerminateOnMissingNextLink()
    {
        // Two pages then stop — a broken loop drains the queue and fails loudly.
        Assert.Equal(2, await Client(Handler(HalPage("{}", "/x?page=2"), HalPage())).Attributes.StreamAsync(ct: CT).CountAsync(CT));
        Assert.Equal(2, await Client(Handler(HalPage("{}", "/x?page=2"), HalPage())).Attributes.Groups.StreamAsync(ct: CT).CountAsync(CT));
        Assert.Equal(2, await Client(Handler(HalPage("{}", "/x?page=2"), HalPage())).Attributes["c"].Options.StreamAsync(ct: CT).CountAsync(CT));
        Assert.Equal(2, await Client(Handler(HalPage("{}", "/x?page=2"), HalPage())).Families.StreamAsync(ct: CT).CountAsync(CT));
        Assert.Equal(2, await Client(Handler(HalPage("{}", "/x?page=2"), HalPage())).Families["f"].Variants.StreamAsync(ct: CT).CountAsync(CT));
        Assert.Equal(2, await Client(Handler(HalPage("{}", "/x?page=2"), HalPage())).Categories.StreamAsync(ct: CT).CountAsync(CT));
        Assert.Equal(2, await Client(Handler(HalPage("{}", "/x?page=2"), HalPage())).Channels.StreamAsync(ct: CT).CountAsync(CT));
        Assert.Equal(2, await Client(Handler(HalPage("{}", "/x?page=2"), HalPage())).Locales.StreamAsync(ct: CT).CountAsync(CT));
        Assert.Equal(2, await Client(Handler(HalPage("{}", "/x?page=2"), HalPage())).Currencies.StreamAsync(ct: CT).CountAsync(CT));
        Assert.Equal(2, await Client(Handler(HalPage("{}", "/x?page=2"), HalPage())).AssociationTypes.StreamAsync(ct: CT).CountAsync(CT));
    }

    [Fact]
    public async Task PageContinuation_AdvancesPageNumber_ForStructureLists()
    {
        var handler = Handler(HalPage("{}", "/api/rest/v1/families?page=2", itemsCount: 5), HalPage());
        var page1 = await Client(handler).Families.ListAsync(new SearchListQuery { WithCount = true }, CT);

        Assert.Equal(5, page1.TotalCount);
        var page2 = await page1.GetNextAsync(CT);
        Assert.NotNull(page2);
        Assert.Contains("page=2", UrlOf(handler, 1));
        Assert.Null(await page2!.GetNextAsync(CT));
    }
}
