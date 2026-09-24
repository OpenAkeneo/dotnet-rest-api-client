**Resource notes:**
- Enterprise feature — probe with `Capabilities.HasAsync(Feature.Workflows)`; expect
  401/403/404 on unlicensed tenants.
- Reads: workflows, `StepAssignees(stepUuid)`, `Tasks`. Writes: `StartExecutionsAsync` (build
  items with `WorkflowExecutionRequest.ForProduct` / `ForProductModel`; ≤100 per call,
  auto-chunked) and the task actions `Tasks[uuid].CompleteAsync()` / `.ApproveAsync()` /
  `.RejectAsync(sendBackToStepUuid, rejectedAttributesJson?)`.
- The workflows list endpoint may hang rather than error when the feature is off — pass a
  CancellationToken with a timeout when probing manually.
