using System.Net;
using OpenAkeneo.RestApiClient.Models;
using static OpenAkeneo.RestApiClient.UnitTests.FacadeTestKit;

namespace OpenAkeneo.RestApiClient.UnitTests;

/// <summary>
/// Facade P3 — reference entities and asset families: nested navigation URLs, keyset
/// (<c>search_after</c>) pagination with loop guards, JSON-array bulk formats, and the
/// cross-entity records endpoint.
/// </summary>
public class FacadeCursorDomainsTests
{
    private static readonly CancellationToken CT = TestContext.Current.CancellationToken;

    // -------------------------------------------------------------------------
    // Reference entities — tree navigation
    // -------------------------------------------------------------------------

    [Fact]
    public async Task ReferenceEntities_EntityAttributeOptionRecord_Urls()
    {
        var handler = Handler(
            FakeHttpHandler.Ok("{}"),                      // entity get
            FakeHttpHandler.Ok("[]"),                      // attributes list (bare array)
            FakeHttpHandler.Ok("{}"),                      // attribute get
            FakeHttpHandler.Ok("[]"),                      // options list (bare array)
            FakeHttpHandler.Ok("{}"),                      // option get
            FakeHttpHandler.Ok("{}"),                      // record get
            FakeHttpHandler.NoContent(), FakeHttpHandler.Ok("{}"));  // record upsert
        var client = Client(handler);
        var brands = client.ReferenceEntities["brands"];

        await brands.GetAsync(CT);
        await brands.Attributes.ListAsync(CT);
        await brands.Attributes["label"].GetAsync(CT);
        await brands.Attributes["seg"].Options.ListAsync(CT);
        await brands.Attributes["seg"].Options.GetAsync("opt1", CT);
        await brands.Records["nike"].GetAsync(CT);
        await brands.Records.UpsertAsync(new ReferenceEntityRecord { Code = "nike" }, CT);

        Assert.EndsWith("/reference-entities/brands", UrlOf(handler, 0));
        Assert.EndsWith("/reference-entities/brands/attributes", UrlOf(handler, 1));
        Assert.EndsWith("/reference-entities/brands/attributes/label", UrlOf(handler, 2));
        Assert.EndsWith("/reference-entities/brands/attributes/seg/options", UrlOf(handler, 3));
        Assert.EndsWith("/reference-entities/brands/attributes/seg/options/opt1", UrlOf(handler, 4));
        Assert.EndsWith("/reference-entities/brands/records/nike", UrlOf(handler, 5));
        Assert.Equal(HttpMethod.Patch, RequestOf(handler, 6).Method);
        Assert.EndsWith("/reference-entities/brands/records/nike", UrlOf(handler, 6));
    }

    [Fact]
    public async Task ReferenceEntities_Upserts_ForEntityAttributeAndOption()
    {
        var handler = Handler(
            FakeHttpHandler.NoContent(), FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.NoContent(), FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.NoContent(), FakeHttpHandler.Ok("{}"));
        var client = Client(handler);

        await client.ReferenceEntities.UpsertAsync(new ReferenceEntity { Code = "brands" }, CT);
        await client.ReferenceEntities["brands"].Attributes.UpsertAsync(new ReferenceEntityAttribute { Code = "label" }, CT);
        await client.ReferenceEntities["brands"].Attributes["seg"].Options.UpsertAsync(new ReferenceEntityAttributeOption { Code = "opt1" }, CT);

        Assert.EndsWith("/reference-entities/brands", UrlOf(handler, 0));
        Assert.EndsWith("/reference-entities/brands/attributes/label", UrlOf(handler, 2));
        Assert.EndsWith("/reference-entities/brands/attributes/seg/options/opt1", UrlOf(handler, 4));
    }

    [Fact]
    public async Task ReferenceEntityRecords_QueryParameters_AndCursorStreaming()
    {
        var handler = Handler(
            HalPage("{}", "/api/rest/v1/reference-entities/brands/records?search_after=c1"),
            HalPage());
        var client = Client(handler);

        var count = await client.ReferenceEntities["brands"].Records
            .StreamAsync(new RecordQuery { Search = "s", Channel = "ecommerce", Locales = ["en_US", "de_DE"] }, CT)
            .CountAsync(CT);

        Assert.Equal(2, count);
        var first = UrlOf(handler, 0);
        Assert.Contains("search=s", first);
        Assert.Contains("channel=ecommerce", first);
        Assert.Contains("locales=en_US,de_DE", first);
        Assert.Contains("search_after=c1", UrlOf(handler, 1));
    }

    [Fact]
    public async Task ReferenceEntityRecords_UpsertMany_UsesJsonArrayFormat()
    {
        var handler = Handler(FakeHttpHandler.Json(HttpStatusCode.OK, """[{"code":"r1","status_code":201}]"""));
        var result = await Client(handler).ReferenceEntities["brands"].Records
            .UpsertManyAsync([new ReferenceEntityRecord { Code = "r1" }], CT);

        var request = RequestOf(handler);
        Assert.Equal("application/json", request.ContentType);
        Assert.StartsWith("[", request.Body);
        Assert.EndsWith("/reference-entities/brands/records", UrlOf(handler));
        Assert.True(result.AllSucceeded);
        Assert.Equal(1, result[0].Line); // synthesised
    }

    [Fact]
    public async Task AllRecords_FiltersByEntity_AndFollowsCursor()
    {
        var handler = Handler(
            HalPage("{}", "/api/rest/v1/reference-entities/records?search_after=c1"),
            HalPage());
        var count = await Client(handler).ReferenceEntities.AllRecords.StreamAsync("brands", ct: CT).CountAsync(CT);

        Assert.Equal(2, count);
        Assert.Contains("/reference-entities/records?", UrlOf(handler, 0));
        Assert.Contains("reference_entity=brands", UrlOf(handler, 0));
        Assert.Contains("search_after=c1", UrlOf(handler, 1));
    }

    [Fact]
    public async Task ReferenceEntityMedia_DownloadStreamUpload_TargetExpectedUrls()
    {
        var handler = Handler(
            FakeHttpHandler.Ok("bytes"),
            FakeHttpHandler.Ok("stream"),
            FakeHttpHandler.CreatedWithMediaFileCodeHeader("a/b/logo.png"));
        var client = Client(handler);

        await client.ReferenceEntities.MediaFiles.DownloadAsync("a/b/logo.png", CT);
        await using (await client.ReferenceEntities.MediaFiles.OpenReadAsync("a/b/logo.png", CT)) { }
        var code = await client.ReferenceEntities.MediaFiles.UploadAsync("img"u8.ToArray(), "logo.png", "image/png", CT);

        Assert.EndsWith("/reference-entities-media-files/a/b/logo.png", UrlOf(handler, 0));
        Assert.EndsWith("/reference-entities-media-files/a/b/logo.png", UrlOf(handler, 1));
        Assert.EndsWith("/reference-entities-media-files", UrlOf(handler, 2));
        Assert.Equal("a/b/logo.png", code);
    }

    // -------------------------------------------------------------------------
    // Asset families — tree navigation
    // -------------------------------------------------------------------------

    [Fact]
    public async Task AssetFamilies_FamilyAttributeOptionAsset_Urls()
    {
        var handler = Handler(
            FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.Ok("[]"),
            FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.Ok("[]"),
            FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.NoContent());
        var client = Client(handler);
        var packshots = client.AssetFamilies["packshots"];

        await packshots.GetAsync(CT);
        await packshots.Attributes.ListAsync(CT);
        await packshots.Attributes["media"].GetAsync(CT);
        await packshots.Attributes["tags"].Options.ListAsync(CT);
        await packshots.Attributes["tags"].Options.GetAsync("new", CT);
        await packshots.Assets["asset-1"].GetAsync(CT);
        await packshots.Assets["asset-1"].DeleteAsync(CT);

        Assert.EndsWith("/asset-families/packshots", UrlOf(handler, 0));
        Assert.EndsWith("/asset-families/packshots/attributes", UrlOf(handler, 1));
        Assert.EndsWith("/asset-families/packshots/attributes/media", UrlOf(handler, 2));
        Assert.EndsWith("/asset-families/packshots/attributes/tags/options", UrlOf(handler, 3));
        Assert.EndsWith("/asset-families/packshots/attributes/tags/options/new", UrlOf(handler, 4));
        Assert.EndsWith("/asset-families/packshots/assets/asset-1", UrlOf(handler, 5));
        Assert.Equal(HttpMethod.Delete, RequestOf(handler, 6).Method);
    }

    [Fact]
    public async Task Assets_QuerySearchAndCursorStreaming()
    {
        var handler = Handler(
            HalPage("{}", "/api/rest/v1/asset-families/packshots/assets?search_after=c1"),
            HalPage());
        var count = await Client(handler).AssetFamilies["packshots"].Assets
            .StreamAsync(new AssetQuery { Search = "s", PageSize = 50 }, CT)
            .CountAsync(CT);

        Assert.Equal(2, count);
        Assert.Contains("limit=50", UrlOf(handler, 0));
        Assert.Contains("search=s", UrlOf(handler, 0));
        Assert.Contains("search_after=c1", UrlOf(handler, 1));
    }

    [Fact]
    public async Task Assets_UpsertMany_UsesJsonArrayFormat()
    {
        var handler = Handler(FakeHttpHandler.Json(HttpStatusCode.OK, """[{"code":"a1","status_code":201},{"code":"a2","status_code":204}]"""));
        var result = await Client(handler).AssetFamilies["packshots"].Assets
            .UpsertManyAsync([new Asset { Code = "a1" }, new Asset { Code = "a2" }], CT);

        Assert.Equal("application/json", RequestOf(handler).ContentType);
        Assert.EndsWith("/asset-families/packshots/assets", UrlOf(handler));
        Assert.True(result.AllSucceeded);
        Assert.Equal(2, result[1].Line);
    }

    [Fact]
    public async Task AssetFamily_AndNestedUpserts_TargetExpectedUrls()
    {
        var handler = Handler(
            FakeHttpHandler.NoContent(), FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.NoContent(), FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.NoContent(), FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.NoContent(), FakeHttpHandler.Ok("{}"));
        var client = Client(handler);

        await client.AssetFamilies.UpsertAsync(new AssetFamily { Code = "packshots" }, CT);
        await client.AssetFamilies["packshots"].Attributes.UpsertAsync(new AssetAttribute { Code = "media", Type = "media_file" }, CT);
        await client.AssetFamilies["packshots"].Attributes["tags"].Options.UpsertAsync(new AssetAttributeOption { Code = "new" }, CT);
        await client.AssetFamilies["packshots"].Assets.UpsertAsync(new Asset { Code = "asset-1" }, CT);

        Assert.EndsWith("/asset-families/packshots", UrlOf(handler, 0));
        Assert.EndsWith("/asset-families/packshots/attributes/media", UrlOf(handler, 2));
        Assert.EndsWith("/asset-families/packshots/attributes/tags/options/new", UrlOf(handler, 4));
        Assert.EndsWith("/asset-families/packshots/assets/asset-1", UrlOf(handler, 6));
    }

    // -------------------------------------------------------------------------
    // Cursor loop guards
    // -------------------------------------------------------------------------

    [Fact]
    public async Task CursorStreamers_Terminate_OnMissingNextOrMissingCursor()
    {
        // Missing next link.
        Assert.Equal(1, await Client(Handler(HalPage())).ReferenceEntities.StreamAsync(CT).CountAsync(CT));
        Assert.Equal(1, await Client(Handler(HalPage())).AssetFamilies.StreamAsync(CT).CountAsync(CT));

        // Next link WITHOUT a resolvable cursor must stop, not spin.
        Assert.Equal(1, await Client(Handler(HalPage("{}", "/api/rest/v1/reference-entities?limit=10")))
            .ReferenceEntities.StreamAsync(CT).CountAsync(CT));
        Assert.Equal(1, await Client(Handler(HalPage("{}", "/api/rest/v1/asset-families?limit=10")))
            .AssetFamilies.StreamAsync(CT).CountAsync(CT));
    }

    [Fact]
    public async Task CursorPageContinuation_FollowsSearchAfter()
    {
        var handler = Handler(
            HalPage("{}", "/api/rest/v1/asset-families?search_after=fam-c1"),
            HalPage());
        var page1 = await Client(handler).AssetFamilies.ListAsync(CT);

        Assert.True(page1.HasNext);
        var page2 = await page1.GetNextAsync(CT);
        Assert.NotNull(page2);
        Assert.Contains("search_after=fam-c1", UrlOf(handler, 1));
        Assert.False(page2!.HasNext);
    }
}
