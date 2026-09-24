**Resource notes:**
- Feature/plan-gated (`Capabilities.HasAsync(Feature.UiExtensions)`).
- `ListAsync` returns a bare array (the endpoint is not HAL-paginated).
- `this[uuid].UpdateWithFileAsync` updates `sdk_script` extensions via multipart; string fields
  use the API's multipart names (`name`, `version`, `configuration[default_label]`, …).
