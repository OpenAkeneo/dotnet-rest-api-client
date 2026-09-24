using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient.SandboxTests;

public class UtilityTests : IClassFixture<TestBase>
{
    private readonly TestBase _fixture;

    public UtilityTests(TestBase fixture)
    {
        _fixture = fixture;
    }

    // The permissions endpoints take a user UUID (the spec declares the path parameter as
    // format: uuid). These tests previously passed the login "admin", which is not a UUID:
    // tenants that answered it with a 404 made them skip and look green, while this tenant
    // faults with a 500 after ~11s. Since the API exposes no users endpoint, a real UUID
    // cannot be discovered at runtime - it comes from optional test configuration, and the
    // tests skip without it rather than sending a value the endpoint cannot accept.
    private const string MissingUuidReason =
        "AkeneoSettings:TestUserUuid is not configured - set it to a real user UUID on the test tenant "
        + "to exercise the permissions endpoints (the API has no users endpoint to discover one).";

    [Fact]
    public async Task GetUserChannelsPermissionsAsync_ReturnsPermissionsOrForbidden()
    {
        Assert.SkipWhen(string.IsNullOrWhiteSpace(_fixture.TestUserUuid), MissingUuidReason);

        try
        {
            var result = await _fixture.Context.GetUserChannelsPermissionsAsync(
                _fixture.TestUserUuid!, TestContext.Current.CancellationToken);
            Assert.NotNull(result);
            Assert.Equal(_fixture.TestUserUuid, result.UserUuid);
        }
        catch (Exception ex) when (ex.Message.Contains("Forbidden") || ex.Message.Contains("NotFound"))
        {
            Assert.Skip($"Endpoint forbidden or user not found: {ex.Message}");
        }
    }

    [Fact]
    public async Task GetUserLocalesPermissionsAsync_ReturnsPermissionsOrForbidden()
    {
        Assert.SkipWhen(string.IsNullOrWhiteSpace(_fixture.TestUserUuid), MissingUuidReason);

        try
        {
            var result = await _fixture.Context.GetUserLocalesPermissionsAsync(
                _fixture.TestUserUuid!, TestContext.Current.CancellationToken);
            Assert.NotNull(result);
            Assert.Equal(_fixture.TestUserUuid, result.UserUuid);
        }
        catch (Exception ex) when (ex.Message.Contains("Forbidden") || ex.Message.Contains("NotFound"))
        {
            Assert.Skip($"Endpoint forbidden or user not found: {ex.Message}");
        }
    }

    [Fact]
    public async Task GetApiOverviewAsync_ReturnsOverview()
    {
        var result = await _fixture.Context.GetApiOverviewAsync(TestContext.Current.CancellationToken);
        Assert.NotNull(result);
        Assert.NotNull(result.Host);
        Assert.NotNull(result.Routes);
    }

    [Fact]
    public async Task GetExtensionListAsync_ReturnsExtensionsOrForbidden()
    {
        try
        {
            var result = await _fixture.Context.GetExtensionListAsync(TestContext.Current.CancellationToken);
            Assert.NotNull(result);
        }
        // NOTE: NotFound is intentionally NOT swallowed here. A 404 means the endpoint path is
        // wrong (routing bug), which must fail the test. Forbidden means the feature is not
        // enabled on this tier, which is an environmental skip.
        catch (Exception ex) when (ex.Message.Contains("Forbidden"))
        {
            Assert.Skip($"Feature might not be enabled on this tier: {ex.Message}");
        }
    }

    [Fact]
    public async Task GetModelizationSuggestionListAsync_ReturnsListOrForbidden()
    {
        try
        {
            var result = await _fixture.Context.GetModelizationSuggestionListAsync(limit: 5, ct: TestContext.Current.CancellationToken);
            Assert.NotNull(result);
        }
        // NOTE: NotFound is intentionally NOT swallowed here. A 404 means the endpoint path is
        // wrong (routing bug), which must fail the test. Forbidden/UnprocessableEntity mean the
        // Data Architect feature is not enabled, which is an environmental skip.
        catch (Exception ex) when (ex.Message.Contains("Forbidden") || ex.Message.Contains("UnprocessableEntity"))
        {
            Assert.Skip($"Data Architect might not be enabled: {ex.Message}");
        }
    }
}
