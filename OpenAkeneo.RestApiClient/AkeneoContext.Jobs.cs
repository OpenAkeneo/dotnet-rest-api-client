using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    public partial class AkeneoContext
    {

        #region Jobs

        // NOTE: Only the export/import launch endpoints below are part of the public Akeneo
        // OpenAPI specification. The previously-present GET /jobs, GET /jobs/{code},
        // GET /jobs/executions and GET /jobs/executions/{id} methods were undocumented and have
        // been removed. The Job, JobList, JobExecution(Brief/List) models are retained as response
        // shapes for callers that deserialize raw payloads.

        /// <summary>Launches an export job by its code.</summary>
        /// <param name="code">The export job code.</param>
        /// <param name="isDryRun">When <c>true</c>, the job runs in dry-run mode without committing changes.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A <see cref="JobExecutionResult"/> containing the new execution ID.</returns>
        public Task<JobExecutionResult> LaunchExportJobAsync(string code, bool isDryRun = false, CancellationToken ct = default)
            => Client.Jobs.Exports(code).LaunchAsync(isDryRun, ct: ct);

        /// <summary>Launches an import job by its code.</summary>
        /// <param name="code">The import job code.</param>
        /// <param name="isDryRun">When <c>true</c>, the job runs in dry-run mode without committing changes.</param>
        /// <param name="importMode">Optional import mode override (e.g. <c>"add_or_update"</c>).</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A <see cref="JobExecutionResult"/> containing the new execution ID.</returns>
        public Task<JobExecutionResult> LaunchImportJobAsync(string code, bool isDryRun = false, string? importMode = null, CancellationToken ct = default)
            => Client.Jobs.Imports(code).LaunchAsync(isDryRun, importMode, ct);

        #endregion

    }
}
