namespace OpenAkeneo.RestApiClient.UnitTests;

/// <summary>Shared helpers for AkeneoClient facade tests.</summary>
internal static class FacadeTestKit
{
    /// <summary>Queues a token response followed by <paramref name="responses"/>.</summary>
    internal static FakeHttpHandler Handler(params HttpResponseMessage[] responses)
        => new([FakeHttpHandler.TokenResponse(), .. responses]);

    /// <summary>Builds a facade client over the fake handler.</summary>
    internal static AkeneoClient Client(FakeHttpHandler handler)
        => new(Helpers.BuildService(handler));

    /// <summary>HAL page with N empty items and an optional next link / total count.</summary>
    internal static HttpResponseMessage HalPage(string itemsJson = "{}", string? nextHref = null, int? itemsCount = null)
    {
        var links = nextHref is null ? "{}" : $$$"""{"next":{"href":"{{{nextHref}}}"}}""";
        var count = itemsCount is null ? "" : $$$""","items_count":{{{itemsCount}}}""";
        return FakeHttpHandler.Ok($$$"""{"_links":{{{links}}},"_embedded":{"items":[{{{itemsJson}}}]}{{{count}}}}""");
    }

    /// <summary>The Nth non-token request URL (display-unescaped for %22/%20-safe assertions).</summary>
    internal static string UrlOf(FakeHttpHandler handler, int apiCallIndex = 0)
        => Uri.UnescapeDataString(handler.Captured.Where(r => !r.RequestUri.Contains("/oauth/")).ElementAt(apiCallIndex).RequestUri);

    /// <summary>The Nth non-token captured request.</summary>
    internal static CapturedRequest RequestOf(FakeHttpHandler handler, int apiCallIndex = 0)
        => handler.Captured.Where(r => !r.RequestUri.Contains("/oauth/")).ElementAt(apiCallIndex);

    /// <summary>Counts non-token requests.</summary>
    internal static int ApiCallCount(FakeHttpHandler handler)
        => handler.Captured.Count(r => !r.RequestUri.Contains("/oauth/"));
}
