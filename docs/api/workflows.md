# Workflows — OpenAkeneo.RestApiClient

The `client.Workflows` resource: reach entities through handles/indexers and call the verbs on them.
All async methods accept an optional trailing `CancellationToken ct` and throw
`AkeneoApiException` on non-success responses. Generated from the compiled v0.10.0 surface — do not edit by hand.

**Resource notes:**
- Enterprise feature — probe with `Capabilities.HasAsync(Feature.Workflows)`; expect
  401/403/404 on unlicensed tenants.
- Reads: workflows, `StepAssignees(stepUuid)`, `Tasks`. Writes: `StartExecutionsAsync` (build
  items with `WorkflowExecutionRequest.ForProduct` / `ForProductModel`; ≤100 per call,
  auto-chunked) and the task actions `Tasks[uuid].CompleteAsync()` / `.ApproveAsync()` /
  `.RejectAsync(sendBackToStepUuid, rejectedAttributesJson?)`.
- The workflows list endpoint may hang rather than error when the feature is off — pass a
  CancellationToken with a timeout when probing manually.

## `WorkflowsResource`

Workflows (Enterprise feature): definitions, step assignees, tasks, and executions.

- `WorkflowTasksResource Tasks` — Workflow tasks (list, complete/approve/reject).
- `WorkflowHandle this[string uuid]` — A handle on one workflow by its UUID.

### `StepAssignees`

```csharp
WorkflowStepAssigneesAccessor StepAssignees(string stepUuid)
```

The assignees of one workflow step.

### `ListAsync`

```csharp
Task<Page<Workflow>> ListAsync(ListQuery? query = null, CancellationToken ct = default)
```

Returns one page of workflows; continue with `GetNextAsync`.

### `StreamAsync`

```csharp
IAsyncEnumerable<Workflow> StreamAsync(ListQuery? query = null, CancellationToken ct = default)
```

Streams all workflows lazily across all pages.

### `StartExecutionsAsync`

```csharp
Task<List<string>> StartExecutionsAsync(IEnumerable<WorkflowExecutionRequest> requests, CancellationToken ct = default)
```

Starts workflow executions for products and/or product models (≤100 per HTTP call; larger inputs are chunked). Build items with `ForProduct` / `ForProductModel`.

Returns: The raw JSON response bodies (one per chunk; 201 full success, 207 partial).

## `WorkflowTasksResource`

Workflow tasks: listing and the three task actions.

- `WorkflowTaskHandle this[string uuid]` — A handle on one task by its UUID.

### `ListAsync`

```csharp
Task<Page<WorkflowTask>> ListAsync(WorkflowTaskQuery? query = null, CancellationToken ct = default)
```

Returns one page of tasks; continue with `GetNextAsync`.

### `StreamAsync`

```csharp
IAsyncEnumerable<WorkflowTask> StreamAsync(WorkflowTaskQuery? query = null, CancellationToken ct = default)
```

Streams all matching tasks lazily across all pages.

## `WorkflowHandle`

One workflow by UUID.

### `GetAsync`

```csharp
Task<Workflow> GetAsync(CancellationToken ct = default)
```

Fetches the workflow; throws `AkeneoApiException` (incl. 404).

### `GetOrDefaultAsync`

```csharp
Task<Workflow> GetOrDefaultAsync(CancellationToken ct = default)
```

Fetches the workflow, or `null` when it does not exist.

## `WorkflowStepAssigneesAccessor`

The assignees of one workflow step.

### `ListAsync`

```csharp
Task<Page<WorkflowStepAssignee>> ListAsync(int pageSize = 100, CancellationToken ct = default)
```

Returns one page of assignees; continue with `GetNextAsync`.

### `StreamAsync`

```csharp
IAsyncEnumerable<WorkflowStepAssignee> StreamAsync(CancellationToken ct = default)
```

Streams all assignees lazily across all pages.

## `WorkflowTaskHandle`

One workflow task: fetch and the complete/approve/reject actions.

### `GetAsync`

```csharp
Task<WorkflowTask> GetAsync(CancellationToken ct = default)
```

Fetches the task; throws `AkeneoApiException` (incl. 404).

### `CompleteAsync`

```csharp
Task CompleteAsync(CancellationToken ct = default)
```

Marks an enrichment task as completed.

### `ApproveAsync`

```csharp
Task ApproveAsync(CancellationToken ct = default)
```

Approves a review task.

### `RejectAsync`

```csharp
Task RejectAsync(string sendBackToStepUuid, string? rejectedAttributesJson = null, CancellationToken ct = default)
```

Rejects a review task, sending it back to an earlier workflow step.

- `sendBackToStepUuid` — UUID of the step the task is returned to.
- `rejectedAttributesJson` — Optional JSON object detailing rejected attributes (per-attribute comment/locale/scope).

