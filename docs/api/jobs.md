# Jobs — OpenAkeneo.RestApiClient

The `client.Jobs` resource: reach entities through handles/indexers and call the verbs on them.
All async methods accept an optional trailing `CancellationToken ct` and throw
`AkeneoApiException` on non-success responses. Generated from the compiled v0.10.0 surface — do not edit by hand.

## `JobsResource`

Import/export job launching.

### `Exports`

```csharp
JobLauncher Exports(string code)
```

An export job by its code.

### `Imports`

```csharp
JobLauncher Imports(string code)
```

An import job by its code.

## `JobLauncher`

Launches one import or export job.

### `LaunchAsync`

```csharp
Task<JobExecutionResult> LaunchAsync(bool isDryRun = false, string? importMode = null, CancellationToken ct = default)
```

Launches the job and returns the new execution reference.

- `isDryRun` — Run without committing changes.
- `importMode` — Optional import-mode override (import jobs only, e.g. `"add_or_update"`).

