**How to migrate:**
1. Reach the facade from an existing context: `var client = context.Client;` (same connection,
   same token) — or construct/inject `AkeneoClient` directly and delete the context.
2. Replace call sites using the table below. Migration is optional for now: the flat methods
   are not `[Obsolete]`, so they raise no compiler warnings — but they are frozen, so anything
   added after 0.10.0 is reachable only through the facade.
3. Return-type changes to be aware of: HAL list wrappers (`ChannelList`, `ProductUuidList`, …)
   become `Page<T>` (`HasNext`/`GetNextAsync`) or `StreamAsync(...)`/`.ToListAsync()`;
   `List<BulkItemResult>` becomes `BulkResult` (`AllSucceeded`/`Failures`); media uploads take
   a typed `MediaTarget` instead of raw JSON strings; `Get*Async` on missing entities still
   throws — use `GetOrDefaultAsync` where you caught 404s before.

`Client` in the right-hand column is the `AkeneoContext.Client` bridge property or your own
`AkeneoClient` instance.
