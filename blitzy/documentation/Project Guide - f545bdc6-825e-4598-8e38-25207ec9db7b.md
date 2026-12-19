# 1. Executive Summary

## 1.1 Project Overview

This project moves nopCommerce 4.90 from .NET 9, whose support ended on 10 November 2026, to .NET 10 without changing the application version, database schema or plugin API. It covers the storefront, admin area, core libraries, 27 bundled plugins, the plugin-pruning build helper, the tests and the Alpine container image. Changes are limited to the platform: 30 framework declarations, the SDK pin, two image tags, ten package versions, five forced source lines and one characterisation test, plus 1,778 edge-case tests the owner requested. `NET10_UPGRADE_REPORT.md` records every change and open decision.

## 1.2 Completion Status

```mermaid
%%{init: {'theme': 'base', 'themeVariables': {'pie1': '#5B39F3', 'pie2': '#FFFFFF', 'pieStrokeColor': '#B23AF2', 'pieOuterStrokeColor': '#B23AF2'}}}%%
pie title Project Completion — 69.0% Complete
    "Completed Work (314h)" : 314
    "Remaining Work (141h)" : 141
```

| Metric | Value |
|---|---|
| Total Hours | 455 |
| Completed Hours (Baseline: Human with agentic-assist) | 314 |
| Remaining Hours | 141 |
| Percent Complete | 69.0% |

314 / (314 + 141) × 100 = 69.0%: the migration is 340 hours (206 done), the edge-case tests 115 (108 done).

## 1.3 Key Accomplishments

- ✅ All 30 framework declarations, the SDK pin, both Alpine images and the build helper target .NET 10.
- ✅ Seven Microsoft and System packages share patch 10.0.16; three were forced, none added or removed.
- ✅ The Release build has 0 errors; 1,060 of the 1,061 earlier tests keep their .NET 9 outcomes in every run.
- ✅ 1,778 edge-case tests in 33 files pass on .NET 9; on .NET 10, 12 fail, each reproducing a recorded halt.
- ✅ Publish yields a net10.0 host; a SQL Server install loads all 27 plugins on runtime 10.0.16.
- ✅ Storefront, catalog, search, admin sign-in, dashboard and runtime-compiled plugin views work on a live install.
- ✅ SQL Server, MySQL and PostgreSQL installs match the .NET 9 baseline.
- ✅ The container image builds, loads ICU and formats prices in US dollars.

## 1.4 Critical Unresolved Issues

6 of 7 success criteria are not met, and 15 of 15 compatibility halts await an owner decision. Three record items are also open (last row). The first three rows block release (Section 5.2).

| Issue | Impact | Owner | ETA |
|---|---|---|---|
| Directory sorting fails on a cold cache (1 halt) | The first states-list, address-form or checkout request after a cache clear or 60-minute expiry returns HTTP 500. Under Redis or SQL Server distributed caching the failures persist | Backend lead | 10h after decision |
| Storefront CPU and latency regression (1 halt) | Server CPU per storefront page +15–37%; cart median response time +22–45%; throughput −20 to −28% | Platform / performance | 24h |
| Plugins precompiled for .NET 9 that call `OrderByDescendingAwait` (1 halt) | Fail with `MissingMethodException`; third-party plugin binaries must be recompiled | Plugin owners | 8h |
| Async-helper contracts (4 halts) | A null key selector, a pre-cancelled token, allocations and a list changed during enumeration now behave differently; edge-case tests reproduce all but allocations | Backend lead | 4h |
| SQL Server driver 6.1.7 (2 halts) | Certificate pins are now enforced; interactive Windows Entra sign-in now goes through the WAM broker | DBA / operations | 12h |
| Package behaviour changes (4 halts) | Newtonsoft input stops at the model-error limit; extra outbound-failure log entries; the settings-binding error echoes the rejected value and the save format changes; Facebook Graph v22 | Application owner | 12h |
| Cryptography assembly missing from 5 copy-local plugin folders (1 halt, criterion 4) | These plugins load the assembly from the shared framework | Build owner | 4h |
| Characterisation test depends on SQLite (1 halt) | Test quality only | QA lead | 3h |
| Criteria 1, 2b, 3b, 5 and 6 not met (5) | `CheckoutModelFactoryTests.CanPreparePaymentMethodModel` failed in 2 of 3 full runs with no cause established; new warning categories; Npgsql 9.0.3 kept; home-page title lacks the store name | QA lead / product owner | 13h |
| Test records (3 items) | The Checkout and live-VIES intermittents are absent from the upgrade record; the E13 record cites a commit the repository lacks; per-file reasons sit in the report's ledger, not this guide | QA lead | 3h |

## 1.5 Access Issues

| System/Resource | Type of Access | Issue Description | Resolution Status | Owner |
|---|---|---|---|---|
| Sandbox accounts: Avalara, Azure Blob, Brevo, Google Authenticator, Omnisend, PayPal, Zettle, Power BI, Dynamics 365, Cloudflare, UPS, Facebook app | Third-party API credentials | None configured, so these integrations have never run end to end | Open | Integration owner |
| Windows host with IIS and the ASP.NET Core 10 Hosting Bundle | Infrastructure | No Windows host was available, so IIS hosting and Windows Entra sign-in are unverified | Open | Operations |
| Azure SQL with Entra identities | Cloud identity | Managed identity, service principal and the other Entra sign-in modes are unverified | Open | DBA |

## 1.6 Recommended Next Steps

1. [High] Fix cold-cache directory sorting in `CountryService.cs` and `StateProvinceService.cs`; retest under in-process, Redis and SQL Server caching.
2. [High] Choose the storefront CPU remedy (`DOTNET_TieredPGO=0` or code changes) and re-measure against .NET 9.
3. [High] Recompile and smoke-test the deployed third-party plugins against the net10.0 host.
4. [Medium] Verify SQL Server certificate pins and Entra sign-in modes on representative hosts.
5. [Medium] Gate CI on the 12 expected halt failures; then test external integrations, IIS hosting and a 4.80 upgrade.

# 2. Project Hours Breakdown

## 2.1 Completed Work Detail

| Component | Hours | Description |
|---|---|---|
| Platform pins and templates | 8 | 30 framework declarations (`src/Directory.Build.props`, 27 plugin projects, both helper build files), `global.json` 10.0.100, `LangVersion` 13.0 with its comment, two Alpine image tags, and 24 plugin `Notes.txt` templates. Each file is byte-identical to the baseline apart from the edited token |
| Package version set | 8 | Seven references moved from 9.0.9 to 10.0.16. Azure.Identity 1.17.1, Microsoft.Data.SqlClient 6.1.7 and System.Linq.Async 7.0.0 are forced minimums. Npgsql, linq2db and FluentAssertions keep their versions. The restore graph was compared with the baseline |
| Build helper rebuild | 4 | `src/Build/ClearPluginAssemblies.dll` was rebuilt for net10.0 from its unchanged source and its runtimeconfig moved to 10.0.0. `NopClear` pruning works in every solution build |
| Forced source fixes | 12 | Diagnosis of the C# 14 expression-tree binding, the async LINQ binding conflict and stricter SQLite literal handling, then five edited lines with their comments in `AsyncIEnumerableExtensions.cs`, `CountryService.cs`, `StateProvinceService.cs` and `SqLiteNopDataProvider.cs` |
| Characterisation test | 4 | `CanOrderByDescendingAwait` in `EntityRepositoryTests.cs`. It passes on .NET 9, fails before the wrapper fix and passes after it. The outcomes of the 34 existing tests that already cover these fixes were recorded |
| Test equivalence (criterion 1) | 12 | Paired baseline and target runs of the full suite, compared test by test from the TRX results |
| Build, leftover search and publish (criteria 2–4) | 10 | Warning comparison by code, the exact-token and framework audits, the publish runtimeconfig, the plugin inventory, the pruning check and the dependency-closure check |
| Startup and provider comparison (criterion 5) | 20 | Installer, restart, plugin state, admin and storefront checks on SQL Server. Paired .NET 9 and .NET 10 installs compared on SQL Server, MySQL and PostgreSQL |
| Container (criterion 6) | 8 | Image build, native-library check inside the image, and a container install with ICU and currency checks |
| Plugin binary compatibility | 8 | Public-metadata comparison of the five core assemblies and a probe with a plugin binary built for .NET 9 |
| Functional regression, paired against .NET 9 | 32 | 669 API routes, 1,461 storefront visual checks, about 3,025 admin screen pairs, 477 customer, shopping and admin flows, and 960 culture-formatting checks |
| Security regression | 16 | Authentication, authorisation and antiforgery, data-protection continuity, transport headers and input handling, all compared with the baseline |
| Integration and observability parity | 16 | ECB, VIES, the Facebook challenge, widgets, SMTP, the scheduler, Redis and SQL Server distributed caches, Lucene, the Log table and container logs |
| Performance measurement and root cause | 16 | Paired load, latency, CPU and JIT profiling, with the regression traced to expression compilation under TieredPGO |
| Compatibility-halt analysis | 16 | Root cause, evidence and options for the sorting, SQL Server driver and package-behaviour halts |
| Upgrade record (`NET10_UPGRADE_REPORT.md`) | 16 | At a Glance, findings, Open Items, 33 evidence entries, a Change Ledger covering 100 files and 147 recorded pre-existing issues |
| Edge cases: async-wrapper ordering, grouping, projection and aggregation | 12 | Two database-free fixtures, `AsyncIEnumerableExtensionsOrderingTests.cs` (32 cases) and `AsyncIEnumerableExtensionsTests.cs` (101), cover all 15 wrapper members, including cancellation through each enumeration entry point; 6 cases reproduce the sorting-helper and list-change halts |
| Edge cases: country and state-province ordering | 12 | `CountryServiceTests.cs` (30) and `StateProvinceServiceTests.cs` (27), plus 8 states-by-country factory cases. A scheduler-controlled pending lookup makes the 5 cold-cache sorting reproductions deterministic |
| Edge cases: SQLite data provider and repository | 8 | 42 SQLite-only cases for table identity, parameterised SQL, paging, soft delete and id lists; each case owns and removes its rows |
| Edge cases: localization, products and vendors | 12 | 245 cases, including linq2db array `Contains` queries under C# 13 and the new `VendorServiceTests.cs` |
| Edge cases: price formatting, currency, measure and time zones | 12 | 277 cases whose expectations derive from locale data, verified under six host locales and four time zones |
| Edge cases: core helpers and web requests | 10 | 288 cases for type conversion, email and IP validation, query strings and URLs |
| Edge cases: memory, distributed and Redis caches | 10 | 85 cases, including culture-stable cache keys, serialisation fidelity and an in-process Redis transport that routes messages by channel |
| Edge cases: type converters, settings, encryption and SEO slugs | 12 | 357 cases, including cipher and hash vectors produced on .NET 9, Turkish-culture slugs and the settings-binding halt reproduction |
| Edge cases: card validator, category breadcrumb, text import, type finder, trie and number binder | 12 | 286 cases in three new fixtures (`CategoryServiceTests.cs`, `ImportManagerTests.cs`, `InvariantNumberModelBinderTests.cs`) and three appended ones |
| Edge-case suite measurement and records | 8 | Paired .NET 9 and .NET 10 full runs with per-case classification, 12 `EDGE-FINDING: NET10-BREAK` and 24 `TESTS-ADDED` lines in the commit history, and the report's test, ledger, halt and defect records |
| **Total** | **314** | |

## 2.2 Remaining Work Detail

| Category | Hours | Priority |
|---|---|---|
| Fix directory sorting on a cold cache in `CountryService` and `StateProvinceService`, and add regression tests for in-process, Redis and SQL Server caching | 10 | High |
| Decide and apply the storefront CPU and latency remedy (TieredPGO switch or code change), then re-measure against the baseline | 24 | High |
| List, recompile and smoke-test third-party plugins precompiled for .NET 9, including how clients handle the new 401/403 API responses | 8 | High |
| Add the missing cryptography assembly to the five copy-local plugin folders and re-check criterion 4 | 4 | Medium |
| Decide on the async-helper behaviour for null keys, cancellation, allocations and list changes during enumeration, then fix or accept it | 4 | Medium |
| Verify SQL Server certificate pins and Entra sign-in modes for database and cache connections | 12 | Medium |
| Decide on the package behaviour changes (Newtonsoft limit, outbound-failure logging, settings-binding error and save format) and test Facebook Graph v22 sign-in in a sandbox | 12 | Medium |
| Sandbox tests for the 11 plugins that need external accounts | 24 | Medium |
| Hosting and upgrade paths: IIS with the ASP.NET Core 10 Hosting Bundle, a 4.80 → 4.90 upgrade on three providers, MySQL Compose with native AIO | 16 | Medium |
| Staging deployment and cutover: build servers on SDK 10.0.100+, image registry, rollback plan, production smoke test | 8 | Medium |
| Diagnose the order-dependent `CheckoutModelFactoryTests.CanPreparePaymentMethodModel` failure (reward points not offered in 2 of 3 full runs), establish its cause and re-assess criterion 1 | 4 | Medium |
| Move the characterisation test into the database-independent wrapper fixture, which already holds the order-changing key case | 3 | Low |
| Evaluate Npgsql 10 with a PostgreSQL provider comparison | 8 | Low |
| Decide whether to accept criteria 5 and 6 as written; update the `README.md` product line | 1 | Low |
| Record the live VIES and Checkout intermittents in `NET10_UPGRADE_REPORT.md` and the tracked project guide, and re-anchor the report's delivered-tree test record to a commit that exists in the repository | 2 | Low |
| Add a one-line reason per changed file to the project guide, or accept the report's 100-row Change Ledger as that record | 1 | Low |
| **Total** | **141** | |

The storefront performance remedy has the widest range (16–40h, low confidence) because the right fix depends on the decision. The Checkout diagnosis ranges from 2 to 6h (medium confidence). Every other estimate has medium or high confidence.

# 3. Test Results

The command is `dotnet test src/Tests/Nop.Tests -nodeReuse:false` on SDK 10.0.405 and runtime 10.0.16 at HEAD (`8888268a31`). Three full runs each executed 2,839 tests in 42–56 s. The run tabulated below gave 2,819 passed, 12 failed and 8 skipped; the other two gave 2,818 passed and 13 failed. The same 12 tests failed in all three runs. Each is an edge-case test that asserts the .NET 9 result and reproduces a recorded halt, so `dotnet test` exits 1 by design. The same test sources on the .NET 9 baseline (SDK 9.0.321) ran 2,839 tests: 2,831 passed, 8 skipped, 0 failed. The suite before the edge-case tests (`6220929426`) ran 1,061 tests: 1,053 passed, 8 skipped, 0 failed. At HEAD, 1,060 of those tests keep their outcome in all three runs; the exception is described under Intermittent results. No coverage tool is configured. The Release solution build finished with 0 errors and 54 warnings.

| Area / Category | Framework | Tests | Passed | Failed | Coverage | What This Proves |
|---|---|---|---|---|---|---|
| Data access and async LINQ wrapper (`Nop.Data.Tests`) | NUnit 4.4 | 276 | 270 | 6 | Not configured | Repository CRUD, the SQLite identity helpers and all 15 async wrappers work on .NET 10; 6 edge cases reproduce the sorting-helper and list-change halts |
| Core infrastructure (`Nop.Core.Tests`) | NUnit 4.4 | 649 | 641 | 0 (8 skipped) | Not configured | Memory and distributed cache managers, lockers, engine services, helpers, email and IP validation, type converters, the trie and the type finder behave as on .NET 9 |
| Directory, catalog and localization services | NUnit 4.4 | 544 | 539 | 5 | Not configured | Country and state ordering, currency and measure conversion, price formatting, product and category queries, and the localization queries that linq2db translates under C# 13 work; 5 edge cases reproduce the cold-cache sorting halt |
| Orders, discounts, tax, shipping and payments | NUnit 4.4 | 118 | 118 | 0 | Not configured | Order totals, discount rules and the live VAT checks against HMRC and VIES work |
| Other services: messages, customers, settings, security, SEO, import, vendors and others | NUnit 4.4 | 680 | 679 | 1 | Not configured | Messaging, customers, scheduling, Excel and text import, settings, encryption, SEO slugs, vendors, Redis synchronisation and time zones behave as before; 1 settings edge case reproduces the binding-error halt |
| Admin model factories and validators (`Nop.Web.Tests/Admin`) | NUnit 4.4 | 183 | 183 | 0 | Not configured | Admin view models still build and validate |
| Storefront factories, validators, events and MVC (`Nop.Web.Tests`) | NUnit 4.4 | 389 | 389 | 0 | Not configured | Checkout, address and catalog view models, routing helpers, card validation and invariant number binding work |
| **Total** | | **2,839** | **2,819** | **12** | | Every edge-case test passes on .NET 9, the 12 .NET 10 failures reproduce recorded halts, and 1,060 of 1,061 earlier tests keep their outcomes in every run |

The 8 skipped tests are in `ConcurrentTrieTests`, which carries `[Ignore]` attributes for profiling and expensive concurrency runs. They are skipped on .NET 9 as well.

The 12 halt reproductions are five in `AsyncIEnumerableExtensionsOrderingTests` (a null key selector, and a pre-cancelled token passed through `WithCancellation`, `GetAsyncEnumerator` and `ToListAsync`), one in `AsyncIEnumerableExtensionsTests` (a list changed during `SelectAwait` enumeration), two in `CountryServiceTests` and three in `StateProvinceServiceTests` (tied display orders with a localized-name lookup that suspends or faults), and one in `SettingServiceTests` (the binding error repeats the rejected value). The commit history names each one with its halt: `git log --format=%B 6220929426..HEAD | grep '^EDGE-FINDING'` returns 12 lines.

**Intermittent results.** `CheckoutModelFactoryTests.CanPreparePaymentMethodModel` failed in two of the three full runs with "Expected model.DisplayRewardPoints to be True, but found False". It passed in the third run, in two runs of its fixture alone (12 of 12), in four runs that each combined three of the four test namespaces, in the .NET 9 run and in the earlier 1,061-test suite. The failure therefore depends on state that another fixture leaves behind, and that fixture has not been identified. The plan's diagnosis rule (AAP 0.8.4) keeps criterion 1 unmet until the cause is established (Section 2.2). Three other tests can also turn a run red on either runtime. `DistributedCacheManagerTests` and `LockerTests.Distributed_CanCancelAsync` hit races that `NET10_UPGRADE_REPORT.md` records as pre-existing. `TaxServiceTests.CanCheckVatNumber("IT00478390347",Valid)` calls the live EU VIES service and fails whenever it answers `Unknown`. All three passed in these runs.

**Pre-existing defects found by the edge-case tests.** The edge-case tests exposed twelve defects. Each reproduces identically on .NET 9 and .NET 10, is recorded in `NET10_UPGRADE_REPORT.md`, and is left unfixed, as Rule 1 requires:

- A newsletter import creates two subscriptions when a new email appears twice in one file.
- A distributed-cache read can reuse a stale in-flight result, and a negative cache time makes distributed-cache reads throw.
- The shared Redis test subscriber delivers every message regardless of channel and never releases its handlers.
- The card validator accepts non-ASCII decimal digits, and it accepts input made only of separators.
- The number binder cannot bind big integers, and assembly lookup by simple name is nondeterministic.
- Subscriber emails over 255 characters are silently truncated to a different address. `CommonHelperEmailValidatorTests.WhenTheSubscriberEmailIsLongerThanTheMaximumAllowedLengthThenItShouldBeTruncated` pins the current behaviour and must be inverted when the defect is fixed.
- Canonically equivalent names (NFC and NFD forms) get different SEO slugs.
- `DistributedCacheManagerTests` clears the cache-key registry it shares with the test memory cache. Filtered runs that pair it with `SettingServiceTests` or `LocalizationServiceTests` therefore fail tests that pass in the full suite.
- A publish fails with `MSB3030` and leaves partial output when a plugin folder already holds a DLL that the publish's own build then prunes (Section 9).

**Not covered — test these before release:**

- **Directory sorting on a cold cache.** Five service-level edge-case tests reproduce the sorting failure with a lookup that suspends. No test reproduces the HTTP 500 that the first states-list, address-form or checkout request returns after a cache clear or expiry, or the persistent failures under distributed caching. The tie-break cases that use the real localization service pass on .NET 10 only because their SQLite lookups complete synchronously.
- **Sorting-helper allocations.** Edge-case tests cover a null key selector, a pre-cancelled token and a key that changes the order, but nothing measures the wrapper's extra allocations.
- **Database engines.** The SQL Server, MySQL and PostgreSQL `TestCase` rows (75 cases) return early because the test connection strings are empty. They pass without exercising those engines, and every edge case runs on SQLite.
- **Plugins that need external accounts.** No test covers Avalara, Azure Blob, Brevo, Google Authenticator, Omnisend, PayPal, Zettle, Power BI, Dynamics 365, Cloudflare Images or UPS.
- **Performance.** No automated benchmark guards storefront CPU or latency.
- **Hosting and upgrade paths.** Nothing tests IIS hosting, the container image or a database upgrade from 4.80 or earlier.

# 4. Runtime Validation & UI Verification

- ✅ **Publish and startup.** The published host runs net10.0 with frameworks 10.0.0 and workstation, non-concurrent garbage collection. The SQL Server installer completes in about 30 s and rejects a blank password confirmation without creating a database. After a restart, 27 of 27 plugins are installed and the process maps `Microsoft.NETCore.App` and `Microsoft.AspNetCore.App` 10.0.16. A publish into an output whose plugin folder already holds a host DLL can fail with `MSB3030`, as on .NET 9; republishing into an empty directory succeeds (Section 9).
- ⚠ **Home page.** It returns 200 with the Swiper slider (a plugin view compiled at runtime) and $-formatted prices that match the stored product prices. The `<title>` is "Your store. Home page title" without the installed store name, which is also the .NET 9 behaviour, so criterion 5 is not met.
- ✅ **Catalog and search.** `/computers` returns 200, `/notebooks` lists 6 products and `/search/?q=apple` returns 3 products. Names and prices match the .NET 9 baseline.
- ✅ **Admin authentication.** Anonymous `/admin` redirects with 302 to `/login?returnUrl=%2Fadmin`. A wrong password gets no access; a valid sign-in returns 302 to `/admin`, the dashboard returns 200, and signing out restores the login challenge. `/Admin/Common/Warnings` returns 200 with no assembly-collision or incompatibility warnings, and `/Admin/WidgetSwiper/Configure` renders the plugin form.
- ❌ **States list, address form and checkout after a cache clear or expiry.** The first request returns HTTP 500 ("Failed to compare two elements in the array"), and the repeat request returns 200. This happened in 3 of 3 attempts after an admin cache clear and in 3 of 3 attempts after natural expiry. Under Redis or SQL Server distributed caching the failures persist.
- ✅ **MySQL and PostgreSQL.** Installs, plugin sets, pages and catalog results match the .NET 9 baseline. Product-review counts differ because sample data seeds them randomly, and the baseline varies the same way.
- ⚠ **Container.** The Alpine image builds, runs on 10.0.16, loads ICU and renders $ prices. It fails the same title check.
- ⚠ **Performance.** Server CPU per storefront page is 15–37% higher than on .NET 9, cart median latency 22–45% higher and mixed-load throughput 20–28% lower. Admin, JSON and SQL work show no regression.
- ✅ **Live integrations, compared with .NET 9.** These behave as before: ECB exchange rates, VIES VAT, the Facebook sign-in challenge, the Google Analytics and Facebook Pixel widgets, SMTP, the scheduler, Redis and SQL Server distributed caches, and Lucene search. The exception is Facebook, which now calls Graph API v22.
- ❌ **Never exercised at runtime:**
  - the 11 plugins that need external accounts
  - a completed Facebook sign-in
  - IIS hosting
  - Entra database sign-in
  - upgrades from databases created by older nopCommerce versions

# 5. Compliance & Quality Review

## 5.1 Compliance Matrix

| AAP Deliverable | Benchmark | Status | Progress | Evidence |
|---|---|---|---|---|
| Platform pins and templates | 30 declarations net10.0, SDK 10.0.100, `LangVersion` 13.0, two image tags, helper rebuilt, 24 templates; byte-exact outside the tokens | ✅ Pass | 100% | `src/Directory.Build.props:3,8`, `global.json`, `Dockerfile:2,36`, `src/Build/ClearPluginAssemblies.dll` |
| Package alignment | The one-patch search returns exactly 7 lines on 10.0.16; 3 forced minimums; nothing added or removed | ✅ Pass | 100% | `Nop.Core.csproj:20-23`, `Nop.Data.csproj:21`, `Nop.Tests.csproj:16` |
| Forced source fixes | Five allow-listed lines with their comments; the .NET 9 result restored | ⚠ Partial | 80% | Lines applied exactly. The cold-cache sort failure and the async-helper contract changes remain (`CountryService.cs:92`, `StateProvinceService.cs:125`) |
| Characterisation test | Order-sensitive test, no database needed | ⚠ Partial | 90% | Passes (`EntityRepositoryTests.cs:305-315`), but its fixture needs SQLite; the order-changing key case runs without a database in `AsyncIEnumerableExtensionsOrderingTests.cs` |
| Edge-case tests (owner request) | Boundary, culture, cancellation and error-path cases for 24 risk surfaces; each passes on both runtimes or reproduces a recorded halt; no production or project file changed | ✅ Pass | 100% | 1,778 cases in 33 test files; .NET 9 run 2,831 passed, 8 skipped, 0 failed; 12 `EDGE-FINDING` lines in the commit history |
| Criterion 1 — test equivalence | Every baseline outcome and skip reason kept in every run; the characterisation test passes; edge cases pass or reproduce a halt; a discrepancy without an established cause means not met | ❌ Not met | 95% | 1,060 of 1,061 earlier tests keep their outcomes in 3 of 3 full runs; `CheckoutModelFactoryTests.CanPreparePaymentMethodModel` failed in 2 with no cause established. Best run: 2,819 passed, 12 halt reproductions failed, 8 skipped |
| Criterion 2 — build | 2a: 0 errors. 2b: no new warning category | ⚠ 2a pass, 2b fail | 50% | 54 warnings in 5 new categories |
| Criterion 3 — leftover references | 3a: every match justified. 3b: no 9.0.x reference | ⚠ 3a pass, 3b fail | 50% | In project and build files only `Nop.Data.csproj:20` (Npgsql 9.0.3) remains; outside the report, the exact-token matches are this guide's three version lines |
| Criterion 4 — publish | runtimeconfig, 27 plugins, pruning, dependency closure | ❌ Fail | 90% | Every check passes except the cryptography assembly in 5 copy-local folders |
| Criteria 5 and 6 — startup and container | Install, 27 plugins, title, pages and admin, on the host and in the container | ❌ Fail | 95% | Every check passes except the store name in the title |
| Provider comparison | Identical results on SQL Server, MySQL and PostgreSQL | ⚠ Partial | 95% | Product-review counts differ on MySQL and PostgreSQL (random sample data) |
| Upgrade record and rules | Criterion 7 package table; Rule 1 Change Ledger and per-file reasons; Rule 2 structure and word limits | ⚠ Partial | 95% | `NET10_UPGRADE_REPORT.md`: 10 package tuples, 100-file ledger, At a Glance 274 of 400 words, body 2,500 of 2,500. Two intermittents are unrecorded, and per-file reasons sit in the ledger rather than this guide |

## 5.2 AAP & Rule Divergences and Gaps

| What the AAP/Rule Required | What Was Delivered Instead | Why It Diverged | Impact | Remediation |
|---|---|---|---|---|
| Observable behaviour does not change; each forced fix restores the .NET 9 result (AAP 0.1.2, 0.3.2; Rule 1 MUST 1) | The `.ThenBy(async (c, _) => …)` fixes at `CountryService.cs:92` and `StateProvinceService.cs:125` fail on a cold cache when display orders tie. Five edge-case tests reproduce it (E25) | The framework's async `ThenBy` in runtime 10.0.16 fails when the localized-name key suspends (dotnet/runtime#135343, fixed only in a .NET 12 preview). AAP 0.10.1 permits no further change | HTTP 500 on the states list, address form and checkout; persistent under distributed caching. **Blocks release** | Authorise a two-service fix (Section 2.2) |
| Plugins built against 4.90 keep working (AAP 0.1.1 compatibility invariant) | `OrderByDescendingAwait` (`AsyncIEnumerableExtensions.cs:195`) now returns the framework's `IOrderedAsyncEnumerable`. Callers compiled for .NET 9 throw `MissingMethodException` | System.Linq.Async 7.0.0 is forced, because 6.0.3 does not compile beside the framework's async LINQ. No permitted remedy exists | Precompiled third-party plugins that use the helper fail. **Blocks release** where they are deployed | Recompile the affected plugins (Section 2.2) |
| Preserve performance characteristics (Rule 1 MUST 1) | Unchanged code runs 15–37% more CPU per storefront page; cart median latency is 22–45% higher | Expression compilation costs about 25× more under TieredPGO on 10.0.16. The remedies (the runtime switch, or changes in `GeoLookupService`, `LocalizationService`, `DiscountService`, `LocalizedEntityService`) are outside the allow-list. **Sanctioned by AAP 0.10.1**, which overrides the Rule | Fewer requests per server; checkout is slower. **Blocks release** until capacity is accepted or remedied | Decide on the remedy and re-measure (Section 2.2) |
| Every copy-local plugin folder holds its required runtime assemblies (AAP 0.8.3, criterion 4) | The Facebook, Azure Blob, Brevo, Google Authenticator and Avalara folders lack `System.Security.Cryptography.Pkcs.dll` (package 9.0.21) | The .NET 10 host now takes Pkcs from the ASP.NET Core shared framework instead of shipping it, and a packaging change is not on the allow-list | Low: the shared framework supplies the assembly at runtime and all plugins load | Packaging change (Section 2.2) |
| Preserve error handling (Rule 1 MUST 1): a null key selector fails at the call | On .NET 10, `OrderByDescendingAwait(null)` throws nothing at the call, `NullReferenceException` on enumeration, and nothing at all for an empty list. Two edge-case tests reproduce it (E12) | The wrapping lambda `(item, _) => keySelector(item)` is never null, so the framework's argument check passes | Low: the error appears later | Decide and fix (Section 2.2) |
| Preserve error handling (Rule 1 MUST 1): a pre-cancelled token stops the sort | The framework sort can ignore a token that is already cancelled. Three edge-case tests reproduce it (E12) | Framework overload semantics | Low | Decide and fix (Section 2.2) |
| Preserve error handling (Rule 1 MUST 1): a list changed during enumeration fails | The `Nop.Data` async helpers no longer fail fast on a list change: an item appended during enumeration is read without an exception. One edge-case test reproduces it (E33) | Their `ToAsyncEnumerable` now binds to the framework converter, which skips the list's change check | Low: callers that append to a list while enumerating it no longer fail fast | Decide and fix (Section 2.2) |
| Preserve performance (Rule 1 MUST 1): the wrapper's allocations | Allocations roughly double (100,000 items: 1.60 → 3.30 MB) | The framework sort buffers twice | Low | Decide and fix (Section 2.2) |
| Preserve database connectivity behaviour (AAP 0.3.2) | Microsoft.Data.SqlClient 6.1.7 enforces configured `ServerCertificate` pins; a pin that does not match now fails | 6.1.7 is the forced minimum for the SQL Server cache on .NET 10 | Stale pins break database and cache connections | Verify the pins (Section 2.2) |
| Preserve sign-in behaviour (AAP 0.3.2) | Interactive Windows Entra sign-in goes through the WAM broker | A SqlClient 6.1.6+ change pulled in by the forced version | Windows prompts and policies may differ; unverified | Verify on Windows (Section 2.2) |
| Preserve input handling (Rule 1 MUST 1) | The Newtonsoft formatter stops reading a JSON body once the model-error limit is reached | A 10.0.16 security fix in Mvc.NewtonsoftJson | API clients that post several invalid fields get fewer errors | Accept or authorise compatibility work (Section 2.2) |
| Preserve logging (Rule 1 MUST 1) | Each failed outbound HTTP request adds two Information entries; container log lines grow about 47% | The Microsoft.Extensions.Http 10.0.16 logging change | More log volume and storage | Accept or add a filter (Section 2.2) |
| Preserve error output and data formats (Rule 1 MUST 1) | The top-level startup error repeats the rejected setting value; an edge-case test reproduces the message change (E27). Admin saves of unset typed settings would persist null instead of "" (traced in code, not run) | 10.0.16 binder behaviour | A rejected value can reach the logs; the stored settings format changes | Decide and verify a settings save (Section 2.2) |
| Preserve external sign-in behaviour (AAP 0.3.2) | Facebook sign-in calls Graph API v22.0 instead of v14.0 | The Authentication.Facebook 10.0.16 default | A live sign-in was never run | Test in a sandbox (Section 2.2) |
| The characterisation test needs no database (AAP 0.8.5) | `CanOrderByDescendingAwait` sits in a fixture whose setup initialises SQLite | AAP 0.8.5 places the test in `EntityRepositoryTests.cs`, which shares that setup | Test quality only | Move it to the database-independent wrapper fixture the edge-case tests added (Section 2.2) |
| Criterion 2b: no new warning category (AAP 0.8.3) | 54 warnings in five new categories (ASPDEPR005, ASPDEPR006, CA2024, CS0618, NU1510); the baseline has 3 | **Sanctioned by AAP D1**: non-blocking warnings are not fixed, and the fixes would change public constructors | Obsolete APIs may break in a later .NET | Separate clean-up, outside this scope |
| Criterion 3b: no 9.0.x reference (AAP 0.8.3) | Npgsql 9.0.3 kept (`Nop.Data.csproj:20`) | **Sanctioned by AAP 0.6.1**: Npgsql 10 is untested with linq2db 5.4.1 | None observed; PostgreSQL matches the baseline | Evaluate Npgsql 10 (Section 2.2) |
| Criterion 5: the installed store name appears in `<title>` (AAP 0.8.8) | The title reads "Your store. Home page title" | Existing behaviour: the title comes from the home-page title setting, identically on .NET 9. No title change is in scope | The criterion is unmet; there is no regression | Owner decision (Section 2.2) |
| Criterion 6: the container home page shows the store name in `<title>` (AAP 0.8.9) | Same title as criterion 5 | Same existing behaviour | The criterion is unmet; there is no regression | Owner decision (Section 2.2) |
| Identical provider-comparison results (AAP 0.8.8) | SQL Server is identical; MySQL and PostgreSQL product-review counts differ | Sample data seeds reviews at random, and baseline installs vary the same way | None | None needed; use a controlled dataset for any future identical-count check |
| Ordering scan reduces six baseline hits to three (AAP 0.7.2) | Sixteen hits remain | The extra hits are the authorised test `CanOrderByDescendingAwait` and 12 lines of the authorised edge-case tests | None | None needed |
| Steps R4 and R5 recorded separately, with each step's raw output kept (AAP 0.8.1, 0.8.5) | The fixed-test and verification stages were not run separately. `NET10_UPGRADE_REPORT.md` marks the historical baseline warning lines, restore assets and test commands as unverified | Not carried out as separate stages in this run | Audit trail only; every current figure was reproduced at HEAD | Optional; rerun the stages if an audit record is required |
| Every public route keeps its behaviour (AAP 0.1.1) | ASP.NET Core 10 cookie authentication returns 401/403 instead of a login redirect for known API endpoints. Bundled routes are unaffected | An ASP.NET Core 10 behaviour change with no allow-listed remedy | Clients of third-party plugin APIs that use store cookies | Include in the third-party plugin smoke test (Section 2.2) |
| One added test, no test for an unfixed difference, and no unrequested tests (AAP 0.2.1, 0.5.1, 0.8.5, 0.10.1; Rule 1 MUST NOT and IN SCOPE) | 1,778 edge-case test cases in 33 test files (8 new fixtures, 25 extended); 12 assert the .NET 9 behaviour and fail on .NET 10 | **Sanctioned**: the owner's pull-request review asked for "more edge test cases", which overrides the plan and the Rule. No production, project or configuration file changed | `dotnet test` exits 1 until the four reproduced halts are resolved | None needed; each failing test passes once its halt is fixed |
| Reuse existing helpers; no duplicated logic (Rule 1 MUST 3) | `CreateImmediatePublishCacheInstance` (`RedisSynchronizedMemoryCacheTests.cs:233`) builds its own cache instead of reusing `CreateCacheInstance` (line 17) | **Sanctioned**: the owner's request permits new test helpers but no change to an existing test member, so the existing helper could not be parameterised | Two similar test-only builders | None needed |
| One-line reason per changed file in the project guide (Rule 1 VALIDATION) | The 100 per-file reasons sit in the Change Ledger of `NET10_UPGRADE_REPORT.md`; this guide does not list them | The reasons were kept in a single ledger rather than duplicated here | Traceability is complete, but in another document | Copy the ledger into this guide or accept it (Section 2.2) |
| Diagnose every discrepancy; if no cause is established, report criterion 1 not met (AAP 0.8.4) | `CheckoutModelFactoryTests.CanPreparePaymentMethodModel` failed in 2 of 3 full runs at HEAD and passes alone (12 of 12), in every three-namespace subset and on .NET 9. No cause is established, yet `NET10_UPGRADE_REPORT.md` reports criterion 1 met and says the Checkout failures did not recur | The failure did not occur in the full runs the upgrade record measured, so it was never diagnosed | Criterion 1 is not met under the plan's own rule; the failure may be an unrecorded .NET 10 behaviour change | Diagnose the dependency and re-assess criterion 1 (Section 2.2) |
| Document every intermittent test (AAP 0.8.4) | Neither `NET10_UPGRADE_REPORT.md` nor the tracked guide names the Checkout test above or the live-VIES case `TaxServiceTests.CanCheckVatNumber("IT00478390347",Valid)` | Not carried out in this run | A reader may treat a known intermittent as a regression, or the reverse | Record both (Section 2.2) |
| Every evidence record can be re-run from the repository (AAP 0.10.3) | The E13 delivered-tree record in `NET10_UPGRADE_REPORT.md` cites commit `bf848812111ef7c96bf0d0abede71acd347ce459`, which the repository does not contain | The commit was replaced when the work was squashed into `8888268a31`, and the record was not re-anchored | That record's `git archive` commands cannot be re-run | Re-anchor E13 to a reachable commit (Section 2.2) |

**Directory sorting on a cold cache.** This blocks release. The allow-listed `ThenBy` lines compile and pass the 97 original directory, catalog and localization tests, but five edge-case tests whose localized-name lookup suspends reproduce the failure: on runtime 10.0.16, a tied display order combined with a suspending lookup makes the sort throw "Failed to compare two elements in the array". Every first states-list request after `POST /Admin/Common/ClearCache` returned 500, and the repeat request returned 200. With Redis or SQL Server distributed caching the requests never recover. The upstream fix ships only in a .NET 12 preview. The owner must choose: authorise awaiting the localized names before sorting in both services, wait for servicing, or keep distributed-cache stores on .NET 9.

**Plugins precompiled for .NET 9.** This blocks release wherever such a plugin is deployed. Public metadata for `Nop.Core`, `Nop.Services`, `Nop.Web.Framework` and `Nop.Web` is unchanged. `Nop.Data` differs in one member: `OrderByDescendingAwait` now returns the framework's `IOrderedAsyncEnumerable` instead of System.Linq.Async's. A .NET 9 binary that calls it throws `MissingMethodException`. The bundled plugins compile from source and are unaffected. Before cutover, the owner must list the third-party plugins and either recompile each against the net10.0 host or keep those stores on .NET 9.

**Storefront performance.** This blocks release until it is accepted or remedied. `Expression.Compile` on hot storefront paths costs far more under TieredPGO on 10.0.16, so server CPU per page rises 15–37% and checkout steps slow by 22–39%. With `DOTNET_TieredPGO=0` the regression on most pages falls to between 2% and 11%. Rule 1 requires preserved performance, but AAP 0.10.1 permits neither the switch nor code changes, so the AAP governs. The owner must decide whether to set the runtime switch, authorise caching of compiled expressions in the four services named above, or provision extra capacity.

**SQL Server driver behaviour.** This needs an operations decision. Microsoft.Data.SqlClient 6.1.7 is the lowest version that works with the SQL Server distributed cache on .NET 10. It now rejects a configured `ServerCertificate` pin that does not match the server certificate, for both data and cache connections, and it brokers interactive Windows Entra sign-in. Before rollout, operations must confirm that every configured pin matches the current server certificate and test each Entra mode in use on a representative host.

**Package behaviour changes.** These need an application-owner decision. Four behaviours change with packages that cannot be held back:

- Newtonsoft JSON input stops at the model-error limit.
- Failed outbound requests add log entries.
- The startup error echoes rejected setting values, and unset typed settings would be saved as null.
- Facebook sign-in moves to Graph API v22.0.

None of them breaks a bundled flow that was exercised. For each, the owner must accept the change, authorise compatibility work, or defer rollout. Facebook sign-in must also be verified with a sandbox app.

**Criteria 5 and 6 (home-page title).** This needs a product decision. Criteria 5 and 6 require the installed store's name in the home-page `<title>`. The sample data sets a home-page title, and nopCommerce renders "Your store. Home page title" on .NET 9 and .NET 10 alike. Every other startup and container check passes, including 27 installed plugins, runtime 10.0.16, ICU and $ prices. The owner should decide whether to accept the criteria as unmet because the behaviour is unchanged. No code change is in scope.

**The red test suite and criterion 1.** This needs a CI decision and diagnosis. The 12 failing edge-case tests pass on .NET 9 and fail on .NET 10 in every run, each listed in an `EDGE-FINDING: NET10-BREAK` line of commit `8888268a31` and tied to halt E12, E25, E27 or E33. They may not be skipped, so `dotnet test` exits 1. `CheckoutModelFactoryTests.CanPreparePaymentMethodModel` adds a thirteenth failure in some full runs; its fixture passes alone, so another fixture leaves state behind. Until that cause is found, criterion 1 stays unmet. CI should pass only when the failing set equals the 12 keys, so a real regression is not mistaken for an expected one.

# 6. Risk Assessment

| Risk | Category | Severity | Probability | Mitigation | Status |
|---|---|---|---|---|---|
| Checkout, address and state-list requests return HTTP 500 after the directory and localization caches expire together (every 60 minutes by default). With Redis or SQL Server distributed caching they keep failing | Technical | High | High | Fix both directory services before rollout. Until then, keep distributed-cache web farms on .NET 9 | Open |
| Storefront server CPU rises 15–37% and throughput falls 20–28%, so the current capacity may saturate at peak | Operational | High | High | Choose `DOTNET_TieredPGO=0` or a code remedy, re-measure, and size capacity before cutover | Open |
| Third-party plugins precompiled for .NET 9 that call `OrderByDescendingAwait` fail at runtime, and plugin APIs that use store cookies now return 401/403 | Integration | High | Medium | List the installed plugins, recompile against the net10.0 host, and test each API client | Open |
| SqlClient 6.1.7 rejects stale certificate pins, and Entra sign-in paths changed, so database or cache connections may fail after deployment | Security | Medium | Medium | Audit every `ServerCertificate` pin and test each Entra mode in use in staging | Open |
| Existing weaknesses carry into the new platform: 147 pre-existing issues are recorded, among them 11 input-handling vulnerabilities, 33 security-control weaknesses (stored script injection by vendors, full card data on the admin order page, sessions that survive sign-out), credential exposure in Debug or Trace logs, and 12 defects the edge-case tests exposed (for example, the card validator accepts non-ASCII digits and separator-only input) | Security | High | Medium | Track as separate security work; restrict vendor and admin access, enable lockout, never enable Debug or Trace logging in production | Open (out of migration scope) |
| Package behaviour shifts reach integrators (Newtonsoft stops at the error limit, more log lines, a new settings save format, Facebook Graph v22), and external-account plugins, IIS hosting and upgrades from older databases were never exercised | Integration | Medium | Medium | Owner decision per change; sandbox tests for the 11 external-account plugins; an IIS staging deploy with the Hosting Bundle; a 4.80 upgrade on each provider | Open |
| The suite exits 1 by design (12 halt reproductions), an order-dependent Checkout test and a live-VIES test fail intermittently, and some edge-case tests assert exact .NET resource messages that a runtime patch may reword, so a real regression can hide among expected failures | Technical | Medium | High | Gate CI on the failing set equalling the 12 `EDGE-FINDING` keys, rerun intermittent fixtures, and isolate the Checkout test's dependency | Open |
| The 54 obsolete-API and analyzer warnings may become errors in a later .NET. With .NET 9 out of support, a rollback leaves an unpatched runtime | Technical | Medium | Low | Plan the warning clean-up; treat a .NET 9 rollback as short-term only | Open |

# 7. Visual Project Status

```mermaid
%%{init: {'theme': 'base', 'themeVariables': {'pie1': '#5B39F3', 'pie2': '#FFFFFF', 'pieStrokeColor': '#B23AF2', 'pieOuterStrokeColor': '#B23AF2'}}}%%
pie title Project Hours Breakdown
    "Completed Work (314h)" : 314
    "Remaining Work (141h)" : 141
```

Remaining hours by priority, from Section 2.2:

| Priority | Categories | Hours | Share of remaining |
|---|---|---|---|
| High | Cold-cache directory sorting, storefront performance, precompiled third-party plugins | 42 | 29.8% |
| Medium | Pkcs packaging, async-helper contracts, SQL Server pins and Entra, package behaviour decisions, external-account sandboxes, hosting and upgrade paths, staging cutover, Checkout test diagnosis | 84 | 59.6% |
| Low | Characterisation test move, Npgsql 10 evaluation, title decision and README line, intermittent-test and evidence records, per-file reasons | 15 | 10.6% |
| **Total** | | **141** | **100%** |

# 8. Summary & Recommendations

The platform move is delivered exactly as planned. All 30 framework declarations, the SDK pin, both container images, the build helper, the 24 plugin templates and the ten package versions now target .NET 10. Only five forced source lines differ from the .NET 9 production code. The tests add one characterisation test and the 1,778 edge-case test cases the owner's review requested, and each of the 100 changed files has a recorded reason in the Change Ledger of `NET10_UPGRADE_REPORT.md`. The suite has 2,839 tests: in the best of three runs, 2,819 passed, 8 were skipped and 12 failed. The 12 failures are edge-case tests that pass on .NET 9 (2,831 passed, 0 failed there) and reproduce recorded .NET 10 halts. 1,060 of the 1,061 earlier tests keep their baseline outcome in every run; the exception, an order-dependent Checkout test, failed in 2 of 3 runs. A SQL Server install loads all 27 plugins on runtime 10.0.16 and serves the storefront, catalog, search and admin dashboard. Paired comparisons with the .NET 9 baseline cover routes, screens, flows, security controls and SQL. Installs on all three database providers match, apart from product-review counts that sample data seeds at random.

The project is **69.0% complete**: 314 of 455 hours. The remaining 141 hours are mostly decisions and fixes for behaviour that .NET 10 changes, which the agreed scope did not allow to be remedied:

- directory sorting on a cold cache
- storefront CPU and latency
- binary compatibility for precompiled plugins
- SQL Server driver security and sign-in
- four package behaviour changes

Six of the seven success criteria are not met:

- **Anticipated and sanctioned by the plan:** two (new warning categories, and Npgsql kept at 9.0.3).
- **Behaviour unchanged from .NET 9:** two (the home-page title).
- **Packaging change outstanding:** one (the cryptography assembly in five plugin folders).
- **Cause not yet established:** one (the order-dependent Checkout test failure, criterion 1).

The critical path to production starts with the cold-cache sorting fix, which is the only defect that breaks checkout; once it lands, five of the 12 failing edge-case tests turn green. Next come the performance decision with a re-measurement, and recompiling any third-party plugins. Then SQL Server certificate pins and Entra modes must be verified, the 11 external-account integrations and IIS hosting tested in sandboxes, and a 4.80 database upgrade rehearsed before the staging cutover. In parallel, the Checkout test's dependency should be diagnosed to close criterion 1, and CI should accept a run only when its failing set equals the 12 `EDGE-FINDING` keys.

| Success metric | Target | Current |
|---|---|---|
| Test outcomes vs .NET 9 | Earlier tests identical in every run; each edge case passes on both runtimes or reproduces a recorded halt | ⚠ 1,060 of 1,061 earlier tests identical in 3 of 3 runs; 12 halt reproductions failing; .NET 9 run 2,831 passed, 0 failed |
| Cold-cache directory requests | 0 HTTP 500 | ❌ First request fails after each clear or expiry |
| Storefront CPU per request vs .NET 9 | Within 5% | ❌ +15–37% |
| Plugins installed and loaded | 27 of 27 | ✅ 27 of 27 |
| Success criteria met | 7 of 7 | ⚠ 1 of 7 |

**Production readiness: not ready.** The three High items in Section 2.2 block release. Once they are closed and the Medium verification items pass in staging, the migration can ship. That matters because the .NET 9 baseline is out of support, so staying on it is not a safe long-term option.

# 9. Development Guide

## System Prerequisites

- Linux x64 (validated) or Windows. On Linux, ICU must be installed (for example `libicu`), or `dotnet` aborts with "Couldn't find a valid ICU package".
- .NET SDK 10.0.100 or later. The build was validated with SDK 10.0.405 and runtime 10.0.16. `global.json` pins `10.0.100` with `rollForward: latestFeature`.
- A database server: SQL Server 2019 (`mcr.microsoft.com/mssql/server:2019-latest`), MySQL or PostgreSQL.
- Docker Engine with BuildKit, needed only for the container image, because the `Dockerfile` uses `$BUILDPLATFORM`.
- The .NET 9 SDK is optional and needed only to reproduce the baseline (commit `641e9ab7a5`).
- Node.js is not needed, because `wwwroot/lib_npm` is tracked.

## Environment Setup

Run every command from the repository root unless a step changes directory.

```bash
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 CI=true MSBUILDDISABLENODEREUSE=1
dotnet --version          # expect 10.0.x (validated: 10.0.405)
```

For a local SQL Server, use the image the compose file names:

```bash
docker run -d --name nop-mssql -p 127.0.0.1:1433:1433 \
  -e ACCEPT_EULA=Y -e MSSQL_PID=Developer -e MSSQL_SA_PASSWORD='<strong-password>' \
  mcr.microsoft.com/mssql/server:2019-latest
docker logs nop-mssql 2>&1 | grep -m1 "ready for client connections"
```

## Build, Test and Publish

```bash
# Release build of the whole solution (~50–60 s). Plugins build only through the solution.
dotnet build src/NopCommerce.sln -c Release --no-incremental -nodeReuse:false
# Expected: "0 Error(s)" and "54 Warning(s)"

# Publish straight after the Release build, into an empty directory outside the checkout (~35 s)
dotnet publish src/Presentation/Nop.Web/Nop.Web.csproj -c Release -o ../nop-publish -nodeReuse:false
grep -E '"tfm"|"version"' ../nop-publish/Nop.Web.runtimeconfig.json   # net10.0 / 10.0.0
ls ../nop-publish/Plugins | wc -l                                      # 28 (27 plugins + Uploaded)

# Full test suite (~90 s including its Debug build). It rewrites src/Presentation/Nop.Web/Plugins/*, so run it after publishing, never at the same time.
dotnet test src/Tests/Nop.Tests -nodeReuse:false --logger "console;verbosity=normal"
# Expected: Total 2839, Passed 2819, Skipped 8, Failed 12, exit code 1.
# The 12 failures are edge-case tests that reproduce recorded .NET 10 halts.
# CheckoutModelFactoryTests.CanPreparePaymentMethodModel can fail as a 13th in some full runs (order-dependent).

# Only the five fixtures that hold the 12 halt reproductions
dotnet test src/Tests/Nop.Tests -nodeReuse:false --filter "FullyQualifiedName~AsyncIEnumerableExtensionsOrderingTests|FullyQualifiedName~Nop.Data.Tests.AsyncIEnumerableExtensionsTests|FullyQualifiedName~CountryServiceTests|FullyQualifiedName~StateProvinceServiceTests|FullyQualifiedName~Nop.Services.Tests.Configuration.SettingServiceTests"
# Expected: Total 258, Passed 246, Failed 12

# The halt reproductions the suite is expected to fail (12 lines: E12 5, E25 5, E27 1, E33 1)
git log --format=%B 6220929426..HEAD | grep -E '^EDGE-FINDING: NET10-BREAK'

# One fixture
dotnet test src/Tests/Nop.Tests -nodeReuse:false --filter "FullyQualifiedName~Nop.Tests.Nop.Data.Tests.EntityRepositoryTests"
```

## Application Startup

Never run the host from the checkout, because the installer writes `App_Data/appsettings.json` and `App_Data/plugins.json`.

```bash
cp -r ../nop-publish ../nop-run && cd ../nop-run
ASPNETCORE_URLS=http://127.0.0.1:5000 InstallationConfig__DisabledPlugins=None dotnet Nop.Web.dll > host.log 2>&1 &
sleep 12 && curl -s -o /dev/null -w '%{http_code}\n' http://127.0.0.1:5000/install   # 200
```

`InstallationConfig__DisabledPlugins=None` empties the installer's default skip list, so all 27 plugins install, including Azure Blob and Cloudflare Images.

To install headlessly (about 30 s), run these commands from `../nop-run`. You can also open `/install` in a browser.

```bash
B=http://127.0.0.1:5000
curl -s -c cookies.txt "$B/install" -o install.html
TOKEN=$(grep -o 'name="__RequestVerificationToken" type="hidden" value="[^"]*"' install.html | head -n 1 | sed 's/.*value="//;s/"$//')
curl -s -b cookies.txt -c cookies.txt -X POST "$B/install" \
  --data-urlencode "__RequestVerificationToken=$TOKEN" \
  --data-urlencode "AdminEmail=admin@example.com" \
  --data-urlencode "AdminPassword=<admin-password>" --data-urlencode "ConfirmPassword=<admin-password>" \
  --data-urlencode "DataProvider=sqlserver" --data-urlencode "ConnectionStringRaw=true" \
  --data-urlencode "ConnectionString=Data Source=127.0.0.1,1433;Initial Catalog=nop_dev;User ID=sa;Password=<strong-password>;TrustServerCertificate=True" \
  --data-urlencode "CreateDatabaseIfNotExists=true" --data-urlencode "InstallSampleData=true" \
  --data-urlencode "SubscribeNewsletters=false" --data-urlencode "UseCustomCollation=false" \
  -o install-result.html
grep -c restartapplication install-result.html    # 1 = success
```

Then restart the host so that the queued plugins install, and wait until the home page responds:

```bash
kill $(lsof -ti tcp:5000 -sTCP:LISTEN)
ASPNETCORE_URLS=http://127.0.0.1:5000 InstallationConfig__DisabledPlugins=None dotnet Nop.Web.dll > host.log 2>&1 &
until [ "$(curl -s -o /dev/null -w '%{http_code}' --max-time 60 http://127.0.0.1:5000/)" = 200 ]; do sleep 5; done
python3 -c "import json;d=json.load(open('App_Data/plugins.json',encoding='utf-8-sig'));print(len(d['PluginNamesToInstall']),len(d['InstalledPlugins']))"   # 0 27
```

For MySQL use `DataProvider=mysql` with `Server=…;Port=3306;Database=…;Uid=root;Pwd=…;`. For PostgreSQL use `DataProvider=postgresql` with `Host=…;Port=5432;Database=…;Username=postgres;Password=…;`.

## Verification Steps

```bash
B=http://127.0.0.1:5000; UA="Mozilla/5.0"
curl -s "$B/" | grep -o '<title>[^<]*</title>'                                 # Your store. Home page title
curl -s "$B/" | grep -c 'swiper nop-slider'                                    # 1
curl -s -o /dev/null -w '%{http_code} %{redirect_url}\n' "$B/admin"            # 302 .../login?returnUrl=%2Fadmin
curl -s "$B/country/getstatesbycountryid/?countryId=237&addSelectStateItem=true" | python3 -c "import sys,json;print(len(json.load(sys.stdin)))"   # 63
grep -o 'Microsoft\.\(NETCore\|AspNetCore\)\.App/[0-9.]*' /proc/$(lsof -ti tcp:5000 -sTCP:LISTEN)/maps | sort -u   # 10.0.16

# Admin sign-in. Send a browser `User-Agent` header, because curl's default is classified as a crawler and never authenticates.
curl -s -A "$UA" -c adm.txt "$B/login?returnUrl=%2Fadmin" -o login.html
T=$(grep -o 'name="__RequestVerificationToken" type="hidden" value="[^"]*"' login.html | head -n 1 | sed 's/.*value="//;s/"$//')
curl -s -A "$UA" -b adm.txt -c adm.txt -X POST "$B/login?returnUrl=%2Fadmin" --data-urlencode "__RequestVerificationToken=$T" \
  --data-urlencode "Email=admin@example.com" --data-urlencode "Password=<admin-password>" --data-urlencode "returnUrl=/admin" -o /dev/null -w '%{http_code}\n'   # 302
curl -s -A "$UA" -b adm.txt "$B/admin" -o dash.html && grep -o '<title>[^<]*</title>' dash.html   # Dashboard / nopCommerce administration
```

## Example Usage: Reproducing the Open Cold-Cache Defect

`ClearCache` accepts POST only; a GET returns 404. Run these after the sign-in above. After a cache clear, the first states-list request returns 500 and the repeat returns 200.

```bash
T=$(grep -o 'name="__RequestVerificationToken" type="hidden" value="[^"]*"' dash.html | head -n 1 | sed 's/.*value="//;s/"$//')
curl -s -A "$UA" -b adm.txt -X POST "$B/Admin/Common/ClearCache" --data-urlencode "__RequestVerificationToken=$T" --data-urlencode "returnUrl=/admin" -o /dev/null -w '%{http_code}\n'   # 302
curl -s -o /dev/null -w '%{http_code}\n' "$B/country/getstatesbycountryid/?countryId=237&addSelectStateItem=true"   # 500 (open defect)
curl -s -o /dev/null -w '%{http_code}\n' "$B/country/getstatesbycountryid/?countryId=237&addSelectStateItem=true"   # 200
```

## Container Image

Build from a clean export, so that local `bin/`, `obj/` and plugin output stay out of the build context:

```bash
mkdir -p ../nop-image && git archive HEAD | tar -x -C ../nop-image
cd ../nop-image && docker build --platform linux/amd64 --progress=plain -t nopcommerce:net10 .   # ~5 min with a warm base image
docker run -d --name nop-web -p 127.0.0.1:8080:80 -e InstallationConfig__DisabledPlugins=None nopcommerce:net10
```

Install against port 8080, using a database hostname the container can reach, then run `docker restart nop-web`.

## Troubleshooting

- **"Couldn't find a valid ICU package"**: install the distribution's ICU package (for example `libicu78` on Ubuntu 25.10).
- **Plugin folders empty after `dotnet build src/Presentation/Nop.Web`**: plugins build only through `src/NopCommerce.sln`, because their `OutputPath` is `src/Presentation/Nop.Web/Plugins/<Name>`.
- **Publish missing plugins, or tests failing on plugin files**: do not run `dotnet test` while a publish is in progress; the test build's `NopClear` step rewrites the same folders.
- **Publish fails with `MSB3030` "Could not copy the file … because it was not found" for a file under `Plugins/`**: a plugin folder held a file that the publish's own build pruned (a pre-existing build defect). Discard that output directory, which is incomplete, republish into a fresh empty directory, and check that `Plugins` holds 27 plugin folders plus `Uploaded`.
- **`dotnet test` exits 1 with 12 failures**: this is expected until the halts are resolved. Compare the failing tests with the 12 `EDGE-FINDING: NET10-BREAK` lines (Section 9, Build, Test and Publish). Any other failure is new, apart from the intermittents below.
- **A 13th failure in `CheckoutModelFactoryTests.CanPreparePaymentMethodModel` ("DisplayRewardPoints to be True") or `TaxServiceTests.CanCheckVatNumber("IT00478390347",Valid)`**: both are intermittent. The Checkout test depends on test order and passes when its fixture runs alone (12 of 12); the VAT test calls the live EU VIES service. `DistributedCacheManagerTests` and `LockerTests.Distributed_CanCancelAsync` carry pre-existing timing races. Rerun the fixture to confirm.
- **Filtered runs that pair `DistributedCacheManagerTests` with `SettingServiceTests` or `LocalizationServiceTests` fail many tests**: the distributed-cache fixture's cleanup clears the shared cache-key registry (a pre-existing test defect). Run those fixtures separately or run the full suite.
- **Install POST returns 200 without `restartapplication`**: validation or setup failed. Read the error text in the response body.
- **`/admin` keeps redirecting to `/login` after a successful sign-in POST**: the client's `User-Agent` header is classified as a crawler. Send a browser `User-Agent` header.
- **`json.load` fails on `plugins.json`**: the file starts with a UTF-8 BOM; open it with `encoding='utf-8-sig'`.
- **HTTP 500 "Failed to compare two elements in the array" on address, checkout or state-list requests**: this is the open cold-cache sorting defect (Section 5.2). With in-process caching a retry succeeds. With Redis or SQL Server distributed caching it keeps failing until the fix lands.
- **Storefront slower than on .NET 9**: as a mitigation that still needs evaluation, start the host with `DOTNET_TieredPGO=0` and measure (Section 6).

# 10. Appendices

## A. Command Reference

| Purpose | Command |
|---|---|
| SDK check | `dotnet --version` |
| Release build | `dotnet build src/NopCommerce.sln -c Release --no-incremental -nodeReuse:false` |
| Full tests | `dotnet test src/Tests/Nop.Tests -nodeReuse:false` (2,839 tests; 12 expected halt failures, exit 1) |
| Halt-reproduction fixtures | `dotnet test src/Tests/Nop.Tests -nodeReuse:false --filter "FullyQualifiedName~AsyncIEnumerableExtensionsOrderingTests\|FullyQualifiedName~Nop.Data.Tests.AsyncIEnumerableExtensionsTests\|FullyQualifiedName~CountryServiceTests\|FullyQualifiedName~StateProvinceServiceTests\|FullyQualifiedName~Nop.Services.Tests.Configuration.SettingServiceTests"` (258 tests, 12 failed) |
| Expected failing set | `git log --format=%B 6220929426..HEAD \| grep -E '^EDGE-FINDING: NET10-BREAK'` (12 lines) |
| Publish | `dotnet publish src/Presentation/Nop.Web/Nop.Web.csproj -c Release -o <empty-dir>` |
| Run host | `ASPNETCORE_URLS=http://127.0.0.1:<port> InstallationConfig__DisabledPlugins=None dotnet Nop.Web.dll` |
| Container image | `docker build --platform linux/amd64 --progress=plain -t nopcommerce:net10 .` |
| One-patch check | `git grep -n -E 'Include="(Microsoft\|System)\.[^"]*" Version="10\.' -- '*.csproj'` (7 lines) |
| Leftover tokens | `git grep -n -I -E "net9\.0\|9\.0\.9" -- ':!NET10_UPGRADE_REPORT.md'` (3 lines, all in this guide: the Section 2.1 package row and the Appendix D framework and package rows) |
| Framework audit | `git grep -n -I -E "net9\|9\.0\.[0-9]+\|9\.0-alpine" -- '*.csproj' '*.props' '*.proj' '*.targets' 'global.json' 'Dockerfile' '*.runtimeconfig.json'` (only Npgsql 9.0.3) |
| Changed set | `git diff --name-status 641e9ab7a5...HEAD` (100 paths) |

## B. Port Reference

| Port | Use |
|---|---|
| 5000 (any free local port) | Kestrel host via `ASPNETCORE_URLS` |
| 80 | Container HTTP port (`Dockerfile`); publish it to a local port |
| 1433 / 3306 / 5432 | SQL Server / MySQL / PostgreSQL defaults |

## C. Key File Locations

| File | Role |
|---|---|
| `global.json` | SDK pin 10.0.100 |
| `src/Directory.Build.props` | `TargetFramework` net10.0, `LangVersion` 13.0, NU1901–NU1904 suppression |
| `Dockerfile` | `sdk:10.0-alpine` build stage, `aspnet:10.0-alpine` runtime stage |
| `src/Build/ClearPluginAssemblies.{dll,proj,runtimeconfig.json}` | `NopClear` plugin-output pruning helper (net10.0) |
| `src/Libraries/Nop.Data/Extensions/AsyncIEnumerableExtensions.cs:195-200` | `OrderByDescendingAwait` wrapper on the framework overload |
| `src/Libraries/Nop.Services/Directory/CountryService.cs:86-94` | Country sort (open cold-cache defect) |
| `src/Libraries/Nop.Services/Directory/StateProvinceService.cs:121-127` | State sort (open cold-cache defect) |
| `src/Tests/Nop.Tests/SqLiteNopDataProvider.cs:220-221,311-312` | SQLite single-quoted literals |
| `src/Tests/Nop.Tests/Nop.Data.Tests/EntityRepositoryTests.cs:305-315` | `CanOrderByDescendingAwait` |
| `src/Tests/Nop.Tests/Nop.Data.Tests/AsyncIEnumerableExtensions*Tests.cs`, `src/Tests/Nop.Tests/Nop.Services.Tests/Directory/{Country,StateProvince}ServiceTests.cs`, `src/Tests/Nop.Tests/Nop.Services.Tests/Configuration/SettingServiceTests.cs` | Edge-case fixtures holding the 12 halt-reproducing tests |
| `src/Tests/Nop.Tests/Nop.Services.Tests/{Catalog/CategoryServiceTests,ExportImport/ImportManagerTests,Vendors/VendorServiceTests}.cs`, `src/Tests/Nop.Tests/Nop.Web.Tests/Mvc/ModelBinding/Binders/InvariantNumberModelBinderTests.cs` | The other four new edge-case fixtures (25 existing fixtures were extended) |
| `src/Tests/Nop.Tests/Nop.Core.Tests/CommonHelperTests.cs:372` | `CultureScope`, the shared helper that sets and restores the thread culture in culture-sensitive tests |
| `src/Tests/Nop.Tests/Nop.Services.Tests/Caching/RedisSynchronizedMemoryCacheTests.cs:264` | `InProcessRedisTransport`, the in-process Redis double that routes messages by channel |
| `NET10_UPGRADE_REPORT.md` | Upgrade record: findings, Open Items, Change Ledger, evidence entries |
| `README.md:13` | Product line still naming .NET 9 (left unchanged) |

## D. Technology Versions

| Component | Before | After |
|---|---|---|
| Target framework | net9.0 | net10.0 |
| SDK pin / validated SDK | 9.0.100 / 9.0.321 | 10.0.100 / 10.0.405 |
| Runtime | 9.0.23 | 10.0.16 |
| C# language version | Default (13) | 13.0, pinned |
| Docker images | sdk/aspnet 9.0-alpine | sdk/aspnet 10.0-alpine |
| Microsoft / System packages (7) | 9.0.9 | 10.0.16 |
| Azure.Identity | 1.16.0 | 1.17.1 |
| Microsoft.Data.SqlClient | 6.1.1 | 6.1.7 |
| System.Linq.Async | 6.0.3 | 7.0.0 |
| Kept: Npgsql, linq2db, FluentAssertions, System.Net.NameResolution | 9.0.3, 5.4.1, 7.2.0, 4.3.0 | Unchanged |
| Test stack | NUnit 4.4.0, NUnit3TestAdapter 5.1.0, Moq 4.20.72 | Unchanged |

## E. Environment Variable Reference

| Variable | Purpose |
|---|---|
| `ASPNETCORE_URLS` | Kestrel bind address, for example `http://127.0.0.1:5000` |
| `InstallationConfig__DisabledPlugins=None` | Empties the installer's default skip list, so all 27 plugins install |
| `CacheConfig__DefaultCacheTime` | Cache lifetime in minutes (default 60); a short value reproduces the expiry defect quickly |
| `DOTNET_TieredPGO=0` | Runtime switch that largely removes the storefront CPU regression; not applied, and pending a decision |
| `DOTNET_CLI_TELEMETRY_OPTOUT`, `DOTNET_NOLOGO`, `MSBUILDDISABLENODEREUSE` | Quiet, non-interactive CLI runs |

## F. Developer Tools Guide

- To check which runtime a running host uses, read `/proc/<pid>/maps` for `Microsoft.NETCore.App/<version>`.
- On SQL Server, query `SELECT ShortMessage FROM [Log] WHERE LogLevelId >= 40`. The cold-cache defect logs "Failed to compare two elements in the array".
- For a .NET 9 comparison, run `git archive 641e9ab7a5 | tar -x -C ../nop-base` and run the same commands there; the tree's `global.json` selects SDK 9.0.x.
- To run the edge-case tests on .NET 9 as well, copy the 33 edge-case test files into that tree, then run `dotnet test src/Tests/Nop.Tests -nodeReuse:false` inside it. Expected: Total 2839, Passed 2831, Skipped 8, Failed 0.

```bash
git diff --name-only 6220929426 HEAD -- src/Tests | while read -r f; do
  mkdir -p "../nop-base/$(dirname "$f")"; git show HEAD:"$f" > "../nop-base/$f"
done
```

## G. Glossary

| Term | Meaning |
|---|---|
| Allow-list | The fixed set of edits the plan permits. Any other forced change becomes a halt |
| Halt | A .NET 10 behaviour change that no permitted edit restores, recorded with options for an owner decision |
| Halt reproduction | An edge-case test that asserts the .NET 9 behaviour, passes on .NET 9 and fails the same way on .NET 10 in every run; listed in an `EDGE-FINDING: NET10-BREAK` commit line |
| Edge-case test | A test of a boundary or corner condition: empty, null, single, duplicate and tied inputs, boundary values, Unicode and culture, cancellation, invalid input and error paths |
| Paired run | The same test files run on the .NET 9 baseline tree and the .NET 10 tree, compared test by test |
| Cold cache | The state after an admin cache clear or entry expiry, when directory and localization entries are re-read |
| Copy-local plugin | A plugin that ships its own package assemblies (`CopyLocalLockFileAssemblies=true`): Facebook, Azure Blob, Brevo, Google Authenticator, Avalara |
| `NopClear` | Build target that removes host-duplicated assemblies from plugin output folders |
| TieredPGO | .NET runtime profile-guided optimisation, linked to the storefront CPU regression |
