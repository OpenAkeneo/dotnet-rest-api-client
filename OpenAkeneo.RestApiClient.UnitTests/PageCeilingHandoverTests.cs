using static OpenAkeneo.RestApiClient.UnitTests.FacadeTestKit;

namespace OpenAkeneo.RestApiClient.UnitTests;

/// <summary>
/// Regression tests for Akeneo's 10 000-item page-pagination ceiling.
///
/// Akeneo answers any page-number request whose <c>page * limit</c> exceeds 10 000 with a
/// 422 telling the caller to use <c>search_after</c> instead. A caller that simply walks a
/// listing to its end (<see cref="Page{T}.GetNextAsync"/> in a loop) would hit that wall on
/// page 101 at the default limit of 100 - through no fault of its own, and with no way to
/// avoid it short of knowing about the cap and picking a different method up front.
///
/// The paginator therefore hands the walk over to keyset pagination at the ceiling, seeded
/// from the cursor Akeneo already puts on the <c>next</c> link. These tests pin that: the
/// handover happens at the right page, it is seeded with the right cursor, it sticks for
/// every page after it, and it does not disturb ordinary short listings.
/// </summary>
public class PageCeilingHandoverTests
{
    private static readonly CancellationToken CT = TestContext.Current.CancellationToken;

    private const string ProductsPath = "/api/rest/v1/products-uuid";

    private static string ProductJson(string uuid) =>
        "{\"uuid\":\"" + uuid + "\",\"enabled\":true,\"values\":{}}";

    /// <summary>A HAL page whose <c>next</c> link carries a cursor, as Akeneo's does.</summary>
    private static string HalPage(string? nextCursor, params string[] items) =>
        "{\"_links\":{\"self\":{\"href\":\"" + ProductsPath + "\"}"
        + (nextCursor is null ? "" : ",\"next\":{\"href\":\"" + ProductsPath + "?limit=100&search_after=" + nextCursor + "\"}")
        + "},\"_embedded\":{\"items\":[" + string.Join(",", items) + "]}}";

    /// <summary>Walks a page chain to its end, returning the URL of every API request made.</summary>
    private static async Task<IReadOnlyList<string>> WalkAsync(FakeHttpHandler handler, Page<Models.ProductUuid> first)
    {
        var page = first;
        while (await page.GetNextAsync(CT) is { } next)
            page = next;

        return handler.Captured
            .Where(r => !r.RequestUri.Contains("/oauth/"))
            .Select(r => r.RequestUri)
            .ToList();
    }

    [Fact]
    public async Task ListAsync_WalkedToTheEnd_SwitchesToSearchAfterAtTheCeiling()
    {
        // 100 pages of 100 exhausts the ceiling exactly; the walk must continue past it by
        // cursor. Every response carries a next link, so only the final page stops the walk.
        var responses = new List<HttpResponseMessage>();
        for (var i = 1; i <= 101; i++)
            responses.Add(FakeHttpHandler.Ok(HalPage("cursor" + i, ProductJson("u" + i))));
        responses.Add(FakeHttpHandler.Ok(HalPage(null, ProductJson("last"))));

        var handler = Handler(responses.ToArray());
        var client = Client(handler);

        var urls = await WalkAsync(handler, await client.Products.ListAsync(ct: CT));

        // Pages 1..100 stay on page numbers: page*limit is still within the ceiling.
        Assert.Contains("page=1", urls[0]);
        Assert.Contains("page=100", urls[99]);
        Assert.DoesNotContain("search_after", urls[99]);

        // Page 100 * limit 100 == 10 000, so the NEXT request is the one that would 422. It
        // must instead go out as a cursor request seeded from page 100's next link.
        Assert.DoesNotContain("page=", urls[100]);
        Assert.Contains("search_after=cursor100", urls[100]);
        Assert.Contains("pagination_type=search_after", urls[100]);

        // ...and the handover sticks: the page after it advances the cursor again rather
        // than reverting to page numbers.
        Assert.DoesNotContain("page=", urls[101]);
        Assert.Contains("search_after=cursor101", urls[101]);
    }

    [Fact]
    public async Task ListAsync_ShortListing_NeverMentionsSearchAfter()
    {
        // The common case must be untouched: a listing that ends well before the ceiling
        // stays on plain page numbers.
        var handler = Handler(
            FakeHttpHandler.Ok(HalPage("c1", ProductJson("u1"))),
            FakeHttpHandler.Ok(HalPage(null, ProductJson("u2"))));
        var client = Client(handler);

        var urls = await WalkAsync(handler, await client.Products.ListAsync(ct: CT));

        Assert.Equal(2, urls.Count);
        Assert.Contains("page=1", urls[0]);
        Assert.Contains("page=2", urls[1]);
        Assert.DoesNotContain(urls, u => u.Contains("search_after"));
    }

    [Fact]
    public async Task ListAsync_CeilingReachedWithNoCursorOnNextLink_StopsInsteadOf422()
    {
        // A next link with no cursor leaves nothing to hand over to. Advancing by page number
        // would be the 422; stopping at the ceiling is the only safe move.
        var responses = new List<HttpResponseMessage>();
        for (var i = 1; i < 100; i++)
            responses.Add(FakeHttpHandler.Ok(HalPage("cursor" + i, ProductJson("u" + i))));

        // Page 100's next link has a page param but no search_after.
        responses.Add(FakeHttpHandler.Ok(
            "{\"_links\":{\"self\":{\"href\":\"" + ProductsPath + "\"},\"next\":{\"href\":\""
            + ProductsPath + "?limit=100&page=101\"}},\"_embedded\":{\"items\":["
            + ProductJson("u100") + "]}}"));

        var handler = Handler(responses.ToArray());
        var client = Client(handler);

        var urls = await WalkAsync(handler, await client.Products.ListAsync(ct: CT));

        // Exactly 100 requests: it stopped at the ceiling rather than issuing page 101.
        Assert.Equal(100, urls.Count);
        Assert.DoesNotContain(urls, u => u.Contains("page=101"));
    }

    [Fact]
    public async Task SmallerPageSize_MovesTheHandoverToTheMatchingPage()
    {
        // The ceiling is on items, not pages: at limit=50 the handover belongs at page 200.
        var responses = new List<HttpResponseMessage>();
        for (var i = 1; i <= 200; i++)
            responses.Add(FakeHttpHandler.Ok(HalPage("cursor" + i, ProductJson("u" + i))));
        responses.Add(FakeHttpHandler.Ok(HalPage(null, ProductJson("last"))));

        var handler = Handler(responses.ToArray());
        var client = Client(handler);

        var urls = await WalkAsync(handler, await client.Products.ListAsync(new ProductQuery { PageSize = 50 }, CT));

        Assert.Contains("page=200", urls[199]);
        Assert.DoesNotContain("search_after", urls[199]);
        Assert.Contains("search_after=cursor200", urls[200]);
    }

    // -------------------------------------------------------------------------
    // Explicit page numbers past the ceiling fail locally, not as an opaque 422
    // -------------------------------------------------------------------------

    [Fact]
    public async Task GetProductUuidListAsync_PageBeyondCeiling_ThrowsWithActionableMessage()
    {
        var ctx = Helpers.BuildContext(Handler());

        // page 101 * limit 100 = 10 100: exactly the request that produced the original 422.
        var ex = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => ctx.GetProductUuidListAsync(page: 101, limit: 100, ct: CT));

        Assert.Contains("10,000", ex.Message);
        Assert.Contains("search_after", ex.Message);
    }

    // -------------------------------------------------------------------------
    // The raw-dictionary overloads pass query parameters straight through, so they
    // carry the same guard - a hand-written page must not reach Akeneo as a 422.
    // -------------------------------------------------------------------------

    [Fact]
    public async Task RawQueryOverload_PageBeyondCeiling_ThrowsBeforeAnyRequest()
    {
        var handler = Handler(FakeHttpHandler.TokenResponse());
        var ctx = Helpers.BuildContext(handler);

        var ex = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => ctx.GetProductUuidListAsync(
                new Dictionary<string, string> { ["page"] = "101", ["limit"] = "100" }, CT));

        Assert.Contains("10,000", ex.Message);
        Assert.Contains("search_after", ex.Message);

        // It failed locally: no API call was made.
        Assert.Equal(0, ApiCallCount(handler));
    }

    [Fact]
    public async Task RawQueryOverload_KeysetQuery_IsNeverRejected()
    {
        // search_after has no ceiling, so a cursor query must pass through untouched
        // however large a page value happens to sit alongside it.
        var ctx = Helpers.BuildContext(Handler(
            FakeHttpHandler.Ok(HalPage(null, ProductJson("u1")))));

        var ex = await Record.ExceptionAsync(() => ctx.GetProductUuidListAsync(
            new Dictionary<string, string>
            {
                ["search_after"] = "cursor",
                ["page"] = "9999",
                ["limit"] = "100"
            }, CT));

        Assert.Null(ex);
    }

    [Fact]
    public async Task RawQueryOverload_WithinCeiling_IsAccepted()
    {
        var ctx = Helpers.BuildContext(Handler(
            FakeHttpHandler.Ok(HalPage(null, ProductJson("u1")))));

        var ex = await Record.ExceptionAsync(() => ctx.GetProductUuidListAsync(
            new Dictionary<string, string> { ["page"] = "100", ["limit"] = "100" }, CT));

        Assert.Null(ex);
    }

    [Fact]
    public async Task RawQueryOverload_OmittedLimit_AssumesAkeneosDefaultOf100()
    {
        // No limit in the dictionary: Akeneo's own default of 100 applies, so page 101
        // is still over the ceiling.
        var ctx = Helpers.BuildContext(Handler(FakeHttpHandler.TokenResponse()));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => ctx.GetProductUuidListAsync(
                new Dictionary<string, string> { ["page"] = "101" }, CT));
    }

    [Fact]
    public async Task GetProductUuidListAsync_LastPageWithinCeiling_IsAccepted()
    {
        // Boundary: page 100 * limit 100 = 10 000 is the last legal page-number request.
        var ctx = Helpers.BuildContext(Handler(
            FakeHttpHandler.Ok(HalPage(null, ProductJson("u1")))));

        var ex = await Record.ExceptionAsync(() => ctx.GetProductUuidListAsync(page: 100, limit: 100, ct: CT));
        Assert.Null(ex);
    }
}
