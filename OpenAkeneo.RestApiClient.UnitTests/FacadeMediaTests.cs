using static OpenAkeneo.RestApiClient.UnitTests.FacadeTestKit;

namespace OpenAkeneo.RestApiClient.UnitTests;

/// <summary>
/// Facade P5 — MediaTarget typed link targets and uploads on all four media families,
/// including target-kind validation and stream-overload buffering.
/// </summary>
public class FacadeMediaTests
{
    private static readonly CancellationToken CT = TestContext.Current.CancellationToken;

    // -------------------------------------------------------------------------
    // MediaTarget parts
    // -------------------------------------------------------------------------

    [Fact]
    public async Task ProductUpload_SendsProductPart_WithScopeAndLocale()
    {
        var handler = Handler(FakeHttpHandler.CreatedWithLocation("/api/rest/v1/media-files/1/a/photo.jpg"));
        var code = await Client(handler).Products.MediaFiles.UploadAsync(
            "img"u8.ToArray(), "photo.jpg", "image/jpeg",
            MediaTarget.Product("my-sku", "picture", scope: "ecommerce", locale: "en_US"), CT);

        var request = RequestOf(handler);
        Assert.EndsWith("/api/rest/v1/media-files", UrlOf(handler));
        Assert.StartsWith("multipart/form-data", request.ContentType);
        Assert.Contains("name=product", request.Body);
        Assert.Contains("""{"identifier":"my-sku","attribute":"picture","scope":"ecommerce","locale":"en_US"}""", request.Body);
        Assert.Equal("1/a/photo.jpg", code);
    }

    [Fact]
    public async Task ProductModelUpload_SendsProductModelPart()
    {
        var handler = Handler(FakeHttpHandler.CreatedWithLocation("/api/rest/v1/media-files/1/a/photo.jpg"));
        await Client(handler).Products.MediaFiles.UploadAsync(
            "img"u8.ToArray(), "photo.jpg", "image/jpeg",
            MediaTarget.ProductModel("tshirt", "picture"), CT);

        var body = RequestOf(handler).Body;
        Assert.Contains("name=product_model", body);
        Assert.Contains("""{"code":"tshirt","attribute":"picture","scope":null,"locale":null}""", body);
    }

    [Fact]
    public async Task CategoryUpload_SendsCategoryPart()
    {
        var handler = Handler(FakeHttpHandler.CreatedWithLocation("/api/rest/v1/category-media-files/c/1/banner.png"));
        var code = await Client(handler).Categories.MediaFiles.UploadAsync(
            "img"u8.ToArray(), "banner.png", "image/png",
            MediaTarget.Category("sale", "image_1", channel: "ecommerce"), CT);

        var request = RequestOf(handler);
        Assert.EndsWith("/api/rest/v1/category-media-files", UrlOf(handler));
        Assert.Contains("name=category", request.Body);
        Assert.Contains("""{"code":"sale","attribute_code":"image_1","channel":"ecommerce","locale":null}""", request.Body);
        Assert.Equal("c/1/banner.png", code);
    }

    // -------------------------------------------------------------------------
    // Target-kind validation: the wrong factory cannot reach the wire
    // -------------------------------------------------------------------------

    [Fact]
    public async Task ProductUpload_RejectsCategoryTarget()
    {
        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            Client(Handler()).Products.MediaFiles.UploadAsync(
                "x"u8.ToArray(), "f.png", "image/png", MediaTarget.Category("sale", "image_1"), CT));
        Assert.Contains("'product' or 'product_model'", ex.Message);
    }

    [Fact]
    public async Task CategoryUpload_RejectsProductTarget()
    {
        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            Client(Handler()).Categories.MediaFiles.UploadAsync(
                "x"u8.ToArray(), "f.png", "image/png", MediaTarget.Product("sku", "picture"), CT));
        Assert.Contains("'category'", ex.Message);
    }

    [Fact]
    public void MediaTarget_Factories_ValidateRequiredArguments()
    {
        Assert.Throws<ArgumentException>(() => MediaTarget.Product("", "picture"));
        Assert.Throws<ArgumentException>(() => MediaTarget.Product("sku", ""));
        Assert.Throws<ArgumentException>(() => MediaTarget.ProductModel("", "picture"));
        Assert.Throws<ArgumentException>(() => MediaTarget.Category("code", ""));
    }

    // -------------------------------------------------------------------------
    // Targetless uploads (asset + reference-entity media)
    // -------------------------------------------------------------------------

    [Fact]
    public async Task AssetUpload_NeedsNoTarget_ReturnsCode()
    {
        var handler = Handler(FakeHttpHandler.CreatedWithMediaFileCodeHeader("a/b/img.png"));
        var code = await Client(handler).AssetFamilies.MediaFiles.UploadAsync("img"u8.ToArray(), "img.png", "image/png", CT);

        Assert.EndsWith("/api/rest/v1/asset-media-files", UrlOf(handler));
        Assert.DoesNotContain("name=product", RequestOf(handler).Body);
        Assert.Equal("a/b/img.png", code);
    }

    // -------------------------------------------------------------------------
    // Stream overloads buffer (uploads must stay replayable for 429/408 retries)
    // -------------------------------------------------------------------------

    [Fact]
    public async Task StreamUpload_BuffersContent_AndSendsIdenticalBytes()
    {
        var payload = "stream-content-bytes"u8.ToArray();
        var handler = Handler(FakeHttpHandler.CreatedWithMediaFileCodeHeader("a/b/f.bin"));

        using var source = new MemoryStream(payload);
        await Client(handler).AssetFamilies.MediaFiles.UploadAsync(source, "f.bin", "application/octet-stream", CT);

        Assert.Contains("stream-content-bytes", RequestOf(handler).Body);
    }

    [Fact]
    public async Task StreamUpload_WithTarget_AlsoBuffers()
    {
        var handler = Handler(FakeHttpHandler.CreatedWithLocation("/api/rest/v1/media-files/x/f.png"));
        using var source = new MemoryStream("img"u8.ToArray());

        await Client(handler).Products.MediaFiles.UploadAsync(source, "f.png", "image/png",
            MediaTarget.Product("sku", "picture"), CT);

        Assert.Contains("name=product", RequestOf(handler).Body);
        Assert.Contains("img", RequestOf(handler).Body);
    }

    // -------------------------------------------------------------------------
    // Asset media downloads
    // -------------------------------------------------------------------------

    [Fact]
    public async Task AssetMedia_DownloadAndStream_TargetExpectedUrls()
    {
        var handler = Handler(FakeHttpHandler.Ok("bytes"), FakeHttpHandler.Ok("streamed"));
        var client = Client(handler);

        var bytes = await client.AssetFamilies.MediaFiles.DownloadAsync("a/b/img.png", CT);
        await using var stream = await client.AssetFamilies.MediaFiles.OpenReadAsync("a/b/img.png", CT);
        using var reader = new StreamReader(stream);

        Assert.Equal("bytes"u8.ToArray(), bytes);
        Assert.Equal("streamed", await reader.ReadToEndAsync(CT));
        Assert.EndsWith("/asset-media-files/a/b/img.png", UrlOf(handler, 0));
        Assert.EndsWith("/asset-media-files/a/b/img.png", UrlOf(handler, 1));
    }
}
