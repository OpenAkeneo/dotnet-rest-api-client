using System.Net;
using OpenAkeneo.RestApiClient.Models;
using static OpenAkeneo.RestApiClient.UnitTests.FacadeTestKit;

namespace OpenAkeneo.RestApiClient.UnitTests;

/// <summary>
/// Facade P4 — catalogs, workflows, rules, jobs, ui-extensions, data architect, system, and
/// the capabilities probes.
/// </summary>
public class FacadeFeatureDomainsTests
{
    private static readonly CancellationToken CT = TestContext.Current.CancellationToken;

    // -------------------------------------------------------------------------
    // Catalogs
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Catalogs_LifecycleVerbs_TargetExpectedUrls()
    {
        var handler = Handler(
            HalPage(),
            FakeHttpHandler.Created("""{"id":"cat-1"}"""),
            FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.NoContent(), FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.Ok("""{"id":"cat-2"}"""),
            FakeHttpHandler.NoContent());
        var client = Client(handler);

        await client.Catalogs.ListAsync(ct: CT);
        var created = await client.Catalogs.CreateAsync(new Catalog { Name = "My catalog" }, CT);
        await client.Catalogs["cat-1"].GetAsync(CT);
        await client.Catalogs["cat-1"].UpsertAsync(new Catalog { Name = "Renamed" }, CT);
        var duplicate = await client.Catalogs["cat-1"].DuplicateAsync(CT);
        await client.Catalogs["cat-1"].DeleteAsync(CT);

        Assert.Contains("/api/rest/v1/catalogs?", UrlOf(handler, 0));
        Assert.EndsWith("/catalogs", UrlOf(handler, 1));
        Assert.Equal("cat-1", created.Id);
        Assert.EndsWith("/catalogs/cat-1", UrlOf(handler, 2));
        Assert.Equal(HttpMethod.Patch, RequestOf(handler, 3).Method);
        Assert.EndsWith("/catalogs/cat-1/duplicate", UrlOf(handler, 5));
        Assert.Equal("cat-2", duplicate.Id);
        Assert.Equal(HttpMethod.Delete, RequestOf(handler, 6).Method);
    }

    [Fact]
    public async Task CatalogProducts_CursorEndpoints_AndStringUuidPages()
    {
        var handler = Handler(
            FakeHttpHandler.Ok("{}"),
            HalPage("""{"uuid":"p1"}""", "/api/rest/v1/catalogs/cat-1/products?search_after=c1"),
            HalPage("""{"uuid":"p2"}"""),
            FakeHttpHandler.Ok("""{"_links":{},"_embedded":{"items":["u1","u2"]}}"""));
        var client = Client(handler);
        var products = client.Catalogs["cat-1"].Products;

        await products.GetAsync("uuid-9", CT);
        var streamed = await products.StreamAsync(50, CT).CountAsync(CT);
        var uuids = await products.ListUuidsAsync(ct: CT);

        Assert.EndsWith("/catalogs/cat-1/products/uuid-9", UrlOf(handler, 0));
        Assert.Contains("/catalogs/cat-1/products?", UrlOf(handler, 1));
        Assert.Contains("limit=50", UrlOf(handler, 1));
        Assert.Contains("search_after=c1", UrlOf(handler, 2));
        Assert.Equal(2, streamed);
        Assert.Contains("/catalogs/cat-1/product-uuids?", UrlOf(handler, 3));
        Assert.Equal(["u1", "u2"], uuids.ToList());
    }

    [Fact]
    public async Task CatalogMapped_AndMappingSchema_TargetExpectedUrls()
    {
        var handler = Handler(
            FakeHttpHandler.Ok("{}"), FakeHttpHandler.Ok("{}"), FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.Ok("{}"), FakeHttpHandler.NoContent(), FakeHttpHandler.NoContent());
        var client = Client(handler);
        var catalog = client.Catalogs["cat-1"];

        await catalog.Mapped.GetProductsRawAsync(50, "m-cur", CT);
        await catalog.Mapped.GetModelsRawAsync(ct: CT);
        await catalog.Mapped.GetModelVariantsRawAsync("model-1", ct: CT);
        await catalog.MappingSchema.GetAsync(CT);
        await catalog.MappingSchema.SetAsync("""{"$schema":"x"}""", CT);
        await catalog.MappingSchema.DeleteAsync(CT);

        Assert.Contains("/catalogs/cat-1/mapped-products?limit=50", UrlOf(handler, 0));
        Assert.Contains("search_after=m-cur", UrlOf(handler, 0));
        Assert.Contains("/catalogs/cat-1/mapped-models?limit=100", UrlOf(handler, 1));
        Assert.Contains("/catalogs/cat-1/mapped-models/model-1/variants?", UrlOf(handler, 2));
        Assert.EndsWith("/catalogs/cat-1/mapping-schemas/product", UrlOf(handler, 3));
        Assert.Equal(HttpMethod.Put, RequestOf(handler, 4).Method);
        Assert.Equal(HttpMethod.Delete, RequestOf(handler, 5).Method);
    }

    // -------------------------------------------------------------------------
    // Workflows
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Workflows_ReadsAndExecutions_TargetExpectedUrls()
    {
        var handler = Handler(
            HalPage(), FakeHttpHandler.Ok("{}"), HalPage(),
            FakeHttpHandler.Created("[]"));
        var client = Client(handler);

        await client.Workflows.ListAsync(ct: CT);
        await client.Workflows["wf-1"].GetAsync(CT);
        await client.Workflows.StepAssignees("step-1").ListAsync(ct: CT);
        await client.Workflows.StartExecutionsAsync(
            [WorkflowExecutionRequest.ForProduct("wf-1", "prod-1"), WorkflowExecutionRequest.ForProductModel("wf-1", "model-1")], CT);

        Assert.Contains("/api/rest/v1/workflows?", UrlOf(handler, 0));
        Assert.EndsWith("/workflows/wf-1", UrlOf(handler, 1));
        Assert.Contains("/workflows/steps/step-1/assignees?", UrlOf(handler, 2));
        var executions = RequestOf(handler, 3);
        Assert.EndsWith("/workflows/executions", UrlOf(handler, 3));
        Assert.Contains("""{"workflow":{"uuid":"wf-1"},"product":{"uuid":"prod-1"}}""", executions.Body);
        Assert.Contains("""{"workflow":{"uuid":"wf-1"},"product_model":{"code":"model-1"}}""", executions.Body);
    }

    [Fact]
    public async Task WorkflowTasks_QueryAndActions_SendExpectedPayloads()
    {
        var handler = Handler(
            HalPage(),
            FakeHttpHandler.NoContent(), FakeHttpHandler.NoContent(), FakeHttpHandler.NoContent());
        var client = Client(handler);

        await client.Workflows.Tasks.ListAsync(new WorkflowTaskQuery { Search = "s", WithAttributes = true }, CT);
        await client.Workflows.Tasks["t1"].CompleteAsync(CT);
        await client.Workflows.Tasks["t1"].ApproveAsync(CT);
        await client.Workflows.Tasks["t1"].RejectAsync("step-9", """{"name":[{"comment":"bad","locale":null,"scope":null}]}""", CT);

        Assert.Contains("/workflows/tasks?", UrlOf(handler, 0));
        Assert.Contains("search=s", UrlOf(handler, 0));
        Assert.Contains("with_attributes=true", UrlOf(handler, 0));
        Assert.Contains("\"status\":\"completed\"", RequestOf(handler, 1).Body);
        Assert.Contains("\"status\":\"approved\"", RequestOf(handler, 2).Body);
        var reject = RequestOf(handler, 3);
        Assert.Contains("\"status\":\"rejected\"", reject.Body);
        Assert.Contains("\"send_back_to_step_uuid\":\"step-9\"", reject.Body);
        Assert.Contains("\"rejected_attributes\"", reject.Body);
        Assert.All(new[] { 1, 2, 3 }, i => Assert.EndsWith("/workflows/tasks/t1", UrlOf(handler, i)));
    }

    // -------------------------------------------------------------------------
    // Rules
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Rules_QueryFilters_AndPutReplaceSemantics()
    {
        var handler = Handler(
            HalPage(),
            FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.NoContent(), FakeHttpHandler.Ok("{}"));
        var client = Client(handler);

        await client.Rules.ListAsync(new RuleQuery { Codes = ["r1", "r2"], Type = "product", ExecutionType = "manual", Enabled = false, WithCount = true }, CT);
        await client.Rules["r1"].GetAsync(CT);
        await client.Rules.UpsertAsync(new RuleDefinition { Code = "r1", Type = "product" }, CT);

        var listUrl = UrlOf(handler, 0);
        Assert.Contains("codes=r1,r2", listUrl);
        Assert.Contains("type=product", listUrl);
        Assert.Contains("execution_type=manual", listUrl);
        Assert.Contains("enabled=false", listUrl);
        Assert.EndsWith("/rule-definitions/r1", UrlOf(handler, 1));
        Assert.Equal(HttpMethod.Put, RequestOf(handler, 2).Method); // replace, not merge
        Assert.EndsWith("/rule-definitions/r1", UrlOf(handler, 3)); // fetch-after-put
    }

    // -------------------------------------------------------------------------
    // Jobs
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Jobs_LaunchExportAndImport_SendExpectedBodies()
    {
        var handler = Handler(FakeHttpHandler.Ok("{}"), FakeHttpHandler.Ok("{}"), FakeHttpHandler.Ok("{}"));
        var client = Client(handler);

        await client.Jobs.Exports("my_export").LaunchAsync(isDryRun: true, ct: CT);
        await client.Jobs.Imports("my_import").LaunchAsync(importMode: "add_or_update", ct: CT);
        await client.Jobs.Imports("my_import").LaunchAsync(ct: CT);

        Assert.EndsWith("/jobs/export/my_export", UrlOf(handler, 0));
        Assert.Contains("\"is_dry_run\":true", RequestOf(handler, 0).Body);
        Assert.EndsWith("/jobs/import/my_import", UrlOf(handler, 1));
        Assert.Contains("\"import_mode\":\"add_or_update\"", RequestOf(handler, 1).Body);
        Assert.DoesNotContain("import_mode", RequestOf(handler, 2).Body);
    }

    // -------------------------------------------------------------------------
    // UI extensions / Data Architect / System
    // -------------------------------------------------------------------------

    [Fact]
    public async Task UiExtensions_CrudAndFileUpdate_TargetExpectedUrls()
    {
        var handler = Handler(
            FakeHttpHandler.Ok("[]"),
            FakeHttpHandler.Created("""{"uuid":"ext-1"}"""),
            FakeHttpHandler.Ok("""{"uuid":"ext-1"}"""),
            FakeHttpHandler.Ok("""{"uuid":"ext-1"}"""),
            FakeHttpHandler.NoContent());
        var client = Client(handler);

        await client.UiExtensions.ListAsync(CT);
        var created = await client.UiExtensions.CreateAsync(new Extension { Name = "ext", Type = "iframe" }, CT);
        await client.UiExtensions["ext-1"].UpsertAsync(new Extension { Name = "renamed" }, CT);
        await client.UiExtensions["ext-1"].UpdateWithFileAsync("js"u8.ToArray(), "e.js", new Dictionary<string, string> { ["version"] = "2" }, ct: CT);
        await client.UiExtensions["ext-1"].DeleteAsync(CT);

        Assert.EndsWith("/api/rest/v1/ui-extensions", UrlOf(handler, 0));
        Assert.Equal("ext-1", created.Uuid);
        Assert.Equal(HttpMethod.Patch, RequestOf(handler, 2).Method);
        var fileUpdate = RequestOf(handler, 3);
        Assert.StartsWith("multipart/form-data", fileUpdate.ContentType);
        Assert.Contains("name=version", fileUpdate.Body);
        Assert.Equal(HttpMethod.Delete, RequestOf(handler, 4).Method);
        Assert.All(new[] { 2, 3, 4 }, i => Assert.EndsWith("/ui-extensions/ext-1", UrlOf(handler, i)));
    }

    [Fact]
    public async Task DataArchitect_SuggestionFlow_TargetsExpectedUrls()
    {
        var handler = Handler(
            HalPage(), FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.Created("{}"), FakeHttpHandler.Ok("{}"), FakeHttpHandler.NoContent());
        var client = Client(handler);

        await client.DataArchitect.ListSuggestionsAsync(ct: CT);
        await client.DataArchitect.GetSuggestionAsync("s1", CT);
        await client.DataArchitect.SuggestAttributeAsync("""{"code":"c"}""", CT);
        await client.DataArchitect.ApproveSuggestionAsync("s1", ct: CT);
        await client.DataArchitect.DeclineSuggestionAsync("s1", CT);

        Assert.Contains("/data-model-designer/modelization-suggestions?", UrlOf(handler, 0));
        Assert.EndsWith("/data-model-designer/modelization-suggestion/s1", UrlOf(handler, 1));
        Assert.EndsWith("/data-model-designer/modelization-suggestion/attribute", UrlOf(handler, 2));
        Assert.EndsWith("/data-model-designer/modelization-suggestion/s1/approve", UrlOf(handler, 3));
        Assert.EndsWith("/data-model-designer/modelization-suggestion/s1/decline", UrlOf(handler, 4));
    }

    [Fact]
    public async Task System_MetadataEndpoints_TargetExpectedUrls()
    {
        var handler = Handler(
            FakeHttpHandler.Ok("{}"), FakeHttpHandler.Ok("{}"),
            FakeHttpHandler.Ok("{}"), FakeHttpHandler.Ok("{}"));
        var client = Client(handler);

        await client.System.GetInformationAsync(CT);
        await client.System.GetOverviewAsync(CT);
        await client.System.GetUserChannelPermissionsAsync("u1", CT);
        await client.System.GetUserLocalePermissionsAsync("u1", CT);

        Assert.EndsWith("/api/rest/v1/system-information", UrlOf(handler, 0));
        Assert.EndsWith("/api/rest/v1", UrlOf(handler, 1));
        Assert.EndsWith("/permissions/u1/channels", UrlOf(handler, 2));
        Assert.EndsWith("/permissions/u1/locales", UrlOf(handler, 3));
    }

    // -------------------------------------------------------------------------
    // Capabilities
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Capabilities_ProbeSucceeds_ReturnsTrue_AndCaches()
    {
        var handler = Handler(HalPage()); // ONE probe response only — the second call must hit the cache
        var client = Client(handler);

        Assert.True(await client.Capabilities.HasAsync(Feature.RulesEngine, CT));
        Assert.True(await client.Capabilities.HasAsync(Feature.RulesEngine, CT));

        Assert.Equal(1, ApiCallCount(handler));
        Assert.Contains("/rule-definitions?", UrlOf(handler, 0));
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.NotAcceptable)]
    public async Task Capabilities_GatedStatuses_ReturnFalse(HttpStatusCode status)
    {
        var handler = Handler(FakeHttpHandler.Json(status, """{"message":"gated"}"""));
        Assert.False(await Client(handler).Capabilities.HasAsync(Feature.CatalogsForApps, CT));
    }

    [Fact]
    public async Task Capabilities_401_GoesThroughTokenRefreshFirst_ThenReportsFalse()
    {
        // A 401 triggers the transport's one refresh-and-retry before the capability verdict.
        var handler = Handler(
            FakeHttpHandler.Json(HttpStatusCode.Unauthorized, "{}"),
            FakeHttpHandler.TokenResponse("token-2"),
            FakeHttpHandler.Json(HttpStatusCode.Unauthorized, "{}"));

        Assert.False(await Client(handler).Capabilities.HasAsync(Feature.CatalogsForApps, CT));
    }

    [Fact]
    public async Task Capabilities_ServerError_IsNotSwallowedAsUnavailable()
    {
        var handler = new FakeHttpHandler(FakeHttpHandler.TokenResponse(),
            FakeHttpHandler.Json(HttpStatusCode.InternalServerError, "{}"),
            FakeHttpHandler.Json(HttpStatusCode.InternalServerError, "{}"),
            FakeHttpHandler.Json(HttpStatusCode.InternalServerError, "{}"),
            FakeHttpHandler.Json(HttpStatusCode.InternalServerError, "{}"),
            FakeHttpHandler.Json(HttpStatusCode.InternalServerError, "{}"),
            FakeHttpHandler.Json(HttpStatusCode.InternalServerError, "{}"));

        // A 5xx is an outage, not a licensing answer — it must throw, not report "false".
        await Assert.ThrowsAsync<AkeneoApiException>(() => Client(handler).Capabilities.HasAsync(Feature.Workflows, CT));
    }
}
