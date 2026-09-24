**Resource notes:**
- `HasAsync(feature)` probes a cheap endpoint of the feature once and caches the verdict for
  the client's lifetime. Gated responses (401/403/404/406) mean `false`; transient server
  errors (5xx) throw instead of caching a wrong verdict.
- A `false` can also mean the **token** lacks permissions, not just the licence — the answer is
  "can this client use it", which is usually what you want.
