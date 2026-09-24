# Testing Guidelines — OpenAkeneo.RestApiClient

**The goal of this library is to mirror the Akeneo REST API fully and accurately, and to be
reliable enough to build businesses on.** These guidelines define how testing enforces that goal.
They are the standing doctrine for every contributor — human or AI agent. When another document
(including `test-plan.md`, which predates this file) conflicts with these guidelines, these
guidelines win.

---

## 1. Sources of truth, in order

1. **The live sandbox tenant.** What a real Akeneo instance actually does is the truth.
   History justifies this rank: the create-POST empty-body bug, the media-file-code bug, and the
   `+0000` timestamp format were all invisible to spec-based reasoning and were caught (or could
   only have been caught) live.
2. **`akeneo-rest-api.json`** (repo root, one level up). The machine-readable spec: authoritative
   for endpoint inventory, parameters, and schema-level facts (types, `required`, `default`).
3. **Akeneo's published documentation prose.** Weakest source. Never infer enum values or type
   literals from prose descriptions — only from schema-level enums or confirmed instance
   responses (see `openakeneo-client-api.json` → `attributeTypes`/`dataShapes` for
   instance-confirmed shapes).

When the sources disagree, the sandbox wins, and the disagreement itself must be recorded
(fix log in `fable-review.md`, or a code comment at the affected member).

## 2. The two test suites and their division of labour

### 2.1 Sandbox suite (`OpenAkeneo.RestApiClient.SandboxTests`) — the ground truth

The sandbox suite is the referee. Its responsibilities:

| # | Responsibility | Meaning |
|---|----------------|---------|
| S1 | **Operation coverage** | Every operation in the spec that the tenant licenses is exercised live at least once. The unit is the **endpoint + verb**, not the client method: `StreamXAsync`/`GetXListFullAsync`/`GetXListAsync` share one HTTP operation and need one live exercise between them. |
| S2 | **Round-trips** | What the client writes is what the server stores: create/update, then read back and assert the values (not just "no exception"). |
| S3 | **Server-side behaviour** | Facts no local test can promise: server defaults (e.g. `enabled`), generated identifiers, response headers, timestamp formats, per-line batch statuses. |
| S4 | **Lifecycle invariants** | For every deletable resource: create → get → update → delete → **assert the follow-up GET returns 404**. |

**When it runs:** before every release (existing manual gate: full suite green, then git + NuGet),
and after Akeneo SaaS tenant upgrades — the server changing underneath the client is a bug
source nothing local can see. Never in CI (requires live credentials).

**Who runs it: the owner, always** — including selective `dotnet test --filter` runs during
development. Contributors and AI agents write sandbox tests, build them, and hand the exact
filter command to the owner, then wait for the reported result. Agents never execute the
sandbox suite themselves.

**Conventions:**
- **The sandbox suite runs sequentially** (`xunit.runner.json` disables all parallelization).
  The tenant is shared mutable state behind rate limits and read-replicas; parallel test classes
  caused a confirmed read-after-write staleness failure (PATCH reported success, the immediate
  GET returned pre-update state) the first time suite load doubled. Never re-enable parallelism
  here. Recorded S3 fact: PATCH-then-GET can serve stale reads under concurrent load.
  Recorded S3 fact (2026-07-06): the product `parent` search filter matches the **whole model
  tree** — filtering on a root model's code returns leaf products whose direct `parent` is a
  sub-model. Tests over `Products.Models[code].Variants` must assert ancestry, not direct
  parenthood. Recorded S3 fact (2026-07-06): this tenant is **not** workflow-licensed —
  `Capabilities.HasAsync(Feature.Workflows)` correctly returns `false` (consistent with the
  long-standing proposals/drafts live-coverage gap).
- Run-scoped resources use codes prefixed `oa_test_{timestamp}` and are deleted in `finally`
  (best-effort cleanup must never mask the primary assertion failure).
- Resources the API cannot delete use **fixed** codes prefixed `oa_test_perm_*`, updated
  idempotently — never generate unbounded permanent codes.
- Feature-gated endpoints (workflows write, rules, ui-extensions, modelization, catalogs-for-apps,
  category media, drafts/proposals) guard with the established pattern: catch
  Forbidden/NotFound/Unauthorized → `Assert.Skip` with the reason. A skip is a *documented*
  coverage boundary, not a missing test.
- Fixture: `TestBase` via `IClassFixture<TestBase>`; cancellation via
  `TestContext.Current.CancellationToken`.

### 2.2 Unit suite (`OpenAkeneo.RestApiClient.UnitTests`) — what the sandbox cannot produce or diagnose

Unit tests exist for five categories. Every unit test should identifiably belong to one:

| # | Category | Examples in the current suite |
|---|----------|-------------------------------|
| U1 | **Fault injection** — server behaviour a healthy tenant never exhibits | 5xx/429/408 sequences and the verb-aware retry policy, 401→token-refresh→retry (string/binary/multipart), token-endpoint failures, corrupt/expired token files, cancellation during retry back-off (`HttpCoreTests`, `RetryTests`, `FableReviewFixTests`) |
| U2 | **Concurrency** — not deterministically reproducible live | token-fetch single-flight, shared `AkeneoTokenCache` across DI resolutions (`TokenSemaphoreTests`, DI test) |
| U3 | **Termination guards** — failures that *hang* live instead of failing | pagination runaway loops via the finite FakeHttpHandler queue (`PaginationLoopTests`, streamer tests) |
| U4 | **Feature-gated surface** — endpoints the tenant cannot run | workflows write ops, rule definitions, ui-extensions CRUD, modelization actions (`Revision090Tests`) — their **sole** coverage until a licensed tenant exists |
| U5 | **Diagnosis pins** — failures the sandbox produces only as an opaque 4xx | exact NDJSON line format and `application/vnd.akeneo.collection+json` content type, multipart part names (`product`, `category`, `file`), query-parameter spellings, URL path shapes, converter edge cases incl. culture (`Revision090Tests`, `RequestShapeTests.*`, `ConverterAndHelperTests`) |

Plus one supporting tier:

| # | Tier | Meaning |
|---|------|---------|
| U6 | **CI canaries** | Simple request-shape tests that duplicate what the sandbox proves at release time. They are redundant *at the release gate* but catch refactoring breakage **at commit time** (CI runs only the unit suite). Keep them; they are canaries, not truth. |

**Conventions:**
- Harness: `FakeHttpHandler` (finite response queue — a runaway loop drains it and fails loudly)
  + `Helpers.BuildContext`/`BuildService`.
- **Fixtures encode live-confirmed shapes, not beliefs.** Response fixtures must match what the
  real API returns — e.g. create-POSTs return **201 with an empty body** (a faked body here is how
  a real bug once survived 30 green tests). When adding fixtures, derive them from the spec's
  `example` nodes or from captured sandbox responses; when a sandbox run contradicts a fixture,
  the fixture is wrong — fix it and add a regression lock.
- One behaviour per test, named `Method_Scenario_Expectation`. Assert the **outgoing request**
  (method, URL, query, body, content type) and/or the parsed result — never just "doesn't throw".
- Culture-sensitive tests set `CultureInfo.CurrentCulture` in try/finally.
- The suite must stay green on **all target frameworks** (`net8.0` + `net9.0`).
- Converters are internal — exercise them through the public models that carry them
  (`InternalsVisibleTo` exists for helpers when a model path is impractical).

## 3. The contract between the suites

- **Every bug fix ships with a locking test** in whichever tier can reproduce the bug — U1–U5
  preferred; a sandbox lock when only the live tenant exhibits it (record it as an S3 fact).
- **A sandbox failure against a green unit suite means a fixture encodes a false belief.**
  The response is always twofold: fix the production code *and* correct the fixture so the unit
  suite would have caught it.
- **A unit failure against a green sandbox suite means local logic broke.** Fix the code; the
  sandbox has nothing to say about it.

## 4. Definition of done for a new or changed endpoint

A client method is done when all of these hold:

1. **Spec-checked**: the URL, verb, parameters, request/response content types, and success codes
   are verified against `akeneo-rest-api.json` (not assumed, not taken from docs prose).
2. **Typed** per the house patterns: `ValidatePagination`/`ValidateLimit`, `BuildQueryString`,
   `ParseHalResponse<T>`, `Uri.EscapeDataString` per path segment, `ConfigureAwait(false)`,
   a `Dictionary<string,string>` query overload for list endpoints, POST-then-GET where the API
   returns an empty 201, and a loop guard style matching the sibling streamers.
3. **Unit-covered**: request-shape pin (U5/U6) plus any applicable U1–U4 cases (a new streamer
   always gets a U3 guard; a new multipart or batch endpoint always gets a U5 content-type pin).
4. **Sandbox-covered**: one live exercise (S1) with round-trip assertions (S2), or an explicit
   feature-gate skip documenting why it cannot run (U4 then carries sole coverage).
5. **Recorded**: `test-coverage-matrix.md` updated; breaking changes registered in
   `fable-review.md`'s register; `openakeneo-client-api.json` regenerated at the next release.

## 5. Release gate (existing process, made explicit)

> `release.ps1` automates steps 1 and 4 (build → unit tests → DocGen regeneration → staleness
> diff check → pack). Steps 2–3 and 5 stay manual and owner-only.

1. Unit suite green on all target frameworks.
2. Full sandbox suite green against the live tenant.
3. Fixture-vs-live contradictions from that run resolved per §3.
4. LLM docs regenerated and committed: `dotnet run --project tools/DocGen` (rebuilds `llms.txt`
   + `docs/api/*.md` from the compiled assembly; output is deterministic — a dirty git diff
   after regeneration means the docs were stale). README samples compile against the new
   surface; changelog written from the breaking-change register.
5. Manual git tag + NuGet upload (owner).

## 6. Known coverage boundaries (keep current)

**WP6 executed and green 2026-07-03** (`BulkAndCoverageTests.cs`, full suite passed sequentially):
all 13 bulk endpoints, cross-entity records read (with the eventual-consistency poll),
streaming download round-trip, and rule-definition **reads** are now live-covered. S1 is met
for every operation the tenant licenses and that is safe to exercise.

Remaining boundaries:

- **Feature-gated on the current tenant** (unit-only coverage, skip-guarded live): workflows
  write ops, ui-extensions CRUD, modelization actions, catalog lifecycle, category media upload,
  draft/proposal submission. Revisit whenever tenant licensing changes.
- **Deliberately not exercised live — safety**: `CreateOrReplaceRuleDefinitionAsync` (rule PUT).
  The tenant licenses the Rules Engine (reads verified live), but an enabled test rule can
  execute against and mutate real catalog data. Writing rules live requires a disposable tenant
  or an explicitly agreed always-disabled rule fixture — do not add this test without the
  owner's sign-off.
