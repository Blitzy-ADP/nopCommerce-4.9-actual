# nopCommerce 4.90 on .NET 10: Upgrade Report

## At a Glance

1. **The migration is not complete.** Address and checkout pages can fail, and precompiled plugins that use the sorting helper fail (see Forced code changes and Plugin-binary compatibility).
2. **Other compatibility halts await decisions.** They cover SQL Server certificate pins and Windows Entra sign-in, JSON input, outbound-failure logging, startup errors and settings saves, Facebook sign-in, sorting, list-change detection, a SQLite-only test and storefront capacity (see Open Items and Performance).
3. **Five success criteria are not met:** warnings, the Npgsql pin, a plugin dependency and the home-page title (see Open Items).
4. **Existing tests match; paired database installs match on the measured checks with one exception** (see Test equivalence and Database providers).
5. **Edge-case tests confirm target-only breaks.** Their failures stay in the suite until the halts are decided (see Test equivalence); a later case found an older newsletter-import defect (see Open Items).
6. **The platform moved as specified, with only forced fixes** (see Platform and SDK, Packages and Forced code changes).
7. **The installed store ran with all 27 plugins on the host and in the container** (see Startup and Container).
8. **The report records 147 issues that predate the migration; none was fixed.** The most urgent concern log exposure and security controls (see Open Items).

Scope covered: platform and forced changes, tests, and build, publish, startup, provider, container and plugin compatibility checks.

Scope excluded: nopCommerce version, schema and migrations, upgrade scripts, plugin metadata, hosting files, new language or framework features, the package-audit suppression and FluentAssertions 8.

Open gaps: compatibility halts, unmet criteria and unverified coverage are listed in Open Items.

24 of 24 items covered [E1].

2 of 7 success criteria met [E1].

## Scope and Approach

The work targets the platform only: nopCommerce stays at 4.90, with no schema or supported-version metadata edits. Equivalence measurements pair the migrated checkout with the .NET 9 baseline, untouched or, for the delivered test suite, carrying its test sources; container checks are target-only, and intermediate runs isolate failures and fixes [E3]. Validation used SDK 10.0.405 and runtime 10.0.16. A fresh registry check confirmed 10.0.16 as the latest common patch for the seven migration references; the derived minimums were Azure.Identity 1.17.1 and Microsoft.Data.SqlClient 6.1.7. Measurements made after the final run are labelled remediation run or fresh closing verification [E2].

## Findings by topic

### Platform and SDK

| Item | Count | Change |
| --- | --- | --- |
| Framework declarations | 30 | Shared build properties, 27 plugins and both helper build files target .NET 10; none names .NET 9 [E4]. |
| Plugin-authoring templates | 24 | Match the host framework target [E4]. |
| SDK pin | 1 | Moved to the 10.0 line; roll-forward unchanged [E4]. |
| Container base images | 2 | Moved to the 10.0 Alpine line [E4]. |
| Rebuilt plugin-pruning helper | 1 | Ran successfully in the recorded solution builds [E5]. |
| Byte-checked text files | 65 and 25 | Original run: 65 manifest-edited files byte-exact outside the planned edits. Refine: 25 updated test files keep their original bytes apart from added lines. Line endings, byte-order marks and final newlines preserved; no whitespace-only edits or renames [E6]. |
| Change ledger | 100 files | Records the scope reason for every changed file [E24]. |

### Packages

| Item | Count | Change |
| --- | --- | --- |
| Direct references re-versioned | 10 | None added or removed [E7]. |
| Shared patch 10.0.16 | 7 | Microsoft.AspNetCore.Mvc.NewtonsoftJson, Microsoft.AspNetCore.Mvc.Razor.RuntimeCompilation, Microsoft.Extensions.Caching.SqlServer, Microsoft.Extensions.Caching.StackExchangeRedis, System.Configuration.ConfigurationManager, Microsoft.AspNetCore.Authentication.Facebook, Microsoft.Data.Sqlite [E7]. |
| SQL Server cache dependency minimums | 2 | Azure.Identity 1.17.1 and Microsoft.Data.SqlClient 6.1.7 [E7]. |
| Async LINQ compatibility | 1 | System.Linq.Async 7.0.0 is the first release to compile beside the framework's async LINQ [E7]. |
| Kept pins | 4 | Npgsql 9.0.3, linq2db 5.4.1 and System.Net.NameResolution 4.3.0 stay. The framework already supplied name resolution, so the redundant-package notice prompted no change. FluentAssertions stays below its relicensed version 8 [E8]. |
| Resolved graph | 3 added, 27 re-versioned, 123 removed | Removals span 122 distinct package IDs [E9]. |
| Restore assets | 48 | Selected assets recorded for every declaration [E28]. |

The newer SQL Server driver enforces configured certificate pins on managed connections and brokers interactive Windows Entra sign-in [E26]. The Newtonsoft JSON reader now stops at the error limit; Facebook sign-in uses Graph API v22.0 [E27]. See Open Items for rollout decisions and checks.

### Forced code changes

| Cause | Effect without the fix | Fix |
| --- | --- | --- |
| C# 14 binds list-membership checks inside database queries differently | 18 tests fail: linq2db 5.4.1 cannot translate localization, product and vendor queries | One build setting keeps C# 13 for every project [E10] |
| The framework now ships async LINQ, and System.Linq.Async's sorting methods no longer bind at runtime | 14 tests fail across country and state lists, address forms and checkout | Three calls use framework sorting |
| Microsoft.Data.Sqlite 10 ships a stricter SQLite engine | 2 tests fail in the test-only data provider | Two test queries use accepted string literals for sequence lookups |

In runtime checks, after a cache reset or routine expiry, state lists, address forms and checkout failed on the target even in an English-only store. With in-process caching, retries recover and restarts failed only with a second store language; with Redis or SQL Server distributed caching, affected requests keep failing. New service-level tests reproduce the underlying sorting defect; no .NET 10 update contains the upstream fix [E25].

The characterisation test fails before the wrapper fix; further cases confirm sort-key use and reproduce the missing-key and cancellation halts [E11][E12].

### Test equivalence

Three baseline runs agreed on all 1,060 cases: 1,052 passed, 8 skipped for documented reasons. Three final target runs decide equivalence: they kept every outcome and skip reason and added the characterisation test, which passes on both runtimes. With 1,763 edge-case tests, three full target runs kept those outcomes; fixture-filtered runs alone, three per runtime, passed 15 later ones. All 1,778 pass on the baseline; the 12 target failures reproduce halts [E13], including the startup error-text halt [E27].

### Build warnings

Both SDKs built the solution with zero errors. In the remediation run's full-line count, warnings rose from 3 to 54 across five new categories: obsolete ASP.NET Core forwarded-header and action-context APIs, obsolete System.Linq.Async methods, an async-stream analyzer advisory and the redundant-package notice [E14]. None falls on an edited line. The warnings remain visible: fixes would change public constructors or exceed the forced minimum.

### Publish and plugins

The Release publish keeps workstation, non-concurrent garbage collection. The host and all 27 plugin folders target .NET 10, and pruning left no duplicate host assemblies. All five copy-local plugins lack a required cryptography assembly in their folders; ASP.NET Core supplies it at runtime [E15].

### Plugin-binary compatibility

Plugins precompiled for .NET 9 that call the affected sorting helper fail on .NET 10 and must be recompiled. The old package breaks the build, and no permitted change restores binary compatibility [E16].

### Database providers

On SQL Server, MySQL and PostgreSQL, the paired installs matched on measured column shapes (146 tables, 1,292 columns), installed plugin sets, page checks and selected catalog and search results, including prices. The comparison is not identical: in fresh closing verification, MySQL and PostgreSQL differed in randomly seeded product-review counts, which also vary between baseline installs; SQL Server matched [E17].

### Startup

On SQL Server the web installer completed and the host restarted. The category page, anonymous admin redirect, signed-in dashboard and warnings page met their checks; the valid installation logged no plugin load warnings or error-level events. The Swiper storefront and admin views compiled at runtime. The home-page title shows the default and home-page titles, not the installed store name [E18].

Failed outbound HTTP requests now add routine log entries, and the top-level startup error for an invalid setting now repeats the rejected value, so logs that keep only that message now receive it. Admin saves would change the stored format of unset settings (see Open Items) [E27].

### Container

The Alpine image built from recorded base-image digests, and the checked native libraries resolved. After installation and restart, the store ran on 10.0.16, loaded ICU and displayed US-dollar prices. The container also failed the title check described in Startup [E19].

### Performance

Storefront pages and checkout steps need about 15–37% more server processing, and median cart response time rose 22–45%. The mixed workload completes 20–28% fewer requests. Tested JSON, admin and database work showed no regression; disabling the runtime optimisation or removing repeated processing in code is outside the plan [E32].

## Open Items

| Gap | Resolution or next step |
| --- | --- |
| Halt: directory sorting on cache misses [E25] | Authorise the two-service fix, wait for a .NET 10 servicing release with the upstream fix and re-verify, or keep affected stores, including distributed-cache web farms, on the baseline [E30]. |
| Halt: precompiled plugin binary compatibility [E16] | Accept recompilation of affected third-party plugins, authorise a compatibility change outside this plan, or keep those deployments on the baseline [E30]. |
| Halt: storefront capacity and response times [E32] | Authorise a runtime switch or code change, wait for a servicing fix and re-verify, accept the extra server cost, or stay on the baseline [E30]. |
| Halt: sorting no longer rejects a missing sort key immediately [E12] | Authorise restoring immediate rejection, accept the change, or keep affected deployments on the baseline [E30]. |
| Halt: sorting proceeds after a request is already cancelled [E12] | Authorise honouring cancellation before sorting, accept the change, or keep affected deployments on the baseline [E30]. |
| Halt: sorting allocates roughly twice the memory [E12] | Authorise allocation-equivalent sorting and remeasure, accept the extra memory, or keep affected deployments on the baseline [E30]. |
| Halt: async helpers miss list changes during reads [E33] | Authorise a fix, wait for servicing and re-verify, or stay on the baseline [E30]. |
| Halt: SQL Server certificate pin enforcement [E26] | Verify configured database and cache pins match the server certificate and are readable. Correct stale pins without weakening validation; verify Windows deployments using managed connections separately. |
| Halt: Windows interactive Entra broker [E26] | Choose the authentication mode and verify sign-in on a representative Windows host under the deployed account and policies. |
| Unverified: SQL Server Entra database/cache sign-in (managed identity, default, service principal, password, integrated) after identity updates [E26] | Verify configured modes on representative Azure deployments pre-rollout. |
| Halt: Newtonsoft JSON input at the error limit [E27] | Accept the security fix, authorise a compatibility change outside this plan, or keep affected deployments on the baseline [E30]. |
| Halt: outbound failure logging changed [E27] | Accept the new logs, authorise a filter that also removes request-start and request-end records, or keep affected deployments on the baseline [E30]. |
| Halt: the original characterisation test needs a SQLite database [E11] | Decide whether to authorise moving it to the database-independent wrapper fixture. |
| Baseline option caveat: support has ended and a high-severity denial-of-service vulnerability remains unpatched [E30] | Weigh this risk before choosing any keep-on-baseline option. |
| Criterion 2 not met: new warning categories [E14] | Schedule a separate warning clean-up. |
| Criterion 3 not met: retained Npgsql pin [E8] | Evaluate the untested Npgsql 10 separately. |
| Halt: criterion 4 not met for copy-local plugin dependencies [E15] | Authorise a packaging change and recheck the five plugins, or leave criterion 4 not met. |
| Criteria 5 and 6 not met: home-page title [E18][E19] | Decide whether to accept the criteria as not met; no title change is in scope. |
| Provider comparison not identical [E17][E21] | Record the review-count difference as pre-existing; any future identical-count check needs a controlled dataset. |
| Halt: startup error text and the stored format of unset settings [E27] | Decide whether to proceed with both differences, authorise compatibility work and verify a settings save, or keep affected deployments on the baseline [E30]. |
| Unverified: third-party source contracts not exercised by bundled plugins [E16] | Build representative third-party plugins against the migrated host. |
| Unverified: metadata outside the compared signatures [E16] | Extend the metadata comparison to the omitted categories. |
| Unverified: upgrades of older databases, indexes, constraints, defaults and unexercised queries [E17] | Test a 4.80 upgrade; compare full schemas and representative queries on all three providers. |
| Unverified: four plugin integrations — Avalara, Azure Blob, Brevo and Google Authenticator [E18] | Exercise each integration with a sandbox account. |
| Halt: Facebook sign-in endpoint contract changed [E27] | Decide whether to proceed, authorise compatibility work, or defer affected rollout. Verify sign-in, token exchange and profile retrieval with a sandbox app before rollout. |
| Known API endpoints in third-party plugins using store cookies now return 401 or 403 rather than redirecting [E31] | Test how clients of affected plugins handle rejected requests before rollout. Bundled routes are unaffected. |
| Unverified: HarfBuzzSharp use on host and container [E18][E19] | Identify a workflow that uses HarfBuzzSharp and confirm the application loads it in both environments. |
| Unverified: MySQL Compose with native AIO [E19] | Retry unchanged MySQL Compose on a host with spare native AIO capacity. |
| Unverified: historical warning lines, restore assets and test commands [E3][E9][E13][E14] | Recover the original logs, assets and commands; later runs cannot verify them. |
| Fixed-test and verification stages not run separately [E3][E11] | Run each separately, keeping its commands and results. |
| 75 cases passed without exercising SQL Server, MySQL or PostgreSQL [E13] | Supply test connections and rerun them. |
| Original helper build output not retained [E5] | No replacement needed; the recorded revision reproduced the shipped helper. Retain future outputs and checksums. |
| Obsolete but working APIs [E20] | Plan migration with the warning clean-up. |
| Opportunity: linq2db 6.6 or later can remove the need to pin C# 13 [E8] | Evaluate separately. |
| Pruning helper can treat build paths as shell input and delete files outside plugin folders [E21] | Use trusted build paths; fix argument handling and confine deletion in separate hardening. |
| Publish can fail on plugin files its build prunes [E15][E21] | Republish into a fresh directory, check the plugin inventory; fix separately. |
| Logs can hold recovery links and attempted login emails; Debug and Trace logs can expose credentials and customer data [E29] | Never enable Debug or Trace logging in production; restrict log access and review retention separately. |
| 11 pre-existing input-handling vulnerabilities and 33 security-control weaknesses, including vendor-plantable stored script injection, full card data on the admin order page, and sessions that survive sign-out [E29] | Track in a separate security task; restrict vendor and admin access and enable lockout meanwhile. |
| 6 container, 8 package, 12 build/test, 7 database, 6 Compose/installer, 7 helper, 7 admin, 10 storefront and 3 documentation items predate this migration, including a distributed-cache race that reuses stale or failed results and a test-harness cache-key leak [E21] | Record only for this migration; track separate hardening, dependency, reliability, test-harness and documentation work. |
| 7 library defects predate this migration: card validator accepts non-ASCII decimal digits or bare separators; big-integer binding throws; nondeterministic simple-name assembly lookup; long subscriber emails silently truncated; equivalent Unicode names get different slugs; negative distributed cache time throws [E21] | Record only for this migration; fix in separate hardening and reliability work. |
| Pre-existing load defects: lost cart quantities, duplicate lines; abandoned exports keep running; geo database opens per lookup; mislabelled XML encoding; memory-heavy exports; uncapped home-page product list [E21] | Track reliability and performance fixes. |
| 26 pre-existing integration, mail, cache, scheduling and plugin defects; a Redis outage stops hosts using Redis synchronized-memory caching [E29] | Track separately from the platform upgrade; supervise hosts and restart them on exit. |
| Cart updates fail (404) for clients accepting only uncompressed responses [E21] | Test API and proxy clients that disable compression. |
| Amendments and reverted files: none [E24] | None needed. |
| Product description still names .NET 9 [E22] | Update separately. |
| External build and hosting prerequisites; no repository pipeline [E23] | Use SDK 10.0.100+ (builds, Kudu), ASP.NET Core 10 Hosting Bundle (IIS), Docker with BuildKit (images), and the .NET 9 SDK only for baseline reproduction. |

## Evidence Appendix

Raw evidence (logs, TRX files, publish and install directories, response bodies, probe projects) was written to an evidence directory `E` outside the repository; each entry below holds the claim, the decisive values and the source location. Rows and entries labelled "remediation run" were measured after R7 on commit `1008bcdec3501e8930777892bcce4898bd986110`, with raw output in a second evidence directory `X` outside the repository. Later commits change only this report, the project guide and test files, so those measurements apply to the delivered production code; they do not replace an R7 verdict source unless the entry says so. Rows and entries labelled "refine run" were measured on commit `8fe5820a3d7c7d83465a7a5ddf703e9c0fc28cf1`, after the edge-case tests a human review requested were added, with raw output in a third evidence directory `Y` outside the repository; later commits change only this report, the project guide and, in the refine review, test files; rows and entries labelled "refine review" record runs with those edits and cite their commands. The files in `Y` cannot be retrieved from the delivered repository, so a refine-run claim that rests only on them is historical and unverified. This covers every `Y` citation in E10, E11, E12, E13, E14, E24, E25 and E33; E11, E12, E13 and E25 also cite the paired-run record. Rows and entries labelled "paired-run record" were measured on commit `bca17731401448bddde9a1037d74c958c2dc0f04`, whose `src/` tree, test sources included, equals that of `8fe5820a3d7c7d83465a7a5ddf703e9c0fc28cf1`, with raw output in a fourth evidence directory `Z` outside the repository; E13 holds the decisive values, so they can be checked without `Z`. Rows and entries labelled "refine closing run" were measured on the commits each entry names, with raw output in a fifth evidence directory `V` outside the repository. Rows and entries labelled "fresh closing verification" record measurements from closing checks on fresh builds and installations of the delivered code after R7 and the remediation run; they sit beside, and never replace, the R7 or remediation-run values they update. Generated passwords, connection strings and cookies are redacted throughout. `BASE` is commit `641e9ab7a5cd85f715e3cb6c29ddb44c0b473c88` and is not a Git ref: runnable commands below assume `BASE=641e9ab7a5cd85f715e3cb6c29ddb44c0b473c88` is set in the shell and use `"$BASE"`. The delivered tree is `BASE` plus the commits of this migration, this report, the project guide and the edge-case tests.

### E1 Coverage matrix and verdicts

Claim: all 24 coverage items carry a verdict with evidence; 2 of the 7 success criteria are met as the prompt words them. Source: R7 and the entries cited per row; separately labelled remediation-run and fresh closing verification measurements supply the SC4 dependency check, the closing SC5, SC6 and B2 results, and the halts in E25–E27 and E32; the refine run, the paired-run record, the delivered-tree record and the final QA remediation record supply the edge-case results (E13), and the refine run the list-change halt (E33).

| Item | Verdict | Evidence |
| --- | --- | --- |
| SC1 Test equivalence | Met: R7's three 1,061-key runs keep every R1 outcome and skip reason; the characterisation test passes. The delivered-tree record's three matched 2,824-key target runs fail only 12 halt-reproducing edge-case keys (E3); 15 later keys pass on both runtimes (2,839 keys) | E13, E3 |
| SC2 Build: 2a zero errors; 2b no new warning categories | Not met: 2a met, 2b not met (five new categories) | E14 |
| SC3 Leftover references: 3a every match individually justified; 3b no 9.0.x framework or package reference | Not met: 3a met, because each exact-token match outside the report (3, all in the project guide) has its own justification and the report's own matches are counted by section; 3b not met (Npgsql 9.0.3) | E22, E8 |
| SC4 Publish | Not met (halt): all five copy-local plugins lack the required Pkcs runtime DLL in their publish folders. Shared-framework availability does not satisfy the physical dependency requirement. | E15 |
| SC5 End-to-end startup | Not met: the home-page title lacks the installed store's name. Installation, restart, plugin, admin, warnings and other page checks passed. | E18, E3 |
| SC6 Container | Not met: the home-page title lacks the installed store's name. Closing build, base provenance, library, install and runtime checks passed. | E19 |
| SC7 Package report equals the diff | Met | E7 |
| B1 Plugin API, routes, controller actions, view-model contracts | Not met at binary level: one enumerated signature changed (halt). Source evidence covers unchanged declarations and bundled-plugin use, not every third-party source contract. | E16 |
| B2 Database behaviour on SQL Server, MySQL, PostgreSQL | Not met: column shapes, plugin sets, page checks and selected catalog results match. Random ProductReview counts vary on BASE; pairs differ on all providers in R7, only MySQL and PostgreSQL in fresh closing verification. SQL Server certificate-pin halt; remainder unverified. | E17, E21, E26 |
| B3 Configuration files and their meaning (appsettings, web.config, InProcess hosting, GC settings) | Not met: certificate pins and Windows Entra sign-in change (E26); admin saves would change the persisted format of two unset settings (E27; code-traced, not exercised). Repository files are unchanged; both unset values keep their meaning. | E15, E24, E26, E27 |
| B4 Razor runtime compilation | Met | E18 |
| B5 Plugin output layout, pruning, discovery and loading | Not met for dependency completeness; layout, pruning and bundled-plugin loading verified. | E15, E18 |
| B6 Docker image behaviour | Unverified in full: entrypoint, port settings and checked libraries verified; SC6 not met. | E19 |
| K1 Observable behaviour unchanged | Not met: cache-miss page failures; sorting errors, cancellation, allocations and list-change checks; SQL pins and Windows Entra sign-in; JSON error limit; outbound failure logging; typed-setting errors and logs; Facebook OAuth endpoints; storefront CPU and latency. Other results: SC1 and B2. | E12, E13, E17, E25, E26, E27, E32, E33 |
| K2 No public signature, namespace or view-model change | Not met at binary level: one return type's defining assembly changed; C# declarations unchanged | E16 |
| K3 No new endpoints, functions or contracts | Met | E24 |
| K4 No new dependency, re-versioning only, one shared 10.0.x patch | Met | E7 |
| K5 Minimum forced source changes; no refactoring, formatting-only edits or new language features | Met | E6, E24 |
| K6 Upgrade scripts, migrations, localization and data files untouched; identity and plugin metadata unchanged | Not met for affected configurations: settings meaning changes for certificate pins and Windows Entra sign-in (E26); upgrade scripts, migrations, localization, data files, application identity and plugin metadata are unchanged. | E24, E26 |
| A1 All 27 plugins and the helper declare net9.0 explicitly | True | E4 |
| A2 No project uses an API removed in .NET 10 | True as posed; binding, binary, framework and package behaviour changes still reach the code. | E10, E16, E25, E26, E27, E33 |
| A3 Npgsql 10.x available and compatible; other third-party packages unchanged | Partly false: Npgsql 10.x is listed but untested. Two third-party packages changed (Azure.Identity, Microsoft.Data.SqlClient), plus one legacy System package (System.Linq.Async). | E7, E8 |
| A4 Helper output rebuildable from source | True; a clean build from the revision embedded in the helper reproduced the committed DLL byte for byte. The original build output was not retained. | E5 |
| A5 Plugins with supported version 4.90 keep loading | Partly false: bundled plugins load; .NET 9-compiled plugins calling the sorting helper fail | E16, E18 |

Constraint rows of the plan mapped to K items: observable behaviour → K1; public signatures and namespaces → K2; no new endpoints or contracts → K3; no new dependency and the one-patch check → K4; minimum forced changes and the files-changed rule → K5; untouched scripts, migrations and data, application identity and plugin metadata → K6. The settings-meaning part of the K6 constraint is not met for the certificate-pin and Windows sign-in cases recorded in B3.

### E2 Version set and toolchain

Claim: the version set re-derived before the run equals the planning values, and the table distinguishes measured stages from checks not run separately. Source: `E/r0-versionset.txt`, `E/r1-sdk.txt`, `E/r7-steps.txt`, `E/diag-*.host*.txt`, `E/cmp/*/result.json`, `E/sc6/run/result.json`.

| Value | Result | How derived |
| --- | --- | --- |
| Shared patch | 10.0.16 | Highest stable 10.0.x in the nuget.org flat-container index for all seven IDs (17 stable 10.0.x releases each); registration listed, not deprecated, no vulnerability record |
| Validation SDK | 10.0.405, bundling runtime 10.0.16 | 10.0 channel `releases.json`: release 10.0.16 (2026-12-08) lists SDKs 10.0.405 and 10.0.116; highest chosen |
| Derived minimum Azure.Identity | 1.17.1 | Dependency of Microsoft.Extensions.Caching.SqlServer 10.0.16 |
| Derived minimum Microsoft.Data.SqlClient | 6.1.7 | Same dependency list |

| Step | Tree | SDK (`dotnet --version`) | Process runtime |
| --- | --- | --- | --- |
| R1 baseline (3 test runs, Release build, publish) | Exported `BASE` tree | 9.0.321 | Testhost 9.0.23 |
| R2 characterisation test on .NET 9 | Exported tree plus the new test | 9.0.321 | Testhost 9.0.23 |
| R3 pre-fix target, R4 broken target | Separate trees derived from HEAD | 10.0.405 | Testhost 10.0.16 |
| R5 fixed-target test | Not run separately in the original sequence | — | — |
| R6 verification | Not run separately; see E3 | — | — |
| R7 final run (tests, build, publish) | Delivered checkout | 10.0.405 | Testhost 10.0.16 |
| R5 check (remediation run; after R7) | Fresh HEAD archive | 10.0.405 (`X/w/G3/r5-sdk.txt`) | Testhost 10.0.16 (`X/w/G3/tests/diag-r5.host.*.txt`) |
| Web hosts | Copies of each publish | — | Baseline Microsoft.NETCore.App and Microsoft.AspNetCore.App 9.0.23; target 10.0.16 (process memory maps) |
| Container | Built image (R7); fresh closing verification (C7), see E19 | SDK image `sdk:10.0-alpine`; fresh closing verification: 10.0.405 in `sdk:10.0-alpine@sha256:044eb0d119adb0b9f8a2a9ad039742d61aa70ff17a8e9d67648464250da0193e` | Microsoft.NETCore.App and Microsoft.AspNetCore.App 10.0.16; fresh closing verification: both 10.0.16 in `aspnet:10.0-alpine@sha256:9dd98219c969bce690111b002347724bbcb903c4604ec3bd09b452ed640b816a` |

### E3 Procedure deviations and plan decisions

Claim: these departures from the plan's run procedure and these plan-level conflict decisions shape the results. Source: the Source column of each row below.

| Item | Decision and reason | Source |
| --- | --- | --- |
| Baseline tree | R1 used the reported `git archive` export of `BASE` because the checkout already held the migration commits; R2 added only the characterisation test to that export. | `NET10_UPGRADE_REPORT.md:162` at `1008bcdec3` (reported export); E2 and E11 (tree and test states); original export command record and byte comparison unavailable to this pass. |
| R3 and R4 | Ran in separate trees derived from HEAD by reverting the listed fixes. | `NET10_UPGRADE_REPORT.md:163` at `1008bcdec3` (reported reversions); E2, E10 and E11 (tree and test states); original reconstruction commands unavailable to this pass. |
| R5 fixed-target test | Not run separately in the original sequence; the fixed target was measured in R7. The later single-test remediation run is recorded separately. | E2 (run stages); E11 (R7 test results and separate remediation command and result). |
| R6 verification | Not run separately; merged into R7. The scheduled three SC1 runs, SC1–SC6 verification, metadata comparison and binary probe, and provider comparison have R7 evidence only for the fixed target. | `NET10_UPGRADE_REPORT.md:164` at `1008bcdec3` (combined stages); E13–E19 and E22 (reported check results). |
| R7 final run | R7 alone decides SC1, so the missing separate R6 runs do not alter its verdict. There are no R6 provider measurements to reuse. | AAP §§0.8.4 and 0.8.10; E13 (R7 results; original test commands unavailable to this pass) and E17 (R7 provider measurements). |
| Provider comparison | Measured in R7 for all three providers; the SQL Server target installation is also the SC5 installation. The fresh closing verification used separate target SQL Server installations for SC5 and the SQL Server pair. | E17 (both runs); E18 (SC5); `NET10_UPGRADE_REPORT.md:165` at `1008bcdec3` (shared R7 installation); QA closing part 3 (separate installations). |
| Home-page title check | The plan requires the installed store name in the title. Neither runtime shows it there; configured titles and the page header are partial evidence only. SC5 and SC6 are not met. | AAP §§0.8.8–0.8.9; E17 (paired page results), E18 (host title) and E19 (container title). |
| Warning counting | The remediation run deduplicates only identical full lines and groups counts by code and project. The R7 normalized count is kept separately. | AAP §0.8.6; E14 (remediation recount and historical summary; original warning logs unavailable to this pass). |
| Warnings versus SC2b (plan decision D1) | Warnings kept visible; SC2b reported literally as not met. | AAP §0.4 (D1); E14 (new warning categories and SC2b verdict). |
| Npgsql versus SC3b | Npgsql 9.0.3 kept under the third-party rule; SC3b reported literally as not met. | AAP §0.6.1; `src/Libraries/Nop.Data/Nop.Data.csproj:20`; E8 (kept pin) and E22 (SC3b audit). |
| Plugin project references | The prompt says all 27 plugins reference the web project; the repository has 13 referencing it, 13 the web framework and 1 the services library; the repository governs and no reference changed. | AAP §0.2.1 (reference split); `src/Plugins/Nop.Plugin.ExchangeRate.EcbExchange/Nop.Plugin.ExchangeRate.EcbExchange.csproj:36` (services reference); E24 (no reference changes). |
| Scope rule versus AAP | Where the AAP fixes exact bytes of the sorting-helper line, the AAP governs over the scope rule's error-handling preservation; the resulting difference is recorded as a halt. | AAP §§0.5.1 and 0.10.1 (forced line and allow-list); E12 (observed error-handling change). |
| Rule 1 performance preservation versus AAP | Rule 1 requires preserved performance. The closed allow-list excludes the runtime switch and code remedy, so the AAP governs: record the regression as a halt and apply neither remedy. | Rule 1 MUST 1 and 7; AAP §§0.10.1–0.10.2; E32. |
| Rule 2 and the prompt's per-item listings | The body names packages, gives counts and states each finding once. Per-item paths, lines and outputs belong in the tagged appendix. This satisfies both Rule 2 and the prompt's listing requirement. | AAP §0.9.2 (Conflict); E7 (package changes), E22 (leftover references) and E24 (change ledger). |
| Edge-case tests versus the single added test | A human review asked for more edge-case tests. That request governs over the plan's one added test and its rule against tests for unfixed differences: 677 test methods and test-only helpers were added inside the test project. | Human refine directive D1 against AAP §§0.2.1, 0.5.1, 0.8.5 and 0.10.1; E13, E24. |
| Changed set and test-source allow-list | The directive governs over the closed changed set and the test-source allow-list: 8 new and 25 changed test files join the changed set. Production, project, configuration, migration and plugin metadata files stay unchanged. | Directive D1 against AAP §§0.1.1, 0.2.2, 0.8.4 and 0.10.1; E24. |
| SC1 key set | The directive governs over the exact key-set clause: the key set is the R1 keys, `CanOrderByDescendingAwait` and the edge-case keys, every key unique with its arguments. | Directive D1 against AAP §§0.8.3 (row 1) and 0.8.4; E13. |
| SC1 gate: original keys and test source | Every R1 key keeps its R1 outcome and skip reason; `CanOrderByDescendingAwait` passes; no original test is removed or changed, no assertion line is removed or changed, and no `[Ignore]`, `[Explicit]`, `Assert.Ignore` or `Assert.Inconclusive` is added. | Directive D1; AAP §0.8.4 (acceptance and test-source integrity); E13. |
| SC1 gate: edge-case keys | Each edge-case key passes on both runtimes or is a deterministic paired halt reproduction (Edge-case classification rows). | Directive D1; AAP §0.10.2; E13. |
| SC1 and the halt reproductions | The halt reproductions (Edge-case classification: results) fail on .NET 10 by design, so each full-suite target run exits 1 and is not a green run. SC1 judges original-key equivalence under the conditions above, not the full-suite exit code. | E12, E13, E25, E33. |
| Rule 1 and requested tests | The directive governs over Rule 1's ban on unrequested tests and its three scope categories: edge-case test files carry their own ledger category. Rule 1's other obligations, including no production change and recording defects without fixing them, still hold. | Directive D1 against Rule 1 MUST NOT and VALIDATION; E24. |
| Edge-case classification: runs | Each new key runs in paired runs on .NET 9 (`BASE` with the refine's test files) and .NET 10 (`HEAD`); a key failing on either side is repeated to three runs per runtime. No key is skipped or ignored. | Directive D1; AAP §§0.8.4 and 0.10.2. |
| Edge-case classification: pass and halt | Passing on both: kept. Passing 3 of 3 on .NET 9 and failing 3 of 3 on .NET 10 the same way: a halt reproduction, kept unchanged with its baseline assertion and tied to a halt record. | Directive D1; AAP §0.10.2 (no test edited, skipped or ignored); E12, E25, E33. |
| Edge-case classification: defects and flaky keys | Failing on both: a pre-existing defect, removed and recorded in E21 and Open Items, never fixed in production code. Varying between runs: made deterministic, or removed and recorded. | Directive D1; AAP §0.8.4 (discrepancy diagnosis); Rule 1 MUST 6. |
| Edge-case classification: results | 12 halt reproductions; no defect or flaky key among those measured (E13). A later defect key was removed and recorded as Admin 7; the refine's code review and QA found nine more, in E21 (Build and test 9–12; Libraries 1–5). | E12, E13, E21, E25, E33. |
| Edge-case classification: culture-scope review | Its added keys include one halt reproduction (E27); seven added keys failed on both runtimes and were removed, recorded as Libraries 6 and 7. | Directive D1; AAP §0.10.2; Rule 1 MUST 6; E13, E21, E27. |

### E4 Platform edits

Claim: every platform identifier moved, with no .NET 9 framework declaration left. Source: `git diff "$BASE"`; selector `git grep -l -E "<TargetFramework>net9\.0</TargetFramework>" -- '*.csproj' '*.props' '*.proj' '*.targets'`.

| Item | Before | After | Location |
| --- | --- | --- | --- |
| Shared target framework | net9.0 | net10.0 | `src/Directory.Build.props:3` |
| 27 plugin projects | net9.0 | net10.0 | Line 4 of each project; line 3 in Shipping.UPS |
| 24 plugin-authoring templates | net9.0 | net10.0 | Line 10 of each `Notes.txt`; trailing spaces kept |
| Helper project and build file | net9.0 | net10.0 | `src/Build/src/ClearPluginAssemblies/ClearPluginAssemblies.csproj:5`, `src/Build/ClearPluginAssemblies.proj:4` |
| Helper runtime configuration | net9.0, 9.0.0 | net10.0, 10.0.0 | `src/Build/ClearPluginAssemblies.runtimeconfig.json:3,6`; three-key shape kept |
| SDK pin | 9.0.100 | 10.0.100 | `global.json:3`; `rollForward` and `allowPrerelease` unchanged |
| Build and runtime images | `sdk:9.0-alpine`, `aspnet:9.0-alpine` | `sdk:10.0-alpine`, `aspnet:10.0-alpine` | `Dockerfile:2,36` |

Assumption A1: the selector returned 30 files at `BASE`; after the migration it returns 0, and the same selector with net10.0 returns 30.

### E5 Helper rebuild proof

Claim: the committed helper is reproduced byte-for-byte by a .NET 10 Debug build of its unchanged source at the recorded source revision. Source: `src/Build/ClearPluginAssemblies.dll`, metadata readout `X/w/G7/metadata.log`, revision check `X/w/G7/origin-check.log`, rebuild and digest records `X/helper/build-a26ab924.log`, `X/helper/sha-a26ab924.txt`, `X/w/G7/build-a26ab924d4.log` and `X/w/G7/compare-a26ab924d4.txt`.

| Property | Original (`BASE`) | Committed |
| --- | --- | --- |
| Target framework attribute | .NETCoreApp,Version=v9.0 | .NETCoreApp,Version=v10.0 |
| CodeView PDB path | Absolute Windows path ending `obj\Debug\net9.0\ClearPluginAssemblies.pdb` | `./obj/Debug/net10.0/ClearPluginAssemblies.pdb` (relative) |
| Module version ID | `e1fbc2d5-f725-4b51-83b8-201fbc147485` | `d73f698b-4b84-42e0-b2aa-60015e8e6f7a` (differs) |
| Referenced runtime assemblies | System.Runtime, System.Collections, System.Linq 9.0.0.0 | Same names at 10.0.0.0 |
| Size; SHA-256 | 8,704 bytes; `a73bd126…cb09a` | 8,192 bytes; `443072aa…13bcd` |

The DLL's `AssemblyInformationalVersionAttribute` is `1.0.0+a26ab924d4df99b55b9fa2275669492deb69c9a5`. That commit is an ancestor of the delivered revision; it pins SDK 10.0.100 in `global.json` and the helper project targets `net10.0`. In the remediation run, the following command ran from a clean checkout of that commit on SDK 10.0.405, exiting 0 with 0 warnings and 0 errors:

```bash
DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 CI=true MSBUILDDISABLENODEREUSE=1 \
  dotnet build src/Build/src/ClearPluginAssemblies/ClearPluginAssemblies.csproj -c Debug \
  "-p:PathMap=$PWD/src/Build/src/ClearPluginAssemblies=." -nodeReuse:false
```

| DLL | SHA-256 |
| --- | --- |
| Committed `src/Build/ClearPluginAssemblies.dll` | `443072aa751c2b30d9f31b0feeca1274f4a5d362b369b5d3015e66fcd8e13bcd` |
| Rebuilt `src/Build/src/ClearPluginAssemblies/bin/Debug/net10.0/ClearPluginAssemblies.dll` | `443072aa751c2b30d9f31b0feeca1274f4a5d362b369b5d3015e66fcd8e13bcd` |

`cmp` found no differences. The originally copied build output was not retained; the clean rebuild from the embedded revision reproduces the committed bytes.

A separate remediation rebuild from the delivered revision `1008bcdec3501e8930777892bcce4898bd986110` used the same command and SDK, exiting 0 with 0 warnings and 0 errors. Both DLLs are 8,192 bytes. The later revision embeds a different commit ID even though the tracked helper build inputs are unchanged. `cmp -l` against the committed DLL found exactly 148 different bytes (`X/w/G7/build-1008bcdec3.log`, `X/w/G7/cmp-1008bcdec3.txt`, `X/w/G7/fields-1008bcdec3.txt`).

| Field | Differing byte positions (1-based) | Count |
| --- | --- | --- |
| COFF `TimeDateStamp` (deterministic PE hash) | 137–140 | 4 |
| Module version ID | 4481–4496 | 16 |
| Managed `AssemblyInformationalVersion` commit ID | 5291–5294, 5296–5318, 5320–5330 | 38 |
| CodeView debug entry timestamp | 5353–5356 | 4 |
| CodeView RSDS GUID | 5437–5452 | 16 |
| PDB SHA-256 checksum | 5510–5541 | 32 |
| Win32 `ProductVersion` commit ID (UTF-16LE) | Every second byte from 6545 through 6623, excluding 6553 and 6601 | 38 |

The CodeView age and relative PDB path are unchanged. All 148 changed bytes belong to version or build identity metadata. The earlier 148-byte comparison file is unavailable and its rebuild revision was not recorded, so this measured comparison supersedes the earlier classification.

The R1 and R7 records show 28 successful `NopClear` executions per solution build (host plus 27 plugins), no MSB3073 and exit code 0. The paired remediation Release builds independently show the same: 28 completed `Exec` tasks and no MSB3073 per build (`X/out-t9/build-detailed.log`, `X/out-t10/build-detailed.log`, `X/out-t9/steps.txt`, `X/out-t10/steps.txt`). Task success and physical pruning are separate checks (E15).

### E6 Byte fidelity

Claim: in the original run (historical), every text file of the 65-file edit manifest equalled its `BASE` bytes with only the allow-listed entries applied; the refine's test-file changes are inserted lines only, with encoding unchanged. Source, original-run check: `E/d4-pre.txt`, `E/d4-post.txt`, `E/eol-check.txt`; script applying each manifest entry to a pristine export of `BASE` and comparing with `cmp` semantics. It predates the edge-case tests and does not cover them.

| Original-run check (historical) | Result |
| --- | --- |
| Edited text files compared byte for byte | 65 of 65 identical to `BASE` plus manifest; 0 mismatched; 0 changed files outside the manifest |
| Line-ending class (index and working tree), byte-order mark, final newline | Unchanged in all 66 changed files, including the binary helper |
| `git ls-files --eol` | 31 files `i/lf w/crlf attr/text eol=crlf`, 8 `i/crlf w/crlf`, 26 `i/lf w/lf`, 1 binary; each file's classes equal its classes at `BASE` |
| Whitespace-only or rename-only diffs | None: every hunk changes a token or inserts an allow-listed line |

Source, refine byte check (refine closing run, committed blobs, anchor `6220929426caee28ce3b5dc841a7f395dc2e053c` against `bf848812111ef7c96bf0d0abede71acd347ce459`, the test tree the delivered-tree record measured (E13); `HEAD` below stands for that commit): a script run from the repository root with these commands per file, and two negative controls (`V/remeasure/e6-bytecheck.py`, output `V/remeasure/e6-bytecheck.txt`; numstat `V/remeasure/e6-numstat.txt`).

```sh
git diff --name-status 6220929426 HEAD; git diff --numstat 6220929426 HEAD -- src/Tests
git diff -U0 6220929426 HEAD -- "$f"     # every hunk header must read -N,0 (insertion only)
git cat-file blob HEAD:"$f"              # delete the inserted lines, then compare byte for byte with:
git cat-file blob 6220929426:"$f"        # also BOM, CRLF and bare-LF counts, last byte
GIT_INDEX_FILE="$tmp" git read-tree "$rev"; GIT_INDEX_FILE="$tmp" git ls-files --eol -- "$f"
git archive "$rev" -- "$f"               # line endings of the exported (checkout) bytes
```

| Refine byte check (refine closing run) | Files | Result |
| --- | ---: | --- |
| Updated test fixtures: inserted lines only | 25 | 7,350 lines added, 0 removed; every hunk is an insertion; deleting the inserted lines reproduces the anchor blob byte for byte in 25 of 25. Exceptions: none |
| Updated test fixtures: BOM and line endings | 25 | BOM in all 25 at both commits; LF only, 0 CRLF, in the blobs and exports of both commits; `git ls-files --eol` `i/lf attr/text=auto` at both commits |
| Updated test fixtures: final newline | 25 | Unchanged: absent in 23 at both commits; present in 2 (`RedisSynchronizedMemoryCacheTests`, `CountryModelFactoryTests`) at both commits |
| Added test fixtures (no prior bytes; state at `HEAD`) | 8 | 4,057 lines; each has a BOM, LF only (0 CRLF), no final newline and `i/lf attr/text=auto` |
| Documents: this report and the project guide | 2 | Edits authorised by human refine directive D1 (E24), outside the byte check; no BOM, LF only and a final newline at both commits |
| Negative controls | 2 | A token-changed file (`SqLiteNopDataProvider.cs`, `BASE` to `HEAD`) fails the insertion check; a one-byte change to an anchor blob fails the byte comparison |

With `HEAD` the commit `524cb53572`, the same commands read 303 added and 1 removed lines for `MemoryCacheManagerTests.cs` (25 updated files: 7,351 and 1; all 33: 11,408 and 1) and a first hunk of `-1 +1,3`, because commit `13d546a0a2` put an inserted line before the anchor's byte-order-mark-bearing first line; deleting the inserted lines still reproduces the anchor blob byte for byte, with byte-order mark, line endings and final newline unchanged. The final QA remediation (refine closing run on the working tree over `524cb53572`; `git diff --numstat 6220929426 -- src/Tests` in `V/final-qa/tests/numstat-worktree.txt`, and `V/final-qa/tests/e6-check.py` with output `V/final-qa/tests/e6-check.txt`) adds 12 lines to `EncryptionServiceTests.cs` and 18 to `SeoExtensionsTests.cs`, which read 211 and 0, and 176 and 0, against the anchor; the delivered test files then read 7,381 and 1 for the 25 updated files and 11,438 and 1 for all 33. Each of their hunks is an insertion (`-62,0`; `-1,0` and `-66,0`); deleting the inserted lines reproduces the anchor blob byte for byte; both keep the byte-order mark, LF only (0 CRLF), no final newline and `i/lf w/lf attr/text=auto`; the one-byte negative control fails the comparison.

### E7 Package changes (SC7)

Claim: exactly ten `PackageReference` versions changed, each pairing a removed and an added line for the same package in the same project; none was added or removed. Source: `git diff --cached "$BASE" -U0 -- '*.csproj'`, paired per file by `Include` (`E/sc7-pre.txt`, `E/sc7-post.txt`).

| Project | Package | Old | New | Reason |
| --- | --- | --- | --- | --- |
| Nop.Core | Azure.Identity | 1.16.0 | 1.17.1 | Forced: restore fails with NU1605 against Microsoft.Extensions.Caching.SqlServer 10.0.16 |
| Nop.Core | Microsoft.AspNetCore.Mvc.NewtonsoftJson | 9.0.9 | 10.0.16 | Shared Microsoft and System patch |
| Nop.Core | Microsoft.AspNetCore.Mvc.Razor.RuntimeCompilation | 9.0.9 | 10.0.16 | Shared Microsoft and System patch |
| Nop.Core | Microsoft.Extensions.Caching.SqlServer | 9.0.9 | 10.0.16 | Shared Microsoft and System patch |
| Nop.Core | Microsoft.Extensions.Caching.StackExchangeRedis | 9.0.9 | 10.0.16 | Shared Microsoft and System patch |
| Nop.Core | System.Linq.Async | 6.0.3 | 7.0.0 | Forced: CS0433, the async ordered-sequence type is defined twice; 7.0.0 is the first release with a net10.0 asset |
| Nop.Data | Microsoft.Data.SqlClient | 6.1.1 | 6.1.7 | Forced: NU1605, same cause as Azure.Identity; still satisfies PdfRpt.Core's minimum |
| Nop.Data | System.Configuration.ConfigurationManager | 9.0.9 | 10.0.16 | Shared Microsoft and System patch |
| Nop.Plugin.ExternalAuth.Facebook | Microsoft.AspNetCore.Authentication.Facebook | 9.0.9 | 10.0.16 | Shared Microsoft and System patch |
| Nop.Tests | Microsoft.Data.Sqlite | 9.0.9 | 10.0.16 | Shared Microsoft and System patch |

The 48 direct declarations (Nop.Core 11, Nop.Data 8, Nop.Services 12, Nop.Web.Framework 6, Nop.Tests 6, five plugins one each) are unchanged in number. The one-patch command `git grep -n -E 'Include="(Microsoft|System)\.[^"]*" Version="10\.' -- '*.csproj'` returns exactly seven lines, all 10.0.16. No version was adopted by the lowest-version search, because no package failed a check.

### E8 Kept packages and decisions

Claim: the packages that needed a decision keep their versions for the stated reasons. Source: `src/Libraries/Nop.Data/Nop.Data.csproj:17,20,22`, `src/Tests/Nop.Tests/Nop.Tests.csproj:15`, restore and build logs `E/r7-build.log`, test results E13.

| Package | Version | Decision |
| --- | --- | --- |
| Npgsql | 9.0.3 | Kept: net8.0 assets resolve for net10.0; build and suite pass. PostgreSQL matched except for the random product-review count (E17). 10.0.x releases are listed but were not restored or tested. SC3b not met. |
| linq2db | 5.4.1 | Kept: with C# 13 it restores, builds and passes. Opportunity: 6.6.0 adds translation of the C# 14 binding, which would allow removing the C# 13 setting (not done) |
| System.Net.NameResolution | 4.3.0 | Kept: the framework already supplies it on both runtimes. The .NET 10 SDK now reports NU1510; not a failure. |
| FluentAssertions | 7.2.0 | Kept below 8.0.0, which changed licence |
| System.IO.FileSystem.AccessControl 5.0.0, System.ServiceModel.Http 8.1.2 | Unchanged | Legacy-pinned; no restore or build failure |
| 28 other third-party and 4 other test packages | Unchanged | No failure on net10.0 |

### E9 Restore-graph comparison

Claim: the tuple inventory comes from fresh remediation restores of `BASE` (SDK 9.0.321) and the delivered snapshot (SDK 10.0.405). The original R1 and R7 asset copies are unavailable to this pass, so their tuple-level comparison cannot be verified. Only the aggregate totals (3 added, 27 re-versioned, 123 removed) agree with the reported R1-to-R7 figures. Source: `python3 X/w/G2a/compare_assets.py X/out-t9/assets X/out-t10/assets` (output `X/w/G2a/restore-graph.txt`), comparing the `libraries` entries of `project.assets.json` for Nop.Web and all 27 plugins. Transitive versions get no manifest edit.

| Change | Reported R1 → R7 | Remediation run | Project occurrences (remediation) |
| --- | --- | --- | --- |
| Added | 3 | 3 version tuples (3 package IDs) | 84 |
| Re-versioned | 27 | 27 version tuples (27 package IDs) | 722 |
| Removed | 123 | 123 version tuples (122 package IDs) | 2,283 |

Each row below groups one package ID and old/new version pair across the affected projects. The remediation run found 123 removal tuples: 80 in all 28 projects, 19 in Nop.Web only, 23 in Brevo only and 1 in Avalara only. Brevo and Avalara dropped different versions of `System.Net.Http`, so there are 122 distinct package IDs in the removal rows. `project` entries are unchanged and excluded. “All 28” means Nop.Web plus all 27 plugins; “all 27 plugins” excludes Nop.Web. `—` means the package is absent on that side in the named projects.

**Added (remediation run)**

| Package | BASE version | Target version | Projects |
| --- | --- | --- | --- |
| Microsoft.Identity.Client.Broker | — | 4.84.2 | all 28 |
| Microsoft.Identity.Client.NativeInterop | — | 0.20.6 | all 28 |
| System.Interactive.Async | — | 7.0.0 | all 28 |

**Re-versioned (remediation run)**

| Package | BASE version | Target version | Projects |
| --- | --- | --- | --- |
| Azure.Core | 1.47.3 | 1.50.0 | all 28 |
| Azure.Identity | 1.16.0 | 1.17.1 | all 28 |
| Microsoft.AspNetCore.Authentication.Facebook | 9.0.9 | 10.0.16 | Nop.Plugin.ExternalAuth.Facebook |
| Microsoft.AspNetCore.JsonPatch | 9.0.9 | 10.0.16 | all 28 |
| Microsoft.AspNetCore.Mvc.NewtonsoftJson | 9.0.9 | 10.0.16 | all 28 |
| Microsoft.AspNetCore.Mvc.Razor.RuntimeCompilation | 9.0.9 | 10.0.16 | all 28 |
| Microsoft.Data.SqlClient | 6.1.1 | 6.1.7 | all 28 |
| Microsoft.Data.SqlClient.SNI.runtime | 6.0.2 | 6.0.3 | all 28 |
| Microsoft.Extensions.Caching.Abstractions | 9.0.9 | 10.0.16 | all 27 plugins |
| Microsoft.Extensions.Caching.Memory | 9.0.4 | 9.0.11 | all 27 plugins |
| Microsoft.Extensions.Caching.SqlServer | 9.0.9 | 10.0.16 | all 28 |
| Microsoft.Extensions.Caching.StackExchangeRedis | 9.0.9 | 10.0.16 | all 28 |
| Microsoft.Extensions.DependencyInjection.Abstractions | 9.0.9 | 10.0.16 | all 27 plugins |
| Microsoft.Extensions.DependencyModel | 9.0.9 | 10.0.16 | all 28 |
| Microsoft.Extensions.Logging.Abstractions | 9.0.9 | 10.0.16 | all 27 plugins |
| Microsoft.Extensions.Options | 9.0.9 | 10.0.16 | all 27 plugins |
| Microsoft.Extensions.Primitives | 9.0.9 | 10.0.16 | all 27 plugins |
| Microsoft.Identity.Client | 4.76.0 | 4.84.2 | all 28 |
| Microsoft.Identity.Client.Extensions.Msal | 4.76.0 | 4.78.0 | all 28 |
| Microsoft.IdentityModel.Abstractions | 7.7.1 | 8.14.0 | all 28 |
| Microsoft.NETCore.Platforms | 5.0.0 | 3.1.0 | all 28 |
| System.ClientModel | 1.6.1 | 1.8.0 | all 28 |
| System.Configuration.ConfigurationManager | 9.0.9 | 10.0.16 | all 28 |
| System.Diagnostics.EventLog | 9.0.9 | 10.0.16 | all 27 plugins |
| System.Linq.Async | 6.0.3 | 7.0.0 | all 28 |
| System.Security.Cryptography.Pkcs | 9.0.4 | 9.0.21 | all 28 |
| System.Security.Cryptography.ProtectedData | 9.0.9 | 10.0.16 | all 28 |

**Removed (remediation run)**

| Package | BASE version | Target version | Projects |
| --- | --- | --- | --- |
| Microsoft.Bcl.Cryptography | 9.0.4 | — | all 28 |
| Microsoft.CSharp | 4.7.0 | — | all 28 |
| Microsoft.Extensions.Caching.Abstractions | 9.0.9 | — | Nop.Web |
| Microsoft.Extensions.Caching.Memory | 9.0.4 | — | Nop.Web |
| Microsoft.Extensions.Configuration | 3.1.0 | — | Nop.Web |
| Microsoft.Extensions.Configuration.Abstractions | 9.0.2 | — | Nop.Web |
| Microsoft.Extensions.Configuration.FileExtensions | 3.1.0 | — | Nop.Web |
| Microsoft.Extensions.Configuration.Json | 3.1.0 | — | Nop.Web |
| Microsoft.Extensions.DependencyInjection | 9.0.3 | — | Nop.Web |
| Microsoft.Extensions.DependencyInjection.Abstractions | 9.0.9 | — | Nop.Web |
| Microsoft.Extensions.FileProviders.Abstractions | 3.1.0 | — | Nop.Web |
| Microsoft.Extensions.FileProviders.Physical | 3.1.0 | — | Nop.Web |
| Microsoft.Extensions.FileSystemGlobbing | 3.1.0 | — | Nop.Web |
| Microsoft.Extensions.Http | 5.0.0 | — | Nop.Web |
| Microsoft.Extensions.Logging | 9.0.2 | — | Nop.Web |
| Microsoft.Extensions.Logging.Abstractions | 9.0.9 | — | Nop.Web |
| Microsoft.Extensions.ObjectPool | 8.0.10 | — | Nop.Web |
| Microsoft.Extensions.Options | 9.0.9 | — | Nop.Web |
| Microsoft.Extensions.Primitives | 9.0.9 | — | Nop.Web |
| Microsoft.NETCore.Targets | 1.1.0 | — | all 28 |
| Microsoft.Win32.Primitives | 4.0.1 | — | Nop.Plugin.Misc.Brevo |
| runtime.debian.8-x64.runtime.native.System.Security.Cryptography.OpenSsl | 4.3.2 | — | all 28 |
| runtime.fedora.23-x64.runtime.native.System.Security.Cryptography.OpenSsl | 4.3.2 | — | all 28 |
| runtime.fedora.24-x64.runtime.native.System.Security.Cryptography.OpenSsl | 4.3.2 | — | all 28 |
| runtime.native.System | 4.3.0 | — | all 28 |
| runtime.native.System.IO.Compression | 4.1.0 | — | Nop.Plugin.Misc.Brevo |
| runtime.native.System.Net.Http | 4.3.0 | — | all 28 |
| runtime.native.System.Security.Cryptography | 4.0.0 | — | Nop.Plugin.Misc.Brevo |
| runtime.native.System.Security.Cryptography.Apple | 4.3.0 | — | all 28 |
| runtime.native.System.Security.Cryptography.OpenSsl | 4.3.2 | — | all 28 |
| runtime.opensuse.13.2-x64.runtime.native.System.Security.Cryptography.OpenSsl | 4.3.2 | — | all 28 |
| runtime.opensuse.42.1-x64.runtime.native.System.Security.Cryptography.OpenSsl | 4.3.2 | — | all 28 |
| runtime.osx.10.10-x64.runtime.native.System.Security.Cryptography.Apple | 4.3.0 | — | all 28 |
| runtime.osx.10.10-x64.runtime.native.System.Security.Cryptography.OpenSsl | 4.3.2 | — | all 28 |
| runtime.rhel.7-x64.runtime.native.System.Security.Cryptography.OpenSsl | 4.3.2 | — | all 28 |
| runtime.ubuntu.14.04-x64.runtime.native.System.Security.Cryptography.OpenSsl | 4.3.2 | — | all 28 |
| runtime.ubuntu.16.04-x64.runtime.native.System.Security.Cryptography.OpenSsl | 4.3.2 | — | all 28 |
| runtime.ubuntu.16.10-x64.runtime.native.System.Security.Cryptography.OpenSsl | 4.3.2 | — | all 28 |
| System.AppContext | 4.1.0 | — | Nop.Plugin.Misc.Brevo |
| System.Buffers | 4.0.0 | — | Nop.Plugin.Misc.Brevo |
| System.Collections | 4.3.0 | — | all 28 |
| System.Collections.Concurrent | 4.3.0 | — | all 28 |
| System.Collections.Immutable | 5.0.0 | — | all 28 |
| System.Collections.NonGeneric | 4.3.0 | — | all 28 |
| System.Collections.Specialized | 4.3.0 | — | all 28 |
| System.ComponentModel | 4.3.0 | — | all 28 |
| System.ComponentModel.Primitives | 4.3.0 | — | all 28 |
| System.ComponentModel.TypeConverter | 4.3.0 | — | all 28 |
| System.Console | 4.0.0 | — | Nop.Plugin.Misc.Brevo |
| System.Data.Common | 4.3.0 | — | all 28 |
| System.Diagnostics.Debug | 4.3.0 | — | all 28 |
| System.Diagnostics.DiagnosticSource | 8.0.1 | — | all 28 |
| System.Diagnostics.EventLog | 9.0.9 | — | Nop.Web |
| System.Diagnostics.Tools | 4.3.0 | — | all 28 |
| System.Diagnostics.Tracing | 4.3.0 | — | all 28 |
| System.Formats.Asn1 | 8.0.1 | — | all 28 |
| System.Globalization | 4.3.0 | — | all 28 |
| System.Globalization.Calendars | 4.3.0 | — | all 28 |
| System.Globalization.Extensions | 4.3.0 | — | all 28 |
| System.IO | 4.3.0 | — | all 28 |
| System.IO.Compression | 4.1.0 | — | Nop.Plugin.Misc.Brevo |
| System.IO.Compression.ZipFile | 4.0.1 | — | Nop.Plugin.Misc.Brevo |
| System.IO.FileSystem | 4.3.0 | — | all 28 |
| System.IO.FileSystem.Primitives | 4.3.0 | — | all 28 |
| System.IO.Pipelines | 5.0.1 | — | all 28 |
| System.Linq | 4.3.0 | — | all 28 |
| System.Linq.Expressions | 4.1.0 | — | Nop.Plugin.Misc.Brevo |
| System.Memory | 4.5.4 | — | all 28 |
| System.Net.Http | 4.1.0 | — | Nop.Plugin.Misc.Brevo |
| System.Net.Http | 4.3.2 | — | Nop.Plugin.Tax.Avalara |
| System.Net.NameResolution | 4.3.0 | — | all 28 |
| System.Net.Primitives | 4.3.0 | — | all 28 |
| System.Net.Requests | 4.0.11 | — | Nop.Plugin.Misc.Brevo |
| System.Net.Sockets | 4.1.0 | — | Nop.Plugin.Misc.Brevo |
| System.Net.WebHeaderCollection | 4.0.1 | — | Nop.Plugin.Misc.Brevo |
| System.ObjectModel | 4.0.12 | — | Nop.Plugin.Misc.Brevo |
| System.Private.DataContractSerialization | 4.1.1 | — | Nop.Plugin.Misc.Brevo |
| System.Reflection | 4.3.0 | — | all 28 |
| System.Reflection.Emit | 4.0.1 | — | Nop.Plugin.Misc.Brevo |
| System.Reflection.Emit.ILGeneration | 4.0.1 | — | Nop.Plugin.Misc.Brevo |
| System.Reflection.Emit.Lightweight | 4.0.1 | — | Nop.Plugin.Misc.Brevo |
| System.Reflection.Extensions | 4.3.0 | — | all 28 |
| System.Reflection.Metadata | 5.0.0 | — | all 28 |
| System.Reflection.Primitives | 4.3.0 | — | all 28 |
| System.Reflection.TypeExtensions | 4.3.0 | — | all 28 |
| System.Resources.ResourceManager | 4.3.0 | — | all 28 |
| System.Runtime | 4.3.0 | — | all 28 |
| System.Runtime.CompilerServices.Unsafe | 5.0.0 | — | all 28 |
| System.Runtime.Extensions | 4.3.0 | — | all 28 |
| System.Runtime.Handles | 4.3.0 | — | all 28 |
| System.Runtime.InteropServices | 4.3.0 | — | all 28 |
| System.Runtime.InteropServices.RuntimeInformation | 4.0.0 | — | Nop.Plugin.Misc.Brevo |
| System.Runtime.Numerics | 4.3.0 | — | all 28 |
| System.Runtime.Serialization.Primitives | 4.1.1 | — | Nop.Plugin.Misc.Brevo |
| System.Runtime.Serialization.Xml | 4.1.1 | — | Nop.Plugin.Misc.Brevo |
| System.Security.AccessControl | 5.0.0 | — | all 28 |
| System.Security.Claims | 4.3.0 | — | all 28 |
| System.Security.Cryptography.Algorithms | 4.3.0 | — | all 28 |
| System.Security.Cryptography.Cng | 4.3.0 | — | all 28 |
| System.Security.Cryptography.Csp | 4.3.0 | — | all 28 |
| System.Security.Cryptography.Encoding | 4.3.0 | — | all 28 |
| System.Security.Cryptography.OpenSsl | 4.3.0 | — | all 28 |
| System.Security.Cryptography.Primitives | 4.3.0 | — | all 28 |
| System.Security.Cryptography.X509Certificates | 4.3.2 | — | all 28 |
| System.Security.Cryptography.Xml | 8.0.2 | — | Nop.Web |
| System.Security.Principal | 4.3.0 | — | all 28 |
| System.Security.Principal.Windows | 5.0.0 | — | all 28 |
| System.Text.Encoding | 4.3.0 | — | all 28 |
| System.Text.Encoding.CodePages | 4.7.0 | — | all 28 |
| System.Text.Encoding.Extensions | 4.3.0 | — | all 28 |
| System.Text.Json | 9.0.5 | — | all 28 |
| System.Text.RegularExpressions | 4.3.0 | — | all 28 |
| System.Threading | 4.3.0 | — | all 28 |
| System.Threading.Tasks | 4.3.0 | — | all 28 |
| System.Threading.Tasks.Extensions | 4.5.4 | — | all 28 |
| System.Threading.Timer | 4.0.1 | — | Nop.Plugin.Misc.Brevo |
| System.ValueTuple | 4.5.0 | — | all 28 |
| System.Xml.ReaderWriter | 4.3.0 | — | all 28 |
| System.Xml.XDocument | 4.3.0 | — | all 28 |
| System.Xml.XmlDocument | 4.3.0 | — | all 28 |
| System.Xml.XmlSerializer | 4.0.11 | — | Nop.Plugin.Misc.Brevo |
| System.Xml.XPath | 4.3.0 | — | all 28 |
| System.Xml.XPath.XDocument | 4.3.0 | — | all 28 |

**Standalone restore diagnostics (remediation run)**

`dotnet restore src/NopCommerce.sln -nodeReuse:false -v:n` exited 0 on `BASE` (SDK 9.0.321, `X/out-t9/restore.log`, `X/out-t9/steps.txt`) and 0 on the delivered snapshot `1008bcdec3501e8930777892bcce4898bd986110` (SDK 10.0.405, `X/out-t10/restore.log`, `X/out-t10/steps.txt`). Counts are distinct full diagnostic lines / total log occurrences (`X/w/G2a/restore-diagnostics.txt`); `—` means no project named.

| Code | BASE distinct / total | BASE project | Target distinct / total | Target project |
| --- | --- | --- | --- | --- |
| NU1605 | 0 / 0 | — | 0 / 0 | — |
| NU1202 | 0 / 0 | — | 0 / 0 | — |
| NU1701 | 0 / 0 | — | 0 / 0 | — |
| NU1102 | 0 / 0 | — | 0 / 0 | — |
| NU1510 | 0 / 0 | — | 2 / 2 | `Nop.Data.csproj` |

The target log reports one NU1510 warning for the existing `System.Net.NameResolution` reference (E8). Lines 273 and 331 contain the warning and its summary repeat; the prefixes differ, so they count as two full lines.

### E10 Forced code changes and pinned tests

Claim: the allow-listed changes address the binding, query-translation and SQLite literal failures observed in the staged tests. Those results do not establish unchanged sorting behaviour or binary compatibility (E12, E16, E25). Source: `E/tests/r1-*.trx`, `E/tests/r3.trx`, `E/r3-failed.txt`; fixes at `src/Directory.Build.props:7-8`, `src/Libraries/Nop.Data/Extensions/AsyncIEnumerableExtensions.cs:198-199`, `src/Libraries/Nop.Services/Directory/CountryService.cs:92-93`, `src/Libraries/Nop.Services/Directory/StateProvinceService.cs:125-126`, `src/Tests/Nop.Tests/SqLiteNopDataProvider.cs:220-221,311-312`.

R3 (target framework, SDK and packages without the fixes): 1,061 cases, 1,018 passed, 35 failed, 8 not executed. Every failing case except the new test passed in all three R1 runs.

| Class | Tests | Failing cases (R1 passed, R3 failed) |
| --- | --- | --- |
| F1 | 14 | AddressTests.CanValidateAddressAsync; AddressModelFactoryTests.PrepareAddressModelShouldFillAvailableCountriesAndAvailableStates; CheckoutModelFactoryTests.CanPrepareBillingAddressModel; CheckoutModelFactoryTests.CanPrepareOnePageCheckoutModel; CheckoutModelFactoryTests.CanPrepareShippingAddressModel; CountryModelFactoryTests.CanGetStatesByCountryIdWithSelectState; CountryModelFactoryTests.CanGetStatesByCountryIdWithoutSelectState; CountryModelFactoryTests.CanGetStatesByInvalidCountryIdWithSelectState; CountryModelFactoryTests.CanGetStatesByInvalidCountryIdWithoutSelectState; CountryModelFactoryTests.CanGetStatesByValidCountryId; CustomerModelFactoryTests.CanPrepareCustomerInfoModel; CustomerModelFactoryTests.CanPrepareRegisterModel; ShoppingCartModelFactoryTests.CanPrepareEstimateShippingModel; AddressValidatorTests.ShouldHaveErrorWhenStateIdIsNullOrZeroAnd |
| F2 | 18 | AddressServiceTests.CanFormatAddressAsync; ExportManagerTests.CanExportCustomersToXlsx; LocalizationServiceTests.AddOrUpdateLocaleResourceShouldApdateAllResorcesIfLangIdIsNull; LocalizationServiceTests.AddOrUpdateLocaleResourceShouldIgnoreKeyCase; LocalizationServiceTests.AddOrUpdateLocaleResourceShouldNotIgnoreValueCase; LocalizationServiceTests.AddOrUpdateLocaleResourceShouldSkipAlreadyExistsResources; LocalizationServiceTests.CanAddOrUpdateLocaleResource; LocalizationServiceTests.CanDeleteLocaleResources; LocalizationServiceTests.DeleteLocaleResourcesShuoldIgnoreCase; OrderTotalCalculationServiceTests.CanGetShoppingCartSubtotalDiscountExcludingAndIncludingTax; OrderTotalCalculationServiceTests.CanGetShoppingCartSubtotalDiscountExcludingTax; OrderTotalCalculationServiceTests.CanGetShoppingCartSubtotalDiscountIncludingTax; OrderTotalCalculationServiceTests.CanGetShoppingCartTotalDiscount; OrderTotalCalculationServiceTests.CanGetShoppingCartTotalWithShippingRequired; OrderTotalCalculationServiceTests.CanGetShoppingCartTotalWithoutShippingRequired; CheckoutModelFactoryTests.CanPreparePaymentMethodModel; CheckoutModelFactoryTests.PreparePaymentMethodModelShouldDependOnSettings; ShoppingCartModelFactoryTests.CanPrepareOrderTotalsModel |
| F3 | 2 | NopDataProviderTests.CanGetTableIdentAsync(Unknown); NopDataProviderTests.CanSetTableIdent(Unknown) |

F1: `MissingMethodException` (13) or an `AggregateException` wrapping it (1) for `System.Linq.AsyncEnumerableDeprecated.ThenByAwait`; the two directory services now bind the framework `ThenBy`, which clears these 14 failures, but that call fails at runtime when the localized name resolves asynchronously, as on a cold cache (halt, E25). F2: linq2db "`op_Implicit(...).Contains(...)` cannot be converted to SQL" in `LocalizationService`, `ProductService` and `VendorService` queries; fixed by `<LangVersion>13.0</LangVersion>`. F3: `no such column: "GdprConsent" - should this be a string literal in single-quotes?`; fixed in the test-only provider. The 35th failure is the new characterisation test (E11).

**API scan Q1 (AAP §0.7.2; remediation run).** From the repository root, `git grep -n -P '\b(OrderBy|OrderByDescending|ThenBy|ThenByDescending)Await(WithCancellation)?\b' "$BASE" -- 'src/*.cs' 'src/*.cshtml'` returned 6 lines (`X/w/G4a/q1-base.txt`); the same command without `"$BASE"`, over the delivered tree, returned 4 (`X/w/G4a/q1-tree.txt`). Both exited 0.

| Line | `BASE` | Delivered tree |
| --- | --- | --- |
| `src/Libraries/Nop.Data/Extensions/AsyncIEnumerableExtensions.cs:195`, wrapper declaration | Hit | Hit, retained unchanged |
| `AsyncIEnumerableExtensions.cs:198`, package call inside the wrapper | Hit | No hit: line 199 calls the framework `OrderByDescending` |
| `src/Libraries/Nop.Services/Directory/CountryService.cs:92`, package `ThenByAwait` | Hit | No hit: the framework `ThenBy` at line 93 (halt, E25) |
| `src/Libraries/Nop.Services/Directory/StateProvinceService.cs:125`, package `ThenByAwait` | Hit | No hit: the framework `ThenBy` at line 126 (halt, E25) |
| `src/Presentation/Nop.Web/Areas/Admin/Factories/ProductModelFactory.cs:1769`, wrapper call | Hit | Hit, retained unchanged |
| `src/Presentation/Nop.Web/Controllers/ShoppingCartController.cs:1247`, wrapper call | Hit | Hit, retained unchanged |
| `src/Tests/Nop.Tests/Nop.Data.Tests/EntityRepositoryTests.cs:311`, wrapper call in `CanOrderByDescendingAwait` | No hit: the test is new | Hit: the allow-listed characterisation test (E11) |
| `src/Tests/Nop.Tests/Nop.Data.Tests/AsyncIEnumerableExtensionsOrderingTests.cs:11,37,48,58,68,78,88,98,99,126,138,152`, wrapper calls in the edge-case fixture | No hit: the fixture is new | Hit (refine run): 12 lines of the authorised edge-case tests (E3, E11, E12) |

The literal result is 6 → 4: three retained production hits plus the allow-listed test hit, and no call into the package's ordering methods remains. The plan's Q1 disposition retains only the three production lines, an expected 6 → 3. This is recorded as a literal gate discrepancy (AAP §0.10.2), not reconciled by an edit: the test is unchanged, and no hit needs a further change.

Refine run: the same two commands returned 6 lines in 5 files at `BASE` and 16 lines in 5 files on the delivered tree (`Y/q1-base.txt`, `Y/q1-tree.txt`), both exiting 0; the refine closing run reproduced both counts and the table's lines (`V/remeasure/q1-base.txt`, `V/remeasure/q1-tree.txt`). The literal result is now 6 → 16: the four hits above, unchanged, plus the 12 edge-case test lines in the table. The production hits are unchanged.

**API scan Q7 (AAP §0.7.2; refine closing run).** The Q7 pattern of AAP §0.7.2, run the same way, returned 417 lines in 129 files at `BASE` (`V/remeasure/q7-base.txt`), as planned, and 483 lines in 131 files on the delivered tree, identical to `bf84881211` (`V/remeasure/q7-tree.txt`); both exited 0. With line numbers ignored, 66 lines are new and none is gone (`V/remeasure/q7-new.txt`, `V/remeasure/q7-gone.txt`): 7 in `src/Tests/Nop.Tests/Nop.Data.Tests/AsyncIEnumerableExtensionsOrderingTests.cs` and 59 in `src/Tests/Nop.Tests/Nop.Data.Tests/AsyncIEnumerableExtensionsTests.cs`, the two new edge-case fixtures; commit `bc013dd876` added 2 of the 59. Four hits in `src/Tests/Nop.Tests/Nop.Web.Tests/Public/Factories/CountryModelFactoryTests.cs` moved from lines 45, 57, 68 and 79 to 51, 63, 74 and 85 because edge cases were inserted above them. No production hit changed.

### E11 Characterisation test

Claim: `CanOrderByDescendingAwait` in `src/Tests/Nop.Tests/Nop.Data.Tests/EntityRepositoryTests.cs:305-315` distinguishes the broken and fixed wrapper. Source: `E/tests/r2.trx`, `r3.trx`, `r4.trx`, `r7-*.trx`.

| Step | State | Outcome |
| --- | --- | --- |
| R2 | .NET 9 SDK, `BASE` plus the test | Passed (fixture 37 of 37) |
| R3 | Target without any fix | Failed: `MissingMethodException` for `AsyncEnumerableDeprecated.OrderByDescendingAwait` |
| R4 | Target with every fix except the wrapper line | Failed with the same exception; all 1,060 R1 cases kept their R1 outcomes |
| R5 | Fixed target | Not run separately in the original sequence (E3). |
| R6 | Verification | Not run separately; see E3 for the checks recorded only in R7. |
| R7 | Delivered checkout | Passed in each of `E/tests/r7-1.trx`, `E/tests/r7-2.trx` and `E/tests/r7-3.trx`. |
| R5 check (remediation run; after R7) | Fresh `git archive HEAD` tree of the delivered snapshot; SDK 10.0.405 and testhost 10.0.16 (E2) | Exit 0; only `CanOrderByDescendingAwait` ran: 1 passed, 0 failed (`X/w/G3/tests/r5-rem.trx`, `X/w/G3/r5-console.log`). |
| Refine run, paired-run record | Archive of the delivered commit with the edge-case tests, SDK 10.0.405 and testhost 10.0.16; `BASE` with the same test files, SDK 9.0.321 and testhost 9.0.23 (the E13 paired-run record) | Passed in each of `Z/tests/target-1.trx`, `target-2.trx` and `target-3.trx`, and `Z/tests/base-1.trx`, `base-2.trx` and `base-3.trx`. The historical refine run reported passes in `Y/tests/refine-{1,2,3}.trx` and `Y/btests/base-paired-1.trx` (unverified). |

The R5 remediation run used this invocation from the archive root (`X/w/G3/r5-command.txt`):

```sh
dotnet test src/Tests/Nop.Tests -nodeReuse:false \
  --filter "FullyQualifiedName~Nop.Tests.Nop.Data.Tests.EntityRepositoryTests.CanOrderByDescendingAwait" \
  --logger "trx;LogFileName=r5-rem.trx" --logger "console;verbosity=normal" \
  --results-directory X/w/G3/tests --diag X/w/G3/tests/diag-r5.txt
```

**Halt: the characterisation test is not database-independent (AAP 0.8.5, 0.10.2).** Even when filtered to this test alone, its in-memory body runs inside `EntityRepositoryTests : BaseNopTest` (`src/Tests/Nop.Tests/Nop.Data.Tests/EntityRepositoryTests.cs:13,305-315`). The base static constructor selects the provider and calls `Init()`, which creates, initializes and seeds the SQLite database (`src/Tests/Nop.Tests/BaseNopTest.cs:108-127,161-163,567-571`; `src/Tests/Nop.Tests/TestDataProviderManager.cs:23-28`). Per-test teardown reads and updates Product 2, clears the cache and restores the provider selection (`EntityRepositoryTests.cs:25-41`). A setup failure can stop the test before it exercises the wrapper. The remediation console and testhost diagnostic confirm the isolated run, but do not log database setup or teardown; the lifecycle is established by the cited source.

The requirement that the test need no database is unmet. No fix was attempted because only the specified test insertion is allow-listed; filtering the test does not bypass the fixture. Decide whether to authorize moving it to a database-independent fixture or class, or accept the SQLite dependency with the requirement still unmet. The recorded SC1 run outcomes are unchanged.

Refine run: the edge-case tests added two database-independent fixtures for the wrappers, `src/Tests/Nop.Tests/Nop.Data.Tests/AsyncIEnumerableExtensionsOrderingTests.cs` and `AsyncIEnumerableExtensionsTests.cs`. Neither has a base class, and the test project defines no assembly- or namespace-level setup fixture, so their cases create no database. `CanOrderByDescendingAwait` itself still runs inside `EntityRepositoryTests` (lines 305–315 unchanged), so this halt stands; one of those fixtures is the move target.

**Compiled binding (remediation run).** A `System.Reflection.Metadata` reader (`X/w/G3/memberref/Program.cs`, `X/w/G3/memberref.log`) inspected `X/out-t10/testbin/Nop.Tests.dll`, the Debug assembly from the full-suite remediation run (E13). `CanOrderByDescendingAwait` (`0x0600056f`) identifies `<CanOrderByDescendingAwait>d__13` as its async state machine; `MoveNext` (`0x06000d44`) issues one call to the wrapper at `IL_0072`.

| Metadata | Token | Decoded value |
| --- | --- | --- |
| MethodSpec | `0x2b0008be` | `<int,int>` instantiation of the MemberRef |
| MemberRef | `0x0a000e99` | `OrderByDescendingAwait` |
| Declaring TypeRef | `0x0100048e` | `System.Linq.AsyncIEnumerableExtensions` |
| Resolution-scope AssemblyRef | `0x23000007` | `Nop.Data, Version=4.90.0.0` |

**Mutation coverage gap.** The identity-key assertion detects the observed binding failure but cannot show that the wrapper uses the key. On `{ 2, 3, 1 }`, both the delivered wrapper and a selector-ignoring natural descending sort produced `3,2,1`. With a negated key, the wrapper produced `1,2,3` and the mutant still produced `3,2,1` (remediation run: `X/w/G3/mutation/Program.cs`, `X/w/G3/mutation.log`). The prescribed test is unchanged; a supplemental case with a key that changes the order would need authorization.

Refine run: the authorised edge-case tests close this gap. `AsyncIEnumerableExtensionsOrderingTests.CanOrderByDescendingAwaitByKeyThatChangesOrder` (`src/Tests/Nop.Tests/Nop.Data.Tests/AsyncIEnumerableExtensionsOrderingTests.cs:33-40`) sorts `{ 2, 3, 1 }` descending by a negated key and expects `1,2,3`, which the selector-ignoring mutant does not produce. It passed in all three target runs and all three `BASE` runs of the E13 paired-run record (`Z/tests/target-{1,2,3}.trx`, `Z/tests/base-{1,2,3}.trx`); the historical refine run reported passes in `Y/tests/refine-{1,2,3}.trx` and `Y/btests/base-paired-1.trx` (unverified).

### E12 Async sorting contracts (halt)

Claim: the framework sort restores binding but changes null-key handling and pre-cancellation in the wrapper, and increases allocations when the wrapper or directory sorts are materialised. Source: `src/Libraries/Nop.Data/Extensions/AsyncIEnumerableExtensions.cs:195-200`; original null-key probe `E/probe/nullkey.txt` (R1 and R7 assemblies); remediation run `X/w/G4b/base.log`, `X/w/G4b/target.log` and `X/w/G4b/Program.cs`. From `X/w/G4b/`, run `bash run-probe.sh base` and `bash run-probe.sh target`. Both exited 0, using copies of the Release assemblies from `X/out-t9/rel/Nop.Data.dll` and `X/out-t10/rel/Nop.Data.dll` with SDKs 9.0.321 and 10.0.405 and System.Linq.Async 6.0.3 and 7.0.0, respectively.

| Input | .NET 9.0.23 | .NET 10.0.16 |
| --- | --- | --- |
| Three items, null key selector | `ArgumentNullException` at the call | No exception at the call; `NullReferenceException` on enumeration |
| Empty list, null key selector | `ArgumentNullException` at the call | No exception at the call or on enumeration |

Ix.NET [checks the caller's selector](https://github.com/dotnet/reactive/blob/ixnet-v6.0.3/Ix.NET/Source/System.Linq.Async/System/Linq/Operators/OrderedAsyncEnumerable.cs#L448-L456) when creating the sort. On the target, the framework checks the non-null adapter lambda, which dereferences the caller's selector only if an item reaches it. Both web callers and the test supply a non-null lambda.

| Already-cancelled token, source `[2,3,1]` | BASE 9.0.23 | Target 10.0.16 |
| --- | --- | --- |
| `OrderByDescendingAwait` via `GetAsyncEnumerator(token)` | `OperationCanceledException`; 0 key calls | `3,2,1`; 3 key calls |
| `OrderByDescendingAwait` via `WithCancellation(token)` | `OperationCanceledException`; 0 key calls | `3,2,1`; 3 key calls |
| `OrderByDescendingAwait` via `ToListAsync(token)` | `OperationCanceledException`; 0 key calls | `3,2,1`; 3 key calls |
| Controls: `SelectAwait` and `WhereAwait`, all three paths | `OperationCanceledException`; 0 callback calls each | `OperationCanceledException`; 0 callback calls each |

Ix.NET [AsyncIterator](https://github.com/dotnet/reactive/blob/ixnet-v6.0.3/Ix.NET/Source/System.Linq.Async/System/Linq/AsyncIterator.cs#L31-L39) checks the token at enumeration. The framework's [sort iterator](https://github.com/dotnet/runtime/blob/v10.0.16/src/libraries/System.Linq.AsyncEnumerable/src/System/Linq/OrderBy.cs#L235-L265) passes the token through but does not check it; its [converted source](https://github.com/dotnet/runtime/blob/v10.0.16/src/libraries/System.Linq.AsyncEnumerable/src/System/Linq/ToAsyncEnumerable.cs#L23-L68) does not observe it and the wrapper ignores it in the key adapter. Neither web caller passes a token; the change reaches plugin callers that recompile and pass one (precompiled callers have the separate E16 break).

Allocation probe: median allocated bytes measured with `GC.GetAllocatedBytesForCurrentThread()` over five runs after five warm-ups per size and path. Identical prebuilt inputs and synchronously completing keys kept all measured work on that thread. Both probes checked the sorted outputs. The directory chain used `OrderBy(DisplayOrder)` and an async secondary name key, through Ix.NET `ThenByAwait` or framework `ThenBy`; it did not model suspended lookups (E25). No latency was measured.

| Items | Wrapper + `ToListAsync`, BASE bytes | Wrapper + `ToListAsync`, target bytes | Directory chain + `ToListAsync`, BASE bytes | Directory chain + `ToListAsync`, target bytes |
| ---: | ---: | ---: | ---: | ---: |
| 1,000 | 16,488 | 29,448 | 32,664 | 57,888 |
| 10,000 | 160,488 | 383,400 | 320,664 | 765,600 |
| 100,000 | 1,600,488 | 3,298,552 | 3,200,664 | 6,595,760 |

Ix.NET [`ToListAsync`](https://github.com/dotnet/reactive/blob/ixnet-v6.0.3/Ix.NET/Source/System.Linq.Async/System/Linq/Operators/ToList.cs#L22-L30) calls the sorter's [specialised materialiser](https://github.com/dotnet/reactive/blob/ixnet-v6.0.3/Ix.NET/Source/System.Linq.Async/System/Linq/Operators/OrderedAsyncEnumerable.cs#L146-L166), which fills a pre-sized result from the sort map. The framework sorter buffers via [`ToArrayAsync`](https://github.com/dotnet/runtime/blob/v10.0.16/src/libraries/System.Linq.AsyncEnumerable/src/System/Linq/ToArrayAsync.cs#L27-L42), growing a list and copying it into an array, then [`ToListAsync`](https://github.com/dotnet/runtime/blob/v10.0.16/src/libraries/System.Linq.AsyncEnumerable/src/System/Linq/ToListAsync.cs#L27-L36) grows another list. The extra allocation and copying are linear in the sequence length.

| Consumer | Scope of allocation impact | Location |
| --- | --- | --- |
| Admin product-tag grid | Sorts all matching tags before paging | `src/Presentation/Nop.Web/Areas/Admin/Factories/ProductModelFactory.cs:1763-1770` |
| Cart update | Sorts items whose quantities changed | `src/Presentation/Nop.Web/Controllers/ShoppingCartController.cs:1239-1252` |
| Country list (`GetAllCountriesAsync`) | Sorts by display order and localised name | `src/Libraries/Nop.Services/Directory/CountryService.cs:65-94` |
| State and province list (`GetStateProvincesByCountryIdAsync`) | Sorts by display order and localised name | `src/Libraries/Nop.Services/Directory/StateProvinceService.cs:108-127` |

| Unmet invariant | Change needed if authorised |
| --- | --- |
| Reject a missing key selector immediately, even on empty input | Check the original selector for null before creating the sort |
| Honour pre-cancellation before source or key work | Check the token before enumerating or computing keys; keep the public selector delegate unchanged |
| Preserve allocation characteristics for the wrapper and directory sorts | Restore allocation-equivalent materialisation; compare both versions on the same large tag population before accepting the remedy |

**Reproducing tests (paired-run record).** Five edge-case tests in `src/Tests/Nop.Tests/Nop.Data.Tests/AsyncIEnumerableExtensionsOrderingTests.cs` assert the baseline contract. Each failed in all three target runs and passed in all three `BASE` runs of the E13 paired-run record (`Z/tests/target-{1,2,3}.trx`, `Z/tests/base-{1,2,3}.trx`); the historical refine run reported the same (`Y/tests/refine-{1,2,3}.trx`; `Y/btests/base-paired-1.trx`, `base-hfix-2.trx`, `base-hfix-3.trx`; unverified). The numeric argument is the source length.

| Test key | Target 10.0.16 message | `BASE` 9.0.23 |
| --- | --- | --- |
| `OrderByDescendingAwaitShouldHonourCancelledTokenPassedThroughWithCancellation` | "Expected a <System.OperationCanceledException> to be thrown, but no exception was thrown." | Passed 3 of 3 |
| `OrderByDescendingAwaitShouldHonourCancelledTokenPassedToGetAsyncEnumerator` | Same message | Passed 3 of 3 |
| `OrderByDescendingAwaitShouldHonourCancelledTokenPassedToToListAsync` | Same message | Passed 3 of 3 |
| `OrderByDescendingAwaitShouldRejectNullKeySelectorAtCall(0)` | "Expected System.ArgumentNullException, but no exception was thrown." | Passed 3 of 3 |
| `OrderByDescendingAwaitShouldRejectNullKeySelectorAtCall(3)` | Same message | Passed 3 of 3 |

They reproduce the null-key and pre-cancellation rows above. No test measures allocations; that invariant rests on the probe.

Disposition (AAP §0.10.2): the old package cannot be retained because it fails to compile (E8); the pinned package's old ordering methods fail at runtime (E10, E11). No documented runtime switch was identified. No source workarounds were tried: the plan fixes the sorting lines' exact bytes (§0.5.1) and excludes guards, caller changes and alternative materialisation (§0.10.1). The behaviour and performance preservation invariant is not met; the recorded suite outcomes do not change. Decide whether to authorise the compatibility work, proceed with these gaps still unmet, or keep affected deployments on the baseline runtime (E30).

### E13 Test equivalence (SC1)

Claim: the three final target runs reproduce the baseline outcome of every case and add only the passing new test. With the delivered edge-case tests, the delivered-tree record's three target runs add 1,763 edge-case keys and keep every earlier key's outcome and skip reason; every edge-case key passes in all three paired `BASE` runs, and the 12 that fail in all three target runs reproduce halts E12, E25, E27 and E33. The final QA remediation adds 15 keys, 1,778 edge-case keys in all, each passing in three target and three paired `BASE` fixture runs (final QA remediation record below). Superseded by the delivered-tree record, the paired-run record measured 1,788 edge-case keys on `bca1773140`: one run, `target-3`, hit the pre-existing intermittent failure of E21 Build and test (9 of 12), whose mechanism reproduces on `BASE`, so the target run was repeated once under the plan's diagnosis rule; the matched runs `target-1`, `target-2` and `target-4` kept every earlier key's outcome and skip reason, and the 11 keys failing in all four target runs reproduced halts E12, E25 and E33. The refine review's changes to eight culture-scope fixtures add 16 keys, one failing only on the target (E27); seven further added keys failed on both sides and were removed (E21 Libraries 6 and 7). Their rows below give their runs; the delivered-tree record reconciles 1,788 + 16 − 41 = 1,763 by commit. Source: `E/tests/r1-{1,2,3}.trx`, `E/tests/r7-{1,2,3}.trx`; delivered-tree record `V/remeasure/tests/T-{1,2,3}.trx`, `V/remeasure/tests/BH-{1,2,3}.trx`, `V/remeasure/tests/P-1.trx`, `V/remeasure/summary.txt`, `V/remeasure/checks.txt` and `V/remeasure/commits/deltas.txt`; final QA remediation record `V/final-qa/tests/{T,BH}-{1,2,3}.trx`, `V/final-qa/tests/summary.txt` and `V/final-qa/tests/discovery-T0-vs-T.diff`; superseded paired-run record `Z/tests/target-{1,2,3,4}.trx`, `Z/tests/base-{1,2,3}.trx`, `Z/tests/prerefine-1.trx`, `Z/compare.txt` and `Z/compare-matched.txt`; historical refine run (unverified) `Y/tests/refine-{1,2,3}.trx`, `Y/rtests/prerefine-1.trx`, `Y/btests/base-paired-1.trx`, `Y/btests/base-hfix-{2,3}.trx`; key = `TestMethod/@className` plus `UnitTestResult/@testName` (arguments included).

Prescribed-invocation compliance for R1 and R7: unverified. The historical record names three TRX results per stage and testhost diagnostics (`E/diag-*.host*.txt`, E2), but the original command records are unavailable to this pass. The filenames do not establish the command or its arguments.

The full-suite remediation run used this exact invocation from the archived repository root (`X/out-t10/test-cmd.txt`, with evidence paths shown relative to `X`):

```sh
dotnet test src/Tests/Nop.Tests -nodeReuse:false --logger "trx;LogFileName=t10-1.trx" --logger "console;verbosity=normal" --results-directory X/tests --diag X/tests/diag-t10-1.txt
```

The invocation adds `-nodeReuse:false` to the prescribed test command and uses remediation-specific evidence names. Exit 0 (`X/out-t10/steps.txt`); `X/tests/t10-1.trx` records 1,061 cases, 1,053 passed (including the characterisation test), 8 not executed and 0 failed. `X/tests/diag-t10-1.host.*.txt` records testhost runtime `Microsoft.NETCore.App/10.0.16`. This run provides corroboration only; it does not replace R7 as the SC1 verdict source.

Historical refine run (unverified: it rests only on files in `Y`). Its three target runs, n = 1, 2 and 3, ran on commit `8fe5820a3d7c7d83465a7a5ddf703e9c0fc28cf1` after a Release solution build with 0 errors and 54 warnings (`Y/build.log`, `Y/warnings.log`; E14). Its record gives the test command in this schematic form:

```sh
dotnet test src/Tests/Nop.Tests -nodeReuse:false --logger "trx;LogFileName=refine-$n.trx" --logger "console;verbosity=normal" --results-directory Y/tests --diag Y/tests/diag-$n.txt
```

The block is schematic, not the literal invocation: run from the repository root, its relative `Y/` paths resolve inside the checkout. The pre-refine and `BASE` runs used other result names and directories (`Y/rtests/prerefine-1.trx`, `Y/btests/base-paired-1.trx`, `Y/btests/base-hfix-{2,3}.trx`), and two of the `BASE` runs used a filter on four fixtures; those arguments were not recorded. Each target run exited 1 because of the 11 failing edge-case keys (`Y/test-exits.txt`); `Y/tests/diag-*.host.*.txt` records testhost `Microsoft.NETCore.App/10.0.16`. One complete run used `git archive 6220929426caee28ce3b5dc841a7f395dc2e053c` (the tree before the edge-case tests; SDK 10.0.405, exit 0, `Y/rtests/prerefine-1.trx`). One complete run used `git archive "$BASE"` with the 33 changed test files copied in (SDK 9.0.321, testhost 9.0.23, exit 0, `Y/btests/base-paired-1.trx`). Two more runs there covered only the four fixtures with failing target keys, `AsyncIEnumerableExtensionsOrderingTests`, `AsyncIEnumerableExtensionsTests`, `CountryServiceTests` and `StateProvinceServiceTests` (`Y/btests/base-hfix-{2,3}.trx`), so no other fixture has a second or third `BASE` result in this run. `Y/compare.py` compared the keys (`Y/compare.txt`). The paired-run record below re-measures these claims from retrievable commits.

| Check | Result |
| --- | --- |
| Key integrity | 1,060 unique keys per R1 run and 1,061 per R7 run; no result without a definition; parameterized cases keep their arguments |
| Baseline stability | The three R1 runs agree on keys, outcomes and skip reasons: 1,052 passed, 8 not executed, 0 failed |
| Target runs | Each R7 run: 1,061 keys = R1 keys plus `EntityRepositoryTests::CanOrderByDescendingAwait`; 0 outcome or skip-reason differences; 1,053 passed, 8 not executed, 0 failed |
| Skip reasons | 4 "OneTimeSetUp: Expensive concurrency test, enable manually." and 4 "OneTimeSetUp: Not a test, used for profiling." (`ConcurrentTrieTests`), identical in every R1 and R7 run; the historical refine run reported the same in its four complete runs (unverified) |
| Discrepancies | None in R1 or R7; the planning-only `CheckoutModelFactoryTests` failures did not recur. Separate paired verification reproduced an intermittent `LockerTests.Distributed_CanCancelAsync` failure on `BASE`; it is recorded as pre-existing in E21. |
| Network-dependent cases | `TaxServiceTests.CanCheckVatNumber`, 4 cases, passed in every R1 and R7 run; the historical refine run reported passes in its three target runs and one complete `BASE` run (unverified) |
| Early-returning provider rows | R7 and each delivered-tree run: 75 passed (`NopDataProviderTests` 48, `EntityRepositoryTests` 27). Historical refine run (unverified): 150. Their bodies return early, so they do not exercise SQL Server, MySQL or PostgreSQL; the shared SQLite setup and teardown still run. |
| Test-source integrity against `BASE` | Removed lines: the two SQLite literals and the Microsoft.Data.Sqlite version only; no removed test attribute; no added `[Ignore]`, `[Explicit]`, `Assert.Ignore` or `Assert.Inconclusive`; no assertion line changed |
| Refine-run key integrity (historical, unverified) | 2,849 unique keys in each target run and in the complete `BASE` run; identical key sets; no result without a definition |
| Refine-run target runs (historical, unverified) | Each: 2,830 passed, 11 failed, 8 not executed; every key has the same outcome in all three runs |
| Refine-run comparison with R7 keys (historical, unverified) | All 1,061 keys of the tree before the edge-case tests (1,053 passed, 8 not executed there) keep their outcome and skip reason in each target run; `CanOrderByDescendingAwait` passed in each |
| Refine-run paired `BASE` (historical, unverified) | Complete run: 2,849 keys, 2,841 passed, 8 not executed, 0 failed; every edge-case key passed. Two runs of the four fixtures with failing target keys only: the 11 failing target keys passed in both |
| Edge-case outcomes (historical, unverified) | 1,788 new keys in 33 fixtures: 1,777 pass in every target run; 11 fail in every target run (E12 5, E25 5, E33 1). None fails on both sides or varies between runs |
| Refine-run intermittents | Historical refine run, complete runs only (three target, one `BASE`; unverified): `LockerTests.Distributed_CanCancelAsync` and `DistributedCacheManagerTests.SholdThrowsExceptionButNotCacheIt` passed in each. Paired-run record: one failure (below). Pre-existing: E21 Build and test (8 of 12), (9 of 12) |
| Refine-run (`8fe5820a3d`) test-source integrity against `6220929426` | 33 test files, 10,831 added lines, 0 removed (`git diff --numstat`); no added `[Ignore]`, `[Explicit]`, `Assert.Ignore` or `Assert.Inconclusive`; no existing test or assertion line changed. Byte, byte-order-mark, line-ending and final-newline results: E6 Refine byte check |
| Refine review remediation of `RedisSynchronizedMemoryCacheTests` (`git diff --numstat`; fixture-filtered `dotnet test`) | 274 added and 0 removed lines against `6220929426`, so no pre-refine line changed; 203 added and 91 removed against `8fe5820a3d`, all edge-case code; same 14 keys; 16 of 16 passed in three target and three paired `BASE` runs |
| Refine review: nondeterministic key removed | `EncryptionServiceTests.CreateSaltKeyReturnsDifferentValueOnEachCall` (sizes 5, 16, 64) asserted two random salts differ; draws can collide, so it was removed without a production change. Final QA remediation: `CreateSaltKeyOfAtLeastSixteenBytesReturnsDistinctNonZeroSalts` (16, 32, 64 bytes; false failure below 2^-127 per key) fails an all-zero salt generator |
| Refine review remediation of `TypeFinderTests` (`git diff --numstat`; fixture-filtered `dotnet test`) | 129 added and 0 removed lines against `6220929426`; 21 added and 14 removed against `8fe5820a3d`; 11 test doubles made private, two assertions strengthened; same 15 keys; 15 of 15 passed in three target and two paired `BASE` runs |
| Refine review remediation of the culture-scope fixtures (`git diff --numstat`) | Eight files: `CommonHelperTests`, `GenericListTypeConverterTests`, `ShippingOptionListTypeConverterTests`, `ShippingOptionTypeConverterTests`, `SettingServiceTests`, `LocalizationServiceTests`, `InvariantNumberModelBinderTests`, `CreditCardValidatorTests`; 2,581 added and 0 removed lines against `6220929426`; 205 added and 161 removed against `8fe5820a3d`, all edge-case code |
| Refine review: culture-scope keys | Net 16 keys and four test methods added: `CommonHelperTests` 5, `SettingServiceTests` 5, `InvariantNumberModelBinderTests` 1, `CreditCardValidatorTests` 5; one fails only on the target (E27). Seven added keys failing on both sides were removed (E21 Libraries 6 and 7) |
| Refine review full run with the culture-scope changes, target (superseded by the delivered-tree record) | `bca1773140` plus the eight files: SDK 10.0.405, runtime 10.0.16, 2,865 keys, 2,845 passed, 12 failed (the 11 H keys and E27), 8 not executed; key set identical to the `BASE` run |
| Refine review full run with the culture-scope changes, `BASE` (superseded by the delivered-tree record) | `BASE` plus these test sources: SDK 9.0.321, runtime 9.0.23, 2,865 keys, 2,856 passed, 8 not executed, 1 failed: the E21 Build and test (9 of 12) intermittent, whose fixture passed 44 of 44 in three reruns |
| Refine review fixture runs with the culture-scope changes (fixture-filtered `dotnet test`) | The eight fixtures, three runs per side: target 516 of 517 passed in each run, only the E27 key failing; `BASE` 517 of 517 in each; identical keys and outcomes across runs on each side |

The remediation run cross-checked the 75 keys in `X/tests/t10-1.trx` against the guarded provider cases in `src/Tests/Nop.Tests/Nop.Data.Tests/` (`X/w/G3/provider-counts.log`). The bodies return because all three external connection strings are empty (`src/Tests/Nop.Tests/NopTestConfiguration.cs:8-18`; `BaseNopTest.cs:584-615`). `BaseNopTest.cs:108-127,260-262` sets up the database and registers the singleton provider; `TestDataProviderManager.cs:23-28` selects SQLite for `Unknown`. The fixture hooks still attempt SQLite cleanup (`NopDataProviderTests.cs:15-28`, `EntityRepositoryTests.cs:25-41`). Evidence for the external engines comes from the separate provider comparison (E17), not these passing rows. The historical refine run reported 150 cases, 75 in each fixture, from `Y/tests/refine-1.trx` (`Y/provider-counts.txt`; unverified); the superseded paired-run record counts them in every run (below). The delivered-tree record counts 75 in every run, `EntityRepositoryTests` 27 and `NopDataProviderTests` 48, the same keys as the tree before the edge-case tests, because commit `a45ea2a199` dropped the refine's `SqlServer`, `MySql` and `PostgreSQL` rows (`V/remeasure/checks.txt`; reconciliation below). Every provider-typed method in both fixtures, 27 in `NopDataProviderTests.cs` and 25 in `EntityRepositoryTests.cs` at `bf84881211`, opens with the same `if (!SetDataProviderType(type))` early return; the 11 and 16 such methods the refine added take only the SQLite (`Unknown`) row.

**Paired-run record (superseded by the delivered-tree record below).** Measured on commit `bca17731401448bddde9a1037d74c958c2dc0f04`. `git diff --stat 8fe5820a3d7c7d83465a7a5ddf703e9c0fc28cf1 bca17731401448bddde9a1037d74c958c2dc0f04 -- src` prints nothing, so its test sources equal those of the refine test commit. Each tree is a fresh archive outside the checkout (`Z/trees.txt`):

| Tree | Made by | `dotnet --version` at its root | Runs |
| --- | --- | --- | --- |
| T | `git archive bca17731401448bddde9a1037d74c958c2dc0f04` | 10.0.405 | `target-1`, `target-2`, `target-3`, `target-4` |
| P | `git archive 6220929426caee28ce3b5dc841a7f395dc2e053c`, the tree before the edge-case tests | 10.0.405 | `prerefine-1` |
| B | `git archive "$BASE"`, then `git show bca1773140:<path>` written to each of the 33 paths (25 modified, 8 added) of `git diff --name-only 6220929426 bca1773140 -- src/Tests`; its `src/Tests` then differs from T only in `Nop.Tests.csproj` and `SqLiteNopDataProvider.cs` | 9.0.321 | `base-1`, `base-2`, `base-3` |

Each run used this invocation from its tree root, with `name` the run name and `Z` an absolute directory outside the checkout and the trees (`Z/run-tree.sh`). Runs within a tree ran in sequence, and the three trees ran at the same time; `target-4`, the repeat run, ran later and alone. No run had a filter, so each run is a complete suite.

```sh
DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 CI=true MSBUILDDISABLENODEREUSE=1 dotnet test src/Tests/Nop.Tests -nodeReuse:false --logger "trx;LogFileName=$name.trx" --logger "console;verbosity=normal" --results-directory "$Z/tests" --diag "$Z/tests/diag-$name.txt" > "$Z/console-$name.log" 2>&1
```

Exit codes are in `Z/test-exits.txt`. The testhost runtime is the "Runtime location" line of `Z/tests/diag-<run>.host.*.txt`. Totals and keys come from `Z/tests/<run>.trx` through `Z/parse_trx.py`, whose output is `Z/compare.txt`; `Z/check_h_messages.py` compares the H keys' messages across runs (`Z/h-messages.txt`). For the repeat run, `Z/parse_matched.py` reruns `Z/parse_trx.py` with `target-4` in place of `target-3` (`Z/compare-matched.txt`), `Z/check_h_messages_target4.py` adds `target-4` to the message comparison (`Z/h-messages-target-4.txt`), and `Z/extra_target4.py` checks all eight runs (`Z/extra-target-4.txt`).

| Run | Tree | SDK | Testhost runtime | Exit | Total | Passed | Failed | Not executed |
| --- | --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| `target-1` | T | 10.0.405 | `Microsoft.NETCore.App/10.0.16` | 1 | 2,849 | 2,830 | 11 | 8 |
| `target-2` | T | 10.0.405 | `Microsoft.NETCore.App/10.0.16` | 1 | 2,849 | 2,830 | 11 | 8 |
| `target-3` | T | 10.0.405 | `Microsoft.NETCore.App/10.0.16` | 1 | 2,849 | 2,829 | 12 | 8 |
| `target-4` | T | 10.0.405 | `Microsoft.NETCore.App/10.0.16` | 1 | 2,849 | 2,830 | 11 | 8 |
| `base-1` | B | 9.0.321 | `Microsoft.NETCore.App/9.0.23` | 0 | 2,849 | 2,841 | 0 | 8 |
| `base-2` | B | 9.0.321 | `Microsoft.NETCore.App/9.0.23` | 0 | 2,849 | 2,841 | 0 | 8 |
| `base-3` | B | 9.0.321 | `Microsoft.NETCore.App/9.0.23` | 0 | 2,849 | 2,841 | 0 | 8 |
| `prerefine-1` | P | 10.0.405 | `Microsoft.NETCore.App/10.0.16` | 0 | 1,061 | 1,053 | 0 | 8 |

| Check | Result |
| --- | --- |
| Key integrity | Every run: results, test definitions and distinct keys are equal (2,849; `prerefine-1` 1,061); no duplicate key; no result without a definition. 1,679 argument-bearing keys per 2,849-key run; the 105 parameterized `EntityRepositoryTests` keys are distinct |
| Key sets | The seven target and `BASE` runs share one key set: all 1,061 `prerefine-1` keys plus 1,788 edge-case keys in the 33 fixtures below |
| Edge-case classification (decision I3) | 1,777 P (passed in all seven runs); 11 H (failed in all four target runs with identical message lines, passed in all three `BASE` runs); 0 D; 0 F. No key was removed |
| Pre-refine keys | Each of the 1,061 keys keeps its `prerefine-1` outcome (1,053 passed, 8 not executed) and skip reason in `target-1`, `target-2`, `target-4` and all three `BASE` runs. `target-3` differs in one key, the intermittent below |
| Intermittent failure | `target-3`: `DistributedCacheManagerTests.SholdThrowsExceptionButNotCacheIt` failed with "System.ApplicationException : Error in the application."; it passed in the other seven runs. E21 Build and test (9 of 12) records it as pre-existing, with `BASE` failures from other runs |
| Diagnosis and repeat | The `target-3` difference is that pre-existing race, reproduced on `BASE`, not a .NET 10 cause. It is recorded, not fixed, and the target run was repeated once, within the plan's run bound: `target-4` matched `target-1` and `target-2` |
| `LockerTests.Distributed_CanCancelAsync` | Passed in all eight runs; E21 Build and test (8 of 12) records its pre-existing intermittent failure |
| Characterisation test | `EntityRepositoryTests.CanOrderByDescendingAwait` passed in all eight runs |
| Skip reasons | The same 8 `ConcurrentTrieTests` keys were not executed in all eight runs: 4 "OneTimeSetUp: Expensive concurrency test, enable manually." and 4 "OneTimeSetUp: Not a test, used for profiling." |
| Network-dependent cases | `TaxServiceTests.CanCheckVatNumber` cases `("GB430479893",Invalid)`, `("GB553557881",Valid)`, `("IT00478390347",Valid)` and `("NO974761076",Unknown)` passed in all eight runs |
| Early-returning provider rows | All passed. Each target and `BASE` run: 150, 75 per fixture and 25 per fixture and engine (`SqlServer`, `MySql`, `PostgreSQL` argument). `prerefine-1`: 75 (`NopDataProviderTests` 48, `EntityRepositoryTests` 27) |
| Use for SC1 | R7's three 1,061-key runs decide original-key equivalence. `target-1`, `target-2` and `target-4` supply three matched runs of the extended key set after one diagnosed repeat. The authorised H failures make each target run exit 1 |

The 11 H keys of the paired-run record (`bca1773140`), each written as `TestMethod/@className`, a dot, and the argument-bearing `UnitTestResult/@testName`. The paired result below compares `target-1` to `target-3` with `base-1` to `base-3`; the repeat run `target-4` failed the same 11 keys with the same message lines (`Z/h-messages-target-4.txt`). Its five E25 rows ran test code that commit `8f196e2164` later rewrote (E25), and the delivered-tree table after this one supersedes it for every H key:

| Key | Halt | Decisive target message, identical in `target-1` to `target-3` | Target 10.0.16 failed | `BASE` 9.0.23 passed |
| --- | --- | --- | --- | --- |
| `Nop.Tests.Nop.Data.Tests.AsyncIEnumerableExtensionsOrderingTests.OrderByDescendingAwaitShouldHonourCancelledTokenPassedThroughWithCancellation` | E12 | "Expected a <System.OperationCanceledException> to be thrown, but no exception was thrown." | 3 of 3 | 3 of 3 |
| `Nop.Tests.Nop.Data.Tests.AsyncIEnumerableExtensionsOrderingTests.OrderByDescendingAwaitShouldHonourCancelledTokenPassedToGetAsyncEnumerator` | E12 | "Expected a <System.OperationCanceledException> to be thrown, but no exception was thrown." | 3 of 3 | 3 of 3 |
| `Nop.Tests.Nop.Data.Tests.AsyncIEnumerableExtensionsOrderingTests.OrderByDescendingAwaitShouldHonourCancelledTokenPassedToToListAsync` | E12 | "Expected a <System.OperationCanceledException> to be thrown, but no exception was thrown." | 3 of 3 | 3 of 3 |
| `Nop.Tests.Nop.Data.Tests.AsyncIEnumerableExtensionsOrderingTests.OrderByDescendingAwaitShouldRejectNullKeySelectorAtCall(0)` | E12 | "Expected System.ArgumentNullException, but no exception was thrown." | 3 of 3 | 3 of 3 |
| `Nop.Tests.Nop.Data.Tests.AsyncIEnumerableExtensionsOrderingTests.OrderByDescendingAwaitShouldRejectNullKeySelectorAtCall(3)` | E12 | "Expected System.ArgumentNullException, but no exception was thrown." | 3 of 3 | 3 of 3 |
| `Nop.Tests.Nop.Data.Tests.AsyncIEnumerableExtensionsTests.SelectAwaitThrowsInvalidOperationExceptionWhenSourceListChangesDuringEnumeration` | E33 | "Assert.That(caughtException, expression)", then "Expected: <System.InvalidOperationException>" and "But was:  null" | 3 of 3 | 3 of 3 |
| `Nop.Tests.Nop.Services.Tests.Directory.CountryServiceTests.GetAllCountriesAsyncShouldOrderTiesByLocalizedNameWhenLookupCompletesAsynchronously` | E25 | "System.InvalidOperationException : Failed to compare two elements in the array.", then "----> System.NullReferenceException : Object reference not set to an instance of an object." | 3 of 3 | 3 of 3 |
| `Nop.Tests.Nop.Services.Tests.Directory.CountryServiceTests.GetAllCountriesAsyncShouldSurfaceLookupFailureWhenLookupFaultsAsynchronously` | E25 | "Expected a <System.IO.InvalidDataException> to be thrown, but found <System.InvalidOperationException>:", then "System.InvalidOperationException: Failed to compare two elements in the array." | 3 of 3 | 3 of 3 |
| `Nop.Tests.Nop.Services.Tests.Directory.StateProvinceServiceTests.ShouldSortStateProvincesWhenLocalizedNameCompletesAsynchronously(1,1,1,"Bravo","Charlie","Alpha")` | E25 | "System.InvalidOperationException : Failed to compare two elements in the array.", then "----> System.NullReferenceException : Object reference not set to an instance of an object." | 3 of 3 | 3 of 3 |
| `Nop.Tests.Nop.Services.Tests.Directory.StateProvinceServiceTests.ShouldSurfaceLocalizedNameLookupFailureWhenSortingStateProvinces(1,1,1)` | E25 | "Expected type to be System.IO.InvalidDataException, but found System.InvalidOperationException." | 3 of 3 | 3 of 3 |
| `Nop.Tests.Nop.Services.Tests.Directory.StateProvinceServiceTests.ShouldSurfaceLocalizedNameLookupFailureWhenSortingStateProvinces(1,3,2)` | E25 | "Expected System.IO.InvalidDataException, but no exception was thrown." | 3 of 3 | 3 of 3 |

The 12 H keys of the delivered tree (refine closing run on `bf84881211`), written the same way, failed in T-1 to T-3 (SDK 10.0.405, testhost `Microsoft.NETCore.App/10.0.16`) and passed in BH-1 to BH-3 (SDK 9.0.321, testhost `Microsoft.NETCore.App/9.0.23`), per `V/remeasure/tests/T-{1,2,3}.trx` and `V/remeasure/tests/BH-{1,2,3}.trx`, with full messages in `V/remeasure/h-messages.txt` and the trees and command in E25:

| Key | Halt | Decisive target message, identical in T-1 to T-3 | Target 10.0.16 failed | `BASE` 9.0.23 passed |
| --- | --- | --- | --- | --- |
| `Nop.Tests.Nop.Data.Tests.AsyncIEnumerableExtensionsOrderingTests.OrderByDescendingAwaitShouldHonourCancelledTokenPassedThroughWithCancellation` | E12 | "Expected a <System.OperationCanceledException> to be thrown, but no exception was thrown." | 3 of 3 | 3 of 3 |
| `Nop.Tests.Nop.Data.Tests.AsyncIEnumerableExtensionsOrderingTests.OrderByDescendingAwaitShouldHonourCancelledTokenPassedToGetAsyncEnumerator` | E12 | "Expected a <System.OperationCanceledException> to be thrown, but no exception was thrown." | 3 of 3 | 3 of 3 |
| `Nop.Tests.Nop.Data.Tests.AsyncIEnumerableExtensionsOrderingTests.OrderByDescendingAwaitShouldHonourCancelledTokenPassedToToListAsync` | E12 | "Expected a <System.OperationCanceledException> to be thrown, but no exception was thrown." | 3 of 3 | 3 of 3 |
| `Nop.Tests.Nop.Data.Tests.AsyncIEnumerableExtensionsOrderingTests.OrderByDescendingAwaitShouldRejectNullKeySelectorAtCall(0)` | E12 | "Expected System.ArgumentNullException, but no exception was thrown." | 3 of 3 | 3 of 3 |
| `Nop.Tests.Nop.Data.Tests.AsyncIEnumerableExtensionsOrderingTests.OrderByDescendingAwaitShouldRejectNullKeySelectorAtCall(3)` | E12 | "Expected System.ArgumentNullException, but no exception was thrown." | 3 of 3 | 3 of 3 |
| `Nop.Tests.Nop.Data.Tests.AsyncIEnumerableExtensionsTests.SelectAwaitThrowsInvalidOperationExceptionWhenSourceListChangesDuringEnumeration` | E33 | "Assert.That(caughtException, expression)", then "Expected: <System.InvalidOperationException>" and "But was:  null" | 3 of 3 | 3 of 3 |
| `Nop.Tests.Nop.Services.Tests.Configuration.SettingServiceTests.BindInvalidTypedConfigurationValueReportsPathAndTypeOnly` | E27 | "Expected exception.Message to be the same string, but they differ at index 38:", the actual "…value 'foo' at 'Conn…" against the expected "…value at 'Connection…" | 3 of 3 | 3 of 3 |
| `Nop.Tests.Nop.Services.Tests.Directory.CountryServiceTests.GetAllCountriesAsyncShouldOrderTiesByLocalizedNameWhenLookupCompletesAsynchronously` | E25 | "System.InvalidOperationException : Failed to compare two elements in the array.", then "----> System.NullReferenceException : Object reference not set to an instance of an object." | 3 of 3 | 3 of 3 |
| `Nop.Tests.Nop.Services.Tests.Directory.CountryServiceTests.GetAllCountriesAsyncShouldSurfaceLookupFailureWhenLookupFaultsAsynchronously` | E25 | "Expected a <System.IO.InvalidDataException> to be thrown, but found <System.InvalidOperationException>:", then "System.InvalidOperationException: Failed to compare two elements in the array." | 3 of 3 | 3 of 3 |
| `Nop.Tests.Nop.Services.Tests.Directory.StateProvinceServiceTests.ShouldSortStateProvincesWhenLocalizedNameCompletesAsynchronously(1,1,1,"Bravo","Charlie","Alpha")` | E25 | "System.InvalidOperationException : Failed to compare two elements in the array.", then "----> System.NullReferenceException : Object reference not set to an instance of an object." | 3 of 3 | 3 of 3 |
| `Nop.Tests.Nop.Services.Tests.Directory.StateProvinceServiceTests.ShouldSurfaceLocalizedNameLookupFailureWhenSortingStateProvinces(1,1,1)` | E25 | "Expected type to be System.IO.InvalidDataException, but found System.InvalidOperationException." | 3 of 3 | 3 of 3 |
| `Nop.Tests.Nop.Services.Tests.Directory.StateProvinceServiceTests.ShouldSurfaceLocalizedNameLookupFailureWhenSortingStateProvinces(1,3,2)` | E25 | "Expected System.IO.InvalidDataException, but no exception was thrown." | 3 of 3 | 3 of 3 |

New keys per fixture in the superseded paired-run record; `target-4` gave the same per-fixture counts as each earlier target run (`Z/compare-matched.txt`), and the historical refine run reported the same counts (unverified):

| Fixture | Namespace under `Nop.Tests` | New keys | `target-1`, `-2`, `-3`: passed/failed | `base-1`, `-2`, `-3`: passed/failed |
| --- | --- | ---: | --- | --- |
| `DistributedCacheManagerTests` | `Nop.Core.Tests.Caching` | 32 | 32/0, 32/0, 32/0 | 32/0, 32/0, 32/0 |
| `MemoryCacheManagerTests` | `Nop.Core.Tests.Caching` | 34 | 34/0, 34/0, 34/0 | 34/0, 34/0, 34/0 |
| `CommonHelperEmailValidatorTests` | `Nop.Core.Tests` | 30 | 30/0, 30/0, 30/0 | 30/0, 30/0, 30/0 |
| `CommonHelperIpAddressValidatorTests` | `Nop.Core.Tests` | 24 | 24/0, 24/0, 24/0 | 24/0, 24/0, 24/0 |
| `CommonHelperTests` | `Nop.Core.Tests` | 107 | 107/0, 107/0, 107/0 | 107/0, 107/0, 107/0 |
| `GenericListTypeConverter` | `Nop.Core.Tests.ComponentModel` | 51 | 51/0, 51/0, 51/0 | 51/0, 51/0, 51/0 |
| `ShippingOptionListTypeConverterTests` | `Nop.Core.Tests.Domain.Shipping` | 39 | 39/0, 39/0, 39/0 | 39/0, 39/0, 39/0 |
| `ShippingOptionTypeConverterTests` | `Nop.Core.Tests.Domain.Shipping` | 54 | 54/0, 54/0, 54/0 | 54/0, 54/0, 54/0 |
| `ConcurrentTrieTests` | `Nop.Core.Tests.Infrastructure` | 37 | 37/0, 37/0, 37/0 | 37/0, 37/0, 37/0 |
| `TypeFinderTests` | `Nop.Core.Tests.Infrastructure` | 14 | 14/0, 14/0, 14/0 | 14/0, 14/0, 14/0 |
| `WebHelperTests` | `Nop.Core.Tests` | 115 | 115/0, 115/0, 115/0 | 115/0, 115/0, 115/0 |
| `AsyncIEnumerableExtensionsOrderingTests` (new fixture) | `Nop.Data.Tests` | 32 | 27/5, 27/5, 27/5 (E12) | 32/0, 32/0, 32/0 |
| `AsyncIEnumerableExtensionsTests` (new fixture) | `Nop.Data.Tests` | 97 | 96/1, 96/1, 96/1 (E33) | 97/0, 97/0, 97/0 |
| `EntityRepositoryTests` | `Nop.Data.Tests` | 72 | 72/0, 72/0, 72/0 | 72/0, 72/0, 72/0 |
| `NopDataProviderTests` | `Nop.Data.Tests` | 44 | 44/0, 44/0, 44/0 | 44/0, 44/0, 44/0 |
| `RedisSynchronizedMemoryCacheTests` | `Nop.Services.Tests.Caching` | 14 | 14/0, 14/0, 14/0 | 14/0, 14/0, 14/0 |
| `CategoryServiceTests` (new fixture) | `Nop.Services.Tests.Catalog` | 22 | 22/0, 22/0, 22/0 | 22/0, 22/0, 22/0 |
| `PriceFormatterTests` | `Nop.Services.Tests.Catalog` | 79 | 79/0, 79/0, 79/0 | 79/0, 79/0, 79/0 |
| `ProductServiceTests` | `Nop.Services.Tests.Catalog` | 102 | 102/0, 102/0, 102/0 | 102/0, 102/0, 102/0 |
| `SettingServiceTests` | `Nop.Services.Tests.Configuration` | 55 | 55/0, 55/0, 55/0 | 55/0, 55/0, 55/0 |
| `CountryServiceTests` (new fixture) | `Nop.Services.Tests.Directory` | 29 | 27/2, 27/2, 27/2 (E25) | 29/0, 29/0, 29/0 |
| `CurrencyServiceTests` | `Nop.Services.Tests.Directory` | 72 | 72/0, 72/0, 72/0 | 72/0, 72/0, 72/0 |
| `MeasureServiceTests` | `Nop.Services.Tests.Directory` | 59 | 59/0, 59/0, 59/0 | 59/0, 59/0, 59/0 |
| `StateProvinceServiceTests` (new fixture) | `Nop.Services.Tests.Directory` | 27 | 24/3, 24/3, 24/3 (E25) | 27/0, 27/0, 27/0 |
| `ImportManagerTests` (new fixture) | `Nop.Services.Tests.ExportImport` | 87 | 87/0, 87/0, 87/0 | 87/0, 87/0, 87/0 |
| `DateTimeHelperTests` | `Nop.Services.Tests.Helpers` | 57 | 57/0, 57/0, 57/0 | 57/0, 57/0, 57/0 |
| `LocalizationServiceTests` | `Nop.Services.Tests.Localization` | 49 | 49/0, 49/0, 49/0 | 49/0, 49/0, 49/0 |
| `EncryptionServiceTests` | `Nop.Services.Tests.Security` | 67 | 67/0, 67/0, 67/0 | 67/0, 67/0, 67/0 |
| `SeoExtensionsTests` | `Nop.Services.Tests.Seo` | 73 | 73/0, 73/0, 73/0 | 73/0, 73/0, 73/0 |
| `VendorServiceTests` (new fixture) | `Nop.Services.Tests.Vendors` | 88 | 88/0, 88/0, 88/0 | 88/0, 88/0, 88/0 |
| `InvariantNumberModelBinderTests` (new fixture) | `Nop.Web.Tests.Mvc.ModelBinding.Binders` | 101 | 101/0, 101/0, 101/0 | 101/0, 101/0, 101/0 |
| `CountryModelFactoryTests` | `Nop.Web.Tests.Public.Factories` | 8 | 8/0, 8/0, 8/0 | 8/0, 8/0, 8/0 |
| `CreditCardValidatorTests` | `Nop.Web.Tests.Public.Validators` | 17 | 17/0, 17/0, 17/0 | 17/0, 17/0, 17/0 |
| Total, 33 fixtures | — | 1,788 | 1,777/11, 1,777/11, 1,777/11 | 1,788/0, 1,788/0, 1,788/0 |

**Delivered-tree record (refine closing run).** Measured on commit `bf848812111ef7c96bf0d0abede71acd347ce459`, whose test sources equal the delivered ones except in three files: `git diff --stat bf84881211 524cb53572 -- src` lists only `MemoryCacheManagerTests.cs`, with 2 insertions and 2 deletions, where commit `13d546a0a2` moved the refine-added `using System.Globalization;` from line 8 to line 1, changing no key or outcome; the final QA remediation then inserted 12 lines in `EncryptionServiceTests.cs` and 18 in `SeoExtensionsTests.cs`, adding the 15 keys of its record below. Each tree is a fresh archive outside the checkout:

| Tree | Made by | `dotnet --version` at its root | Runs |
| --- | --- | --- | --- |
| T | `git archive bf848812111ef7c96bf0d0abede71acd347ce459` | 10.0.405 (`V/remeasure/T-sdk.txt`) | `T-1`, `T-2`, `T-3` |
| BH | `git archive "$BASE"`, then the `bf84881211` content written to each of the 33 paths (25 modified, 8 added) of `git diff --name-only 6220929426 bf84881211 -- src/Tests`; its `src/Tests` then differs from T only in `Nop.Tests.csproj` and `SqLiteNopDataProvider.cs` | 9.0.321 (`V/remeasure/BH-sdk.txt`) | `BH-1`, `BH-2`, `BH-3` |
| P | `git archive 6220929426caee28ce3b5dc841a7f395dc2e053c`, the tree before the edge-case tests | 10.0.405 (`V/remeasure/P-sdk.txt`) | `P-1` |

Each run used this invocation from its tree root through `V/remeasure/run-tree.sh`, with `name` the run name and `V` the absolute evidence directory outside the checkout and the trees. Runs within a tree ran in sequence and the three trees ran at the same time. No run had a filter, so each run is a complete suite.

```sh
DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 CI=true MSBUILDDISABLENODEREUSE=1 dotnet test src/Tests/Nop.Tests -nodeReuse:false --logger "trx;LogFileName=$name.trx" --logger "console;verbosity=normal" --results-directory "$V/remeasure/tests" --diag "$V/remeasure/tests/diag-$name.txt" > "$V/remeasure/$name.log" 2>&1
```

Exit codes are in `V/remeasure/exits.txt`. The testhost runtime is the "Runtime location" line of `V/remeasure/tests/diag-<run>.host.*.txt`. Totals, keys, outcomes, per-fixture counts and H-key messages come from `V/remeasure/tests/<run>.trx` through `V/remeasure/analyze.py`, whose output is `V/remeasure/summary.txt`; `V/remeasure/checks.py` adds the skip-reason, characterisation, intermittent, network and provider-row checks (`V/remeasure/checks.txt`).

| Run | Tree | SDK | Testhost runtime | Exit | Total | Passed | Failed | Not executed |
| --- | --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| `T-1` | T | 10.0.405 | `Microsoft.NETCore.App/10.0.16` | 1 | 2,824 | 2,804 | 12 | 8 |
| `T-2` | T | 10.0.405 | `Microsoft.NETCore.App/10.0.16` | 1 | 2,824 | 2,804 | 12 | 8 |
| `T-3` | T | 10.0.405 | `Microsoft.NETCore.App/10.0.16` | 1 | 2,824 | 2,804 | 12 | 8 |
| `BH-1` | BH | 9.0.321 | `Microsoft.NETCore.App/9.0.23` | 0 | 2,824 | 2,816 | 0 | 8 |
| `BH-2` | BH | 9.0.321 | `Microsoft.NETCore.App/9.0.23` | 0 | 2,824 | 2,816 | 0 | 8 |
| `BH-3` | BH | 9.0.321 | `Microsoft.NETCore.App/9.0.23` | 0 | 2,824 | 2,816 | 0 | 8 |
| `P-1` | P | 10.0.405 | `Microsoft.NETCore.App/10.0.16` | 0 | 1,061 | 1,053 | 0 | 8 |

| Check | Result |
| --- | --- |
| Key integrity | Every run: results, test definitions and distinct keys are equal (2,824; `P-1` 1,061); no duplicate key; no result without a definition |
| Key sets | The six T and `BH` runs share one key set: the 1,061 `P-1` keys plus 1,763 edge-case keys in the 33 fixtures below. It equals the `bf84881211` test discovery (below), with TRX escapes of non-BMP characters decoded in 15 keys |
| Edge-case classification (decision I3) | 1,751 P (passed in all six runs); 12 H (listed above; failed in all three T runs with identical first message lines, passed in all three `BH` runs): E12 5, E25 5, E27 1, E33 1; 0 D; 0 F |
| Pre-refine keys | Each of the 1,061 keys keeps its `P-1` outcome (1,053 passed, 8 not executed) in all six runs: 0 differences |
| Skip reasons | The same 8 `ConcurrentTrieTests` keys were not executed in all seven runs, with the `P-1` reasons: 4 "OneTimeSetUp: Expensive concurrency test, enable manually." and 4 "OneTimeSetUp: Not a test, used for profiling." |
| Characterisation test | `EntityRepositoryTests.CanOrderByDescendingAwait` passed in all seven runs |
| Known intermittents | `DistributedCacheManagerTests.SholdThrowsExceptionButNotCacheIt` and `LockerTests.Distributed_CanCancelAsync` passed in all seven runs, so no run was repeated; E21 Build and test (8 of 12), (9 of 12) record them |
| Network-dependent cases | The 4 `TaxServiceTests.CanCheckVatNumber` cases passed in all seven runs |
| Early-returning provider rows | 75 in every run, all passed: `NopDataProviderTests` 48 and `EntityRepositoryTests` 27, the same keys as `P-1`; no edge-case key adds one |
| Per area (`T-1`) | `Nop.Core.Tests` 649 (641 passed, 8 not executed; 554 new); `Nop.Data.Tests` 276 (270 passed, 6 failed; 175 new); `Nop.Services.Tests` 1,327 (1,321 passed, 6 failed; 902 new); `Nop.Web.Tests` 572 (all passed; 132 new) |
| New test methods | 675 distinct class and method pairs carry the 1,763 edge-case keys; none exists at `6220929426` |
| Test-source integrity against `6220929426` | 33 test files (25 modified, 8 added), 11,407 added and 0 removed lines; no added `[Ignore]`, `[Explicit]`, `[Retry]`, `[Timeout]`, `Assert.Ignore` or `Assert.Inconclusive`. Byte, byte-order-mark, line-ending and final-newline results: E6 Refine byte check |
| Use for SC1 | R7's three 1,061-key runs decide original-key equivalence. `T-1` to `T-3` are three matched runs of the delivered extended key set, with no repeat. The authorised H failures make each T run exit 1 |

New keys per fixture in the delivered-tree record:

| Fixture | Namespace under `Nop.Tests` | New keys | `T-1`, `-2`, `-3`: passed/failed | `BH-1`, `-2`, `-3`: passed/failed |
| --- | --- | ---: | --- | --- |
| `DistributedCacheManagerTests` | `Nop.Core.Tests.Caching` | 37 | 37/0, 37/0, 37/0 | 37/0, 37/0, 37/0 |
| `MemoryCacheManagerTests` | `Nop.Core.Tests.Caching` | 34 | 34/0, 34/0, 34/0 | 34/0, 34/0, 34/0 |
| `CommonHelperEmailValidatorTests` | `Nop.Core.Tests` | 33 | 33/0, 33/0, 33/0 | 33/0, 33/0, 33/0 |
| `CommonHelperIpAddressValidatorTests` | `Nop.Core.Tests` | 24 | 24/0, 24/0, 24/0 | 24/0, 24/0, 24/0 |
| `CommonHelperTests` | `Nop.Core.Tests` | 112 | 112/0, 112/0, 112/0 | 112/0, 112/0, 112/0 |
| `GenericListTypeConverter` | `Nop.Core.Tests.ComponentModel` | 51 | 51/0, 51/0, 51/0 | 51/0, 51/0, 51/0 |
| `ShippingOptionListTypeConverterTests` | `Nop.Core.Tests.Domain.Shipping` | 39 | 39/0, 39/0, 39/0 | 39/0, 39/0, 39/0 |
| `ShippingOptionTypeConverterTests` | `Nop.Core.Tests.Domain.Shipping` | 54 | 54/0, 54/0, 54/0 | 54/0, 54/0, 54/0 |
| `ConcurrentTrieTests` | `Nop.Core.Tests.Infrastructure` | 37 | 37/0, 37/0, 37/0 | 37/0, 37/0, 37/0 |
| `TypeFinderTests` | `Nop.Core.Tests.Infrastructure` | 14 | 14/0, 14/0, 14/0 | 14/0, 14/0, 14/0 |
| `WebHelperTests` | `Nop.Core.Tests` | 119 | 119/0, 119/0, 119/0 | 119/0, 119/0, 119/0 |
| `AsyncIEnumerableExtensionsOrderingTests` (new fixture) | `Nop.Data.Tests` | 32 | 27/5, 27/5, 27/5 (E12) | 32/0, 32/0, 32/0 |
| `AsyncIEnumerableExtensionsTests` (new fixture) | `Nop.Data.Tests` | 101 | 100/1, 100/1, 100/1 (E33) | 101/0, 101/0, 101/0 |
| `EntityRepositoryTests` | `Nop.Data.Tests` | 24 | 24/0, 24/0, 24/0 | 24/0, 24/0, 24/0 |
| `NopDataProviderTests` | `Nop.Data.Tests` | 18 | 18/0, 18/0, 18/0 | 18/0, 18/0, 18/0 |
| `RedisSynchronizedMemoryCacheTests` | `Nop.Services.Tests.Caching` | 14 | 14/0, 14/0, 14/0 | 14/0, 14/0, 14/0 |
| `CategoryServiceTests` (new fixture) | `Nop.Services.Tests.Catalog` | 22 | 22/0, 22/0, 22/0 | 22/0, 22/0, 22/0 |
| `PriceFormatterTests` | `Nop.Services.Tests.Catalog` | 81 | 81/0, 81/0, 81/0 | 81/0, 81/0, 81/0 |
| `ProductServiceTests` | `Nop.Services.Tests.Catalog` | 107 | 107/0, 107/0, 107/0 | 107/0, 107/0, 107/0 |
| `SettingServiceTests` | `Nop.Services.Tests.Configuration` | 60 | 59/1, 59/1, 59/1 (E27) | 60/0, 60/0, 60/0 |
| `CountryServiceTests` (new fixture) | `Nop.Services.Tests.Directory` | 30 | 28/2, 28/2, 28/2 (E25) | 30/0, 30/0, 30/0 |
| `CurrencyServiceTests` | `Nop.Services.Tests.Directory` | 72 | 72/0, 72/0, 72/0 | 72/0, 72/0, 72/0 |
| `MeasureServiceTests` | `Nop.Services.Tests.Directory` | 59 | 59/0, 59/0, 59/0 | 59/0, 59/0, 59/0 |
| `StateProvinceServiceTests` (new fixture) | `Nop.Services.Tests.Directory` | 27 | 24/3, 24/3, 24/3 (E25) | 27/0, 27/0, 27/0 |
| `ImportManagerTests` (new fixture) | `Nop.Services.Tests.ExportImport` | 89 | 89/0, 89/0, 89/0 | 89/0, 89/0, 89/0 |
| `DateTimeHelperTests` | `Nop.Services.Tests.Helpers` | 65 | 65/0, 65/0, 65/0 | 65/0, 65/0, 65/0 |
| `LocalizationServiceTests` | `Nop.Services.Tests.Localization` | 49 | 49/0, 49/0, 49/0 | 49/0, 49/0, 49/0 |
| `EncryptionServiceTests` | `Nop.Services.Tests.Security` | 64 | 64/0, 64/0, 64/0 | 64/0, 64/0, 64/0 |
| `SeoExtensionsTests` | `Nop.Services.Tests.Seo` | 74 | 74/0, 74/0, 74/0 | 74/0, 74/0, 74/0 |
| `VendorServiceTests` (new fixture) | `Nop.Services.Tests.Vendors` | 89 | 89/0, 89/0, 89/0 | 89/0, 89/0, 89/0 |
| `InvariantNumberModelBinderTests` (new fixture) | `Nop.Web.Tests.Mvc.ModelBinding.Binders` | 102 | 102/0, 102/0, 102/0 | 102/0, 102/0, 102/0 |
| `CountryModelFactoryTests` | `Nop.Web.Tests.Public.Factories` | 8 | 8/0, 8/0, 8/0 | 8/0, 8/0, 8/0 |
| `CreditCardValidatorTests` | `Nop.Web.Tests.Public.Validators` | 22 | 22/0, 22/0, 22/0 | 22/0, 22/0, 22/0 |
| Total, 33 fixtures | — | 1,763 | 1,751/12, 1,751/12, 1,751/12 | 1,763/0, 1,763/0, 1,763/0 |

Reconciliation with the superseded paired-run record. Each commit below was archived into its own tree outside the checkout and its tests were discovered without running them (`V/remeasure/commits/list-tree.sh`): `dotnet test src/Tests/Nop.Tests -nodeReuse:false --list-tests -- NUnit.DisplayName=FullName`, then `--no-build --list-tests` without the argument as a count check, with the environment above, SDK 10.0.405 and exit 0 everywhere (`V/remeasure/commits/<commit>-fullname.list`, `<commit>.list`, `<commit>-sdk.txt`, `exits.txt`). `V/remeasure/commits/deltas.py` compares consecutive lists by fixture (`V/remeasure/commits/deltas.txt`, `per-fixture.txt`):

| Commit | Keys | Change | Keys added and removed, by fixture |
| --- | ---: | ---: | --- |
| `bca1773140` (superseded paired-run record) | 2,849 | — | 1,788 edge-case keys |
| `1e856df87d` | 2,856 | +7 | `CommonHelperEmailValidatorTests` +3; `WebHelperTests` +4 |
| `bc013dd876` | 2,860 | +4 | `AsyncIEnumerableExtensionsTests` +4 |
| `8f196e2164` | 2,861 | +1 | `CountryServiceTests` +3, −2 |
| `33fc47f4d4` | 2,874 | +13 | `DateTimeHelperTests` +14, −6; `DistributedCacheManagerTests` +5; `ImportManagerTests` +2; `SeoExtensionsTests` +1; `EncryptionServiceTests` −3 |
| `99f33c9b70` | 2,874 | 0 | None |
| `a45ea2a199` | 2,802 | −72 | `EntityRepositoryTests` −48 and `NopDataProviderTests` −27 (every `SqlServer`, `MySql` and `PostgreSQL` row the refine had added), `NopDataProviderTests` +1; `PriceFormatterTests` +16, −14 |
| `1a098531f3` | 2,808 | +6 | `ProductServiceTests` +5; `VendorServiceTests` +1 |
| `8c29c9a5c3` | 2,808 | 0 | None |
| `fe3eaa3c9f` (culture-scope review) | 2,824 | +16 | `CommonHelperTests` +5; `SettingServiceTests` +5, including the E27 key; `CreditCardValidatorTests` +7, −2; `InvariantNumberModelBinderTests` +2, −1 |
| `bf84881211` (test sources measured above) | 2,824 | 0 | 4 keys renamed: `CountryServiceTests` 1, `StateProvinceServiceTests` 1, `VendorServiceTests` 2 |
| Final QA remediation (working tree on `524cb53572`, which itself lists 2,824; `V/final-qa/tests/discovery-T0-vs-T.diff`) | 2,839 | +15 | `EncryptionServiceTests` +3; `SeoExtensionsTests` +12 |

The +16 is the culture-scope review (`fe3eaa3c9f`). The −41 is the net of `1e856df87d` (+7), `bc013dd876` (+4), `8f196e2164` (+1), `33fc47f4d4` (+13), `a45ea2a199` (−72) and `1a098531f3` (+6); `99f33c9b70`, `8c29c9a5c3` and `bf84881211` change no count. So 1,788 + 16 − 41 = 1,763 edge-case keys, and 2,849 + 16 − 41 = 2,824 keys in all, at `bf84881211`; with the final QA remediation's +15, the delivered tree has 1,778 edge-case keys and 2,839 keys in all. All 1,061 `P-1` keys are in every listing.

**Final QA remediation record (refine closing run).** Refine final QA, part 2 found that no edge-case key failed a salt generator returning zero bytes and that slug lowercasing was checked only under the host's culture. The two test methods added in response, 15 keys, were measured on the working tree over `524cb53572` before it was committed; every file named below is in `V/final-qa/tests/`. Each tree is a fresh archive outside the checkout (SDKs in `sdk.txt`):

| Tree | Made by | `dotnet --version` at its root | Use |
| --- | --- | --- | --- |
| T | `git archive 524cb53572`, then the working-tree `EncryptionServiceTests.cs` and `SeoExtensionsTests.cs`; it differs from T0 only in those two files (`T-vs-T0.txt`) | 10.0.405 | Discovery; `T-1`, `T-2`, `T-3` |
| T0 | `git archive 524cb53572` | 10.0.405 | Discovery |
| BH | `git archive "$BASE"`, then the working-tree content of the 33 paths of `git diff --name-only 6220929426 HEAD -- src/Tests` (`bh-files.txt`), each `cmp`-identical to it | 9.0.321 | `BH-1`, `BH-2`, `BH-3` |
| P | `git archive 6220929426caee28ce3b5dc841a7f395dc2e053c`, the tree before the edge-case tests | 10.0.405 | Discovery |
| M1, M2 | Copies of T, each with one production line changed (`mutants.diff`) | 10.0.405 | `M1-1`, `M2-1` |

Each tree built with `dotnet build src/Tests/Nop.Tests -nodeReuse:false -m:2`: exit 0, 0 errors (`build-<tree>.log`, `build-exits.txt`). Discovery ran `dotnet test src/Tests/Nop.Tests --no-build -nodeReuse:false --list-tests -- NUnit.DisplayName=FullName`, then the plain `--list-tests` as a count check, exit 0 everywhere (`<tree>-fullname.list`, `<tree>.list`, `list-exits.txt`). Each run used this invocation from its tree root through `run-fixtures.sh`, with `name` the run name; runs within a tree ran in sequence and the trees ran at the same time:

```sh
DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 CI=true MSBUILDDISABLENODEREUSE=1 dotnet test src/Tests/Nop.Tests --no-build -nodeReuse:false --filter "FullyQualifiedName~Nop.Tests.Nop.Services.Tests.Security.EncryptionServiceTests|FullyQualifiedName~Nop.Tests.Nop.Services.Tests.Seo.SeoExtensionsTests" --logger "trx;LogFileName=$name.trx" --logger "console;verbosity=normal" --results-directory "$V/final-qa/tests" --diag "$V/final-qa/tests/diag-$name.txt" > "$V/final-qa/tests/$name.log" 2>&1
```

Exit codes are in `exits.txt`; the testhost runtime is the "Runtime location" line of `diag-<run>.host.*.txt`; totals, keys and outcomes come from `<run>.trx` through `analyze.py`, whose output is `summary.txt`.

| Run | Tree | SDK | Testhost runtime | Exit | Total | Passed | Failed | Not executed |
| --- | --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| `T-1` | T | 10.0.405 | `Microsoft.NETCore.App/10.0.16` | 0 | 162 | 162 | 0 | 0 |
| `T-2` | T | 10.0.405 | `Microsoft.NETCore.App/10.0.16` | 0 | 162 | 162 | 0 | 0 |
| `T-3` | T | 10.0.405 | `Microsoft.NETCore.App/10.0.16` | 0 | 162 | 162 | 0 | 0 |
| `BH-1` | BH | 9.0.321 | `Microsoft.NETCore.App/9.0.23` | 0 | 162 | 162 | 0 | 0 |
| `BH-2` | BH | 9.0.321 | `Microsoft.NETCore.App/9.0.23` | 0 | 162 | 162 | 0 | 0 |
| `BH-3` | BH | 9.0.321 | `Microsoft.NETCore.App/9.0.23` | 0 | 162 | 162 | 0 | 0 |
| `M1-1` | M1 | 10.0.405 | `Microsoft.NETCore.App/10.0.16` | 1 | 162 | 159 | 3 | 0 |
| `M2-1` | M2 | 10.0.405 | `Microsoft.NETCore.App/10.0.16` | 1 | 162 | 158 | 4 | 0 |

| Check | Result |
| --- | --- |
| Discovery | T 2,839 keys, T0 2,824 and P 1,061, none duplicated. T0 to T adds 15 keys and removes none: `EncryptionServiceTests` 3, `SeoExtensionsTests` 12 (`discovery-T0-vs-T.diff`). T0's per-area counts equal the delivered-tree record's (`methods.txt`) |
| Added methods | `EncryptionServiceTests.CreateSaltKeyOfAtLeastSixteenBytesReturnsDistinctNonZeroSalts` (16, 32, 64 bytes): two decoded salts differ and the first is not all zeros. Neither it nor the next method exists at `524cb53572`, `6220929426` or `BASE` (`method-novelty.txt`) |
| Added methods, continued | `SeoExtensionsTests.ShouldApplyCharacterRulesToNonWesternNameUnderTurkishCulture`, under `[SetCulture("tr-TR")]`, runs the existing `İstanbul` and `kapı` rows with their expected slugs, plus `ISTANBUL`, expecting `istanbul` under all four flag combinations |
| Key integrity | Every run: 162 results, 162 definitions, 162 distinct keys; one key set across all eight runs |
| Classification (decision I3) | The 15 added keys: 15 P (passed in all three T and three BH runs); 0 H, 0 D, 0 F. The other 147 keys of both fixtures passed in all six runs |
| Salt mutant (`M1-1`) | `provider.GetBytes(buff);` deleted from `EncryptionService.CreateSaltKey`, leaving salts all zeros: exactly the 3 salt keys fail ("Did not expect collections {0x00, …} and {0x00, …} to be equal."); every other key passes |
| Lowercasing mutant (`M2-1`) | `ToLowerInvariant()` changed to `ToLower()` in `UrlRecordService.GetSeNameAsync`, host locale POSIX: 4 keys fail, the `İstanbul` and `ISTANBUL` rows without non-Western conversion; the 80 earlier `SeoExtensionsTests` keys pass, as refine final QA, part 2 found |
| Edge-case keys and methods | 1,778 edge-case keys (T keys absent from P) on 677 distinct class and method pairs, none existing at `6220929426` (`methods.py`, `methods.txt`): `EncryptionServiceTests` 67, `SeoExtensionsTests` 86; `Nop.Services.Tests` 1,342 keys, 917 new |
| Test-source integrity | Against `524cb53572`: two insertion-only hunks, 30 added and 0 removed lines; no added `[Ignore]`, `[Explicit]`, `[Retry]`, `[Timeout]`, `Assert.Ignore`, `Assert.Inconclusive` or comment (`integrity.txt`). Against `6220929426`: E6 |
| Delivered totals | 2,839 keys. Target: 2,819 passed, 12 failed (the 12 H keys above), 8 not executed. Paired `BASE`: 2,831 passed, 8 not executed |
| Basis of the delivered totals | The delivered-tree record's full-suite runs (`V/remeasure/tests/T-{1,2,3}.trx`, `BH-{1,2,3}.trx`) for the unchanged 2,824 keys, plus these fixture runs for the 15 added keys; no full-suite run followed the remediation |

### E14 Build warnings (SC2)

Claim: both Release solution builds exit 0 with 0 errors; five warning categories are new. Source: remediation run on exports of `BASE` and delivered commit `1008bcdec3501e8930777892bcce4898bd986110`; `sdk.txt`, `steps.txt`, `build.log`, `warnings.log` and `build-detailed.log` in each of `X/out-t9/` and `X/out-t10/`; recount in `X/w/G1/recount.txt`.

**Release compile (remediation run).** From each exported tree, with `OUT` set to the absolute path of its evidence directory:

```sh
dotnet build src/NopCommerce.sln -c Release --no-incremental -nodeReuse:false \
  -flp1:"WarningsOnly;NoSummary;LogFile=$OUT/warnings.log" \
  -flp2:"Verbosity=detailed;LogFile=$OUT/build-detailed.log"
```

| Snapshot | SDK | Build exit | Errors | MSBuild warnings |
| --- | --- | --- | --- | --- |
| `BASE` (`X/out-t9/`) | 9.0.321 | 0 | 0 | 3 |
| Delivered (`X/out-t10/`) | 10.0.405 | 0 | 0 | 54 |
| Delivered with the edge-case tests (refine run, `Y/build.log`) | 10.0.405 | 0 | 0 | 54 |

See E5 for helper execution evidence and E15 for physical pruning results.

**Warning counts (remediation run, full-line rule).** Only identical full lines in the warnings-only logs are deduplicated; different contexts at the same location remain separate. The baseline has 3 distinct lines and the target has 54. The refine run's 54 lines (`Y/warnings.log`) match the target column by code and by project; the edge-case tests add no warning.

| Code | Baseline | Target | Origin |
| --- | --- | --- | --- |
| ASPDEPR005 forwarded-header `KnownNetworks`/`IPNetwork` obsolete | 0 | 4 | SDK (ASP.NET Core 10) |
| ASPDEPR006 `IActionContextAccessor` obsolete | 0 | 23 | SDK (ASP.NET Core 10) |
| CA2024 `EndOfStream` in async method | 0 | 5 | SDK analyzers |
| CS0108 member hides inherited member | 1 | 1 | Unchanged |
| CS0618 obsolete System.Linq.Async methods | 0 | 19 | Package (System.Linq.Async 7.0.0) |
| CS1998 async method without await | 2 | 0 | SDK (no longer reported) |
| NU1510 framework-supplied package reference | 0 | 2 | SDK (System.Net.NameResolution) |
| ASPDEPR003 Razor runtime compilation obsolete | 0 | 0 | Not emitted: the host calls the extension method, not the obsolete type |

| Code | Project: baseline → target |
| --- | --- |
| ASPDEPR005 | Nop.Web.Framework 0→4 |
| ASPDEPR006 | Nop.Core 0→2; Nop.Services 0→8; Nop.Tests 0→1; Nop.Web.Framework 0→8; Nop.Web 0→4 |
| CA2024 | Nop.Services 0→5 |
| CS0108 | Nop.Services 1→1 |
| CS0618 | Nop.Data 0→13; Nop.Plugin.Tax.Avalara 0→2; Nop.Services 0→2; Nop.Web 0→2 |
| CS1998 | Nop.Plugin.Misc.RFQ 1→0; Nop.Tests 1→0 |
| NU1510 | Nop.Data 0→2 (one solution-context line and one project-context line) |

**R7, normalized.** The earlier comparison (`E/warnings-r1.log`, `E/warnings-r7.log`, `E/warnings-compare.txt`) reported 3 baseline and 53 target warnings after removing MSBuild node prefixes and project-context suffixes and merging the two NU1510 emissions for Nop.Data. The MSBuild summaries reported 3 and 54.

The original R1 and R7 warning logs are unavailable to this pass. Exact full-line counts by code and by code and project were not re-derived for those runs and remain unverified. The full-line tables above come from fresh Release builds of the same two snapshots in the remediation run, not from the historical logs.

SC2a: met (exit 0, 0 errors; confirmed in the remediation run). SC2b: not met (new categories ASPDEPR005, ASPDEPR006, CA2024, CS0618, NU1510, unchanged by the recount). Diagnostic check of target warnings against `git diff "$BASE" -U0` hunks: none on a changed line; NU1510 is reported on `Nop.Data.csproj`, a changed file, but concerns its unchanged `System.Net.NameResolution` reference.

### E15 Publish and plugin inventory (SC4 halt)

Claim: the Release publish has the expected host and plugin layout and no duplicate host assemblies; the remediation run found that all five copy-local plugins miss the physical dependency requirement. Source: `dotnet publish src/Presentation/Nop.Web/Nop.Web.csproj -c Release -o E/publish10` straight after the R7 build (exit 0); `E/publish9` from R1; `E/sc4.txt`; `E/hostdlls-r1.txt` (439 names), `E/hostdlls-r7.txt` (447 names).

| Check | Result |
| --- | --- |
| `Nop.Web.runtimeconfig.json` | `tfm` net10.0; Microsoft.NETCore.App and Microsoft.AspNetCore.App 10.0.0; `System.GC.Server` false; `System.GC.Concurrent` false |
| Plugin folders | 27 plugin folders plus `Uploaded` (placeholder only); each main `Nop.Plugin.*.dll` targets .NETCoreApp,Version=v10.0 |
| NopClear | Host output: `bin/Release/net10.0/`; helper execution: see E5. |
| Pruning | No plugin DLL shares a name with a host build-output DLL |
| Required dependencies | Not met: each copy-local plugin lacks one required runtime DLL (remediation run below). The other 22 folders hold their main assembly |
| Difference from `E/publish9` | No plugin DLL paths added or removed (38 paths on both sides); the host build no longer ships the Pkcs runtime DLL, so the plugin requirement changes even though the plugin file lists do not |
| Explained difference | BASE's host shipped Pkcs 9.0.4. Target conflict resolution picks the ASP.NET Core 10.0.16 shared framework's Pkcs assembly (10.0.0.0) over package 9.0.21. The target publish holds a reference copy under `refs/`, not the required runtime DLL |
| Hosting settings | `Nop.Web.csproj` unchanged: InProcess hosting (line 16), `RazorCompileOnPublish` false (line 18), server and concurrent GC false (lines 99, 112) |

Remediation run (same delivered snapshot as the R7 publish). Source: `X/out-t{9,10}/assets/`, `hostdlls.txt`, `steps.txt` and `build-detailed.log` in those output directories; `X/publish-t9/`, `X/publish-t10/`; full inventories and metadata in `X/w/G2b/sc4.txt` and `X/w/G2b/sc4-metadata.txt`. Counts are distinct DLL filenames from each plugin's own restore target and package `runtime` entries, excluding `_._`, `runtimes/`, `ref/` and names shipped by that side's host build. Presence is checked in each plugin's publish folder.

| Copy-local plugin | BASE required | BASE present | BASE missing (DLL; package version) | Target required | Target present | Target missing (DLL; package version) |
| --- | ---: | ---: | --- | ---: | ---: | --- |
| ExternalAuth.Facebook | 1 | 1 | — | 2 | 1 | `System.Security.Cryptography.Pkcs.dll`; System.Security.Cryptography.Pkcs 9.0.21 |
| Misc.AzureBlob | 3 | 3 | — | 4 | 3 | `System.Security.Cryptography.Pkcs.dll`; System.Security.Cryptography.Pkcs 9.0.21 |
| Misc.Brevo | 5 | 4 | `System.Private.DataContractSerialization.dll`; System.Private.DataContractSerialization 4.1.1 | 5 | 4 | `System.Security.Cryptography.Pkcs.dll`; System.Security.Cryptography.Pkcs 9.0.21 |
| MultiFactorAuth.GoogleAuthenticator | 2 | 2 | — | 3 | 2 | `System.Security.Cryptography.Pkcs.dll`; System.Security.Cryptography.Pkcs 9.0.21 |
| Tax.Avalara | 1 | 1 | — | 2 | 1 | `System.Security.Cryptography.Pkcs.dll`; System.Security.Cryptography.Pkcs 9.0.21 |

The BASE shared .NET runtime supplies Brevo's missing serialization assembly, and that package runtime asset is absent from Brevo's target restore graph. The target Pkcs entry is `lib/net9.0/System.Security.Cryptography.Pkcs.dll`: neither of the asset-path exclusions applies.

| Remediation check | Target result |
| --- | --- |
| Release publish and runtimeconfig | Exit 0; `net10.0`, both frameworks 10.0.0, both GC flags false |
| Plugin layout and metadata | 27 folders plus `Uploaded`; all 27 main assembly attributes read `.NETCoreApp,Version=v10.0` |
| Pruning | 0 plugin DLL filename matches against 447 host DLL names; see E5 for helper execution evidence |
| Plugin loading | H10 maps all 27 main plugin DLLs and has 27 installed plugins, none pending (`X/w/G2b/sc4-runtime.txt`); E18 records no plugin-load warning |
| SC4 verdict | Not met (halt). Pkcs is available from the shared framework at runtime, but that does not satisfy the physical dependency requirement |

**Halt: SC4 physical dependency closure.** The audits found 11 of 16 required plugin-file entries; fresh closing verification reproduced the omission after a clean build and publish. The Pkcs 9.0.21 runtime asset listed above is absent from all five plugin publish folders and the host build. SDK conflict resolution selected shared-framework assembly 10.0.0.0 over package assembly 9.0.0.0, leaving only a `refs/` copy in the publish. Source: final acceptance QA, build/publish part 2 (`sc4-paired.txt` and `pkcs-conflicts10.txt` in that part's evidence); fresh closing verification, part 2 (`audit-r7.txt` in that part's evidence).

**Decision required.** No packaging change was tried or applied: all are outside the allow-list. Authorise an amendment that retains the selected Pkcs runtime asset in all five copy-local outputs without reintroducing duplicate host assemblies, then repeat the closure audit for all five; or leave SC4 not met.

**Conditional publish failure (pre-existing).** A publish fails with `MSB3030`, leaving partial output, when a plugin folder already holds a host-named DLL at publish start, because the publish's own build prunes the listed file before the copy. Seeded on both runtimes (SDK 10.0.405, runtime 10.0.16; SDK 9.0.321, runtime 9.0.23), the publish exited 1; republishing into a fresh empty directory exited 0 with each side's expected runtimeconfig, 27 plugin folders plus `Uploaded` and every main plugin assembly. Unseeded publishes straight after the build exited 0, apart from one refine final QA run after a capped parallel build. Mechanism, recovery and evidence: E21, Build and test (12 of 12).

### E16 Plugin-binary compatibility (halt)

Claim: one compiled signature changed and breaks .NET 9-compiled callers; no in-scope remedy exists. Source: System.Reflection.Metadata listing of public and protected types, base types, interfaces, methods and fields, with each referenced type qualified by its defining assembly (`E/meta/*.r1.txt`, `E/meta/*.r7.txt`); probe `E/probe/host9.txt`, `E/probe/host10.txt`; declaration `src/Libraries/Nop.Data/Extensions/AsyncIEnumerableExtensions.cs:195`.

| Assembly | Listed lines R1 / R7 | Differences |
| --- | --- | --- |
| Nop.Core | 5,680 / 5,680 | 0 |
| Nop.Data | 1,024 / 1,024 | 1 member |
| Nop.Services | 7,912 / 7,912 | 0 |
| Nop.Web.Framework | 2,589 / 2,589 | 0 |
| Nop.Web | 28,660 / 28,660 | 0 |

Differing member: `AsyncIEnumerableExtensions.OrderByDescendingAwait<TSource,TKey>` returns ``[System.Linq.Async]System.Linq.IOrderedAsyncEnumerable`1`` at `BASE` and ``[System.Linq.AsyncEnumerable]System.Linq.IOrderedAsyncEnumerable`1`` now.

Probe library built once with SDK 9.0.321 for net9.0 against the R1 `Nop.Data` and System.Linq.Async 6.0.3 (SHA-256 `e8e5d1df92c812f856de83887fb5de07357ac8c916b869e066758f46f8d1d694`), loaded unchanged with `Assembly.LoadFrom` by two hosts:

| Call | net9.0 host, .NET 9.0.23, R1 assemblies | net10.0 host, .NET 10.0.16, R7 assemblies |
| --- | --- | --- |
| Changed wrapper `OrderByDescendingAwait` | OK (3,2,1) | `MissingMethodException`: method not found ``IOrderedAsyncEnumerable`1<!!0> System.Linq.AsyncIEnumerableExtensions.OrderByDescendingAwait(...)`` |
| Unchanged wrapper `SelectAwait` | OK (20,30,10) | OK (20,30,10) |
| Direct System.Linq.Async `OrderByDescendingAwait` | OK (3,2,1) | OK (3,2,1) |
| Resolved assemblies | Nop.Data 4.90.0.0 and System.Linq.Async 6.0.0.0 from the R1 build | Nop.Data 4.90.0.0 and System.Linq.Async 7.0.0.0 from the R7 build; System.Linq.AsyncEnumerable 10.0.0.0 from the shared framework |

Forwarding: neither System.Linq.Async 6.0.3 nor 7.0.0 (`lib`) has a type forwarder; both define their own ``System.Linq.IOrderedAsyncEnumerable`1``, and both expose the same 386 public `System.Linq.AsyncEnumerable` method signatures. Remedy analysis: the 7.0.0 reference assembly for net10.0 exposes only the framework's ordered-sequence type, so no declaration in `Nop.Data` can return the old type without an alias to the implementation assembly, which would break every net10.0 caller; keeping 6.0.3 fails with CS0433. Not compared and therefore not cleared: custom attributes (including `[Obsolete]`), constant and default-parameter values, generic parameter constraints, property and event declarations beyond their accessor methods, and assembly-level metadata such as referenced assembly versions.

The fresh closing verification, part 2, reproduced `MissingMethodException` on .NET 10.0.16, with both controls unchanged (`20,30,10` and `3,2,1` on both runtimes) and the same return-type move from `[System.Linq.Async]` to `[System.Linq.AsyncEnumerable]` without a forwarder (`host9.log`, `host10.log`, `Nop.Data.diff` and `async.diff` in that part's evidence).

#### MemberReference check (remediation run)

Source: System.Reflection.Metadata reader in `X/w/G1/MetadataProbe/`; raw counts, tokens, IL offsets and DLL hashes in `X/w/G1/memberreferences.txt`. The reader inspected both Release sets (`X/out-t9/rel/` and `X/out-t10/rel/`, E14), without loading the assemblies.

| DLL | `System.Linq.AsyncEnumerable` | `System.Linq.Async` (of which `AsyncEnumerableDeprecated`) | `System.Interactive.Async` | Legacy ordering in `System.Linq.Async` |
| --- | --- | --- | --- | --- |
| Nop.Data | 0 → 5 | 17 → 12 (0 → 12) | 0 → 0 | 1 → 0 (`OrderByDescendingAwait`) |
| Nop.Services | 0 → 10 | 14 → 3 (0 → 2) | 0 → 1 (`AsyncEnumerableEx.SumAsync`) | 1 → 0 (`ThenByAwait`) |
| Nop.Web | 0 → 8 | 9 → 1 (0 → 1) | 0 → 0 | 0 → 0 |

Counts are `BASE` → target and grouped by the assembly recorded in each MemberRef parent's resolution scope. The legacy ordering check covers `OrderByAwait`, `OrderByDescendingAwait`, `ThenByAwait` and `ThenByDescendingAwait`, including `WithCancellation` variants.

The Nop.Data wrapper MethodDef `0x0600001D` returns ``[System.Linq.Async]System.Linq.IOrderedAsyncEnumerable`1<!!0>`` at `BASE` and ``[System.Linq.AsyncEnumerable]System.Linq.IOrderedAsyncEnumerable`1<!!0>`` on the target.

| IL check | `BASE` | Target |
| --- | --- | --- |
| Wrapper ordering call | `IL_0007`: `[System.Linq.Async]AsyncEnumerable.OrderByDescendingAwait` | `IL_0020`: `[System.Linq.AsyncEnumerable]AsyncEnumerable.OrderByDescending` |
| `ProductModelFactory.PrepareProductTagListModelAsync` (`MoveNext`) | Wrapper `IL_00cf`; `[System.Linq.Async]AsyncEnumerable.ToListAsync` at `IL_00de` | Wrapper `IL_00cf`; `[System.Linq.AsyncEnumerable]AsyncEnumerable.ToListAsync` at `IL_00de` |
| `ShoppingCartController.UpdateCart` (`MoveNext`) | Wrapper `IL_043a`; `[System.Linq.Async]AsyncEnumerable.ToListAsync` at `IL_0449` | Wrapper `IL_043a`; `[System.Linq.AsyncEnumerable]AsyncEnumerable.ToListAsync` at `IL_0449` |

Both Web chains call `[Nop.Data]System.Linq.AsyncIEnumerableExtensions.OrderByDescendingAwait` on both snapshots, then materialize via `System.Linq.AsyncEnumerable.ToListAsync`. The CLR assembly for that materializer changes from the package to the framework. These bindings do not clear the binary incompatibility above.

Disposition: see the precompiled plugin binary compatibility halt in Open Items for the decision, and E30 before choosing the baseline.

### E17 Provider comparison (R7 measurement and fresh closing verification)

Claim: in historical R7, all three provider pairs differed only in ProductReview row counts. In fresh closing verification, SQL Server matched on all 143 row counts; MySQL and PostgreSQL differed only in ProductReview. The overall comparison is not identical as AAP 0.8.8 requires.

Source: historical R7 measured six fresh installations (`E/cmp/<label>/result.json`, `columns.txt`, `rowcounts.txt`, saved pages) from `E/publish9` and `E/publish10`. Fresh closing verification measured six new provider installations; see `pair-mssql.json`, `pair-mysql.json` and `pair-postgres.json` in QA closing part 3's evidence. Both runs paired baseline runtime 9.0.23 with target 10.0.16, with a fresh database per installation and the same image digest on both sides of each pair.

Tested images in both runs: SQL Server 2019 CU32 (`sha256:e3c2c8911e8f28802fc739927755be889bb28576442a639275f2cf6c4a3dce5e`), MySQL 26.10.0 (`sha256:93c94e990e630c23f5ad4858b2c0484db7679c931b5cde924783c0cdc312223e`) and PostgreSQL 19.0 (`sha256:4ea94de574c17f0372722806c949757050fbb1cd7648410fe45d6bba275cc00e`).

At the fresh closing verification, the floating tag `mysql:latest` resolved in the registry to `sha256:b2d806b60b499a55279a781a292f057263190c4a769e81cd18af013b31ebee92` (linux/amd64 child `sha256:62cd5fc0d9728037d615af48d90d3e3c01534d83ca9187a319964cfc501273c4`), not the tested server image. The SQL Server and PostgreSQL registry digests matched the tested images (QA closing part 3, F01; see `result.json` for each MySQL installation in that part's evidence).

Results without a run label apply to both runs. The fresh closing verification confirmed 146 tables and 1,292 columns per side on each provider.

| Compared | SQL Server | MySQL | PostgreSQL |
| --- | --- | --- | --- |
| Column shape (`information_schema.columns`: table, column, position, type, length, nullability) | Identical, 146 tables, 1,292 columns | Identical | Identical |
| Row counts, R7 (historical; 143 tables; `Log`, `ActivityLog`, `QueuedEmail` excluded) | Identical except ProductReview 31/37 | Identical except ProductReview 35/30 | Identical except ProductReview 34/31 |
| Row counts, fresh closing verification (143 tables; same exclusions) | 143/143 identical; ProductReview 32/32 | 142/143 identical; ProductReview 32/36 | 142/143 identical; ProductReview 35/34 |
| Installed plugins | 27 = 27 on both | Same | Same |
| Page identity checks (E18 list) | Identical | Identical | Identical |
| /notebooks names and prices | Identical, 6 products | Identical, 6 products | Identical, 6 products |
| /search/?q=apple names and prices | Identical, 3 products | Identical, 3 products | Identical, 3 products |
| Error-level log rows | 0 / 0 | 0 / 0 | 0 / 0 |

ProductReview diagnosis: the sample-data installer draws independently for each simple product and skips one of four outcomes, giving each a 75% chance of receiving a review (`src/Libraries/Nop.Services/Installation/InstallSampleData.Products.cs:407-418`). Baseline review counts for SQL Server, MySQL and PostgreSQL were 31, 35 and 34 in historical R7 and 32, 32 and 35 in fresh closing verification. Two of three closing pairs differ. The separate SC5 target installation had 34 reviews (QA closing part 3, F05), versus 32 for the matched SQL Server target. This is pre-existing variability, not a .NET 10 regression (E21). Target values on SQL Server: /notebooks Apple MacBook Pro $1,800.00, Asus Laptop $1,500.00, HP Envy 15.6-Inch Sleekbook $1,460.00, HP Spectre XT Pro UltraBook $1,350.00, Lenovo Thinkpad Carbon Laptop $1,360.00, Samsung Premium Ultrabook $1,590.00; search Apple MacBook Pro $1,800.00, Apple iCam $1,300.00, Apple iPhone 16 128GB $799.00. Unverified: upgrade migrations from databases of older versions, indexes, constraints and defaults, and query results beyond the exercised requests.

### E18 End-to-end startup (SC5)

Claim: the target publish installs, restarts, loads all plugins and serves storefront and admin on SQL Server. Source: `E/cmp/sc5_mssql10/` (result, host logs, saved bodies); host started from a copy of `E/publish10` with `ASPNETCORE_URLS=http://127.0.0.1:20400` and `InstallationConfig__DisabledPlugins=None`. First startup also persists that override in `App_Data/appsettings.json` (E21, Compose and installer).

| Check | Result |
| --- | --- |
| Runtime | R7 mapped `Microsoft.AspNetCore.App/10.0.16`, `Microsoft.NETCore.App/10.0.16`, `libicuuc` and `libSkiaSharp.so`. Remediation run: after storefront thumbnail requests, both hosts mapped `libSkiaSharp.so`; neither mapped `libHarfBuzzSharp.so`. HarfBuzzSharp runtime use is unverified (`X/w/G6/host-native-maps.txt`, E21). |
| Installation | R7 (historical): `POST /install` 200 in 47.7 s; restart script, no validation/setup errors, `sqlserver` settings persisted, 27 plugins queued. Fresh closing verification: 200 in 101.863 s (server 101,862 ms); same script and state. QA closing part 3 evidence: `verified-metrics.json`, `host1.log`. |
| Restart | SIGTERM, restart in the same directory; `GET /` 200; `PluginNamesToInstall` empty |
| Plugin state | 27 `InstalledPlugins` system names equal the 27 `plugin.json` system names |
| Admin sign-in | `POST /login` 302 to `/admin`; `GET /admin` 200, title "Dashboard / nopCommerce administration", heading equals resource `Admin.Dashboard` ("Dashboard") |
| Warnings page | `/Admin/Common/Warnings` 200 with heading "Warnings"; no assembly-collision, missing-main-assembly or incompatible-version text; the only advisory lists unused plugins, identical on .NET 9 |
| Home page | 200; `swiper nop-slider` markup from Swiper. Title "Your store. Home page title" combines the configured titles. The installed name "Your store name" is in the header, not the title; SC5 is not met. |
| Category page | `/computers` 200, heading "Computers" |
| Anonymous admin | `/admin` 302 to `/login` with `returnUrl` decoding to `/admin`; that page 200 with `Email` and `Password` fields |
| Plugin admin view | `/Admin/WidgetSwiper/Configure` 200 with the form posting to `WidgetSwiper/Configure` and the `ShowNavigation` field |
| Runtime view compilation | The Swiper publish folder ships five `.cshtml` views and no precompiled views assembly |
| Logs | Valid installation path only: 0 rows with `LogLevelId` 40 or more; no unhandled exception in the process log. For exceptions on pre-install antiforgery rejection, see E21 (Compose and installer). |
| Unverified | Avalara tax calls, Azure Blob storage, Brevo, Google Authenticator and Facebook login: plugins load but their features need external accounts |

### E19 Container (SC6)

Claim: R7 built the image, resolved the checked Alpine libraries, and served the installed store with ICU loaded and US-dollar prices. R7 did not capture build-linked base image digests. The remediation run recorded local cache keys for a separate build. Fresh closing verification (C7) linked both `FROM` digests to the tested image; they match the registry digests recorded below. Source: R7 `docker build --platform linux/amd64 --progress=plain --iidfile E/sc6/iid .` (`E/sc6/build.log`), `E/sc6/early-probe-2.txt`, `E/sc6/built-libcheck.txt`, `E/sc6/run/result.json`, `E/sc6/run/container.log`; remediation evidence under `X/sc6/` and `X/w/G6/`. Fresh closing verification: QA closing part 4, Closing Runs Matrix; `build.log`, `build-metadata.json`, `iid`, `image-identity.log`, `early-pull.log`, `early-lib.log`, `built-lib.log`, `web-before-restart.log`, `web-after-restart.log`, `sql-installed.log`, `home.html` and `home-result.log` in that part's evidence.

| Check | Result |
| --- | --- |
| Build (R7) | Target `linux/amd64`, exit 0, image `sha256:690efbf5b077b62074eab791c80df96bb1ebe71d406f9ab141a5010065420d68`; in-image solution build 0 errors |
| Base images (R7) | The R7 plain log did not print either `FROM` digest. Local-store digests (below) and the first six layers matching the local ASP.NET image corroborate the R7 runtime base but do not establish build provenance. |
| Platforms (remediation run) | Native build platform `linux/amd64` (first platform; `docker` driver, BuildKit v0.35.2, `X/sc6/buildx-inspect.txt`); daemon target `linux/amd64` (`X/sc6/target-platform.txt`). |
| Build (remediation run) | Clean archive of the delivered snapshot; `docker build --platform linux/amd64 --progress=plain --iidfile X/sc6/iid --metadata-file X/sc6/metadata.json -t <local tag> .`; exit 0, fully cached (`X/sc6/build.log`, `X/sc6/build-exit.txt`). |
| Image ID (remediation run) | `sha256:6e055a2ee999ecd833f3357379467ce312c30c1f2cc6531c6af2b195ea633c47` (`X/sc6/iid`); distinct from R7. |
| Build-linked SDK material (remediation run) | `sdk:10.0-alpine`, `sha256:a74441142f92782d3606336dc5ef41c4dae00a3aae98ee30950fbaff430609b5` (`X/sc6/metadata.json`, BuildKit provenance). |
| Build-linked runtime material (remediation run) | `aspnet:10.0-alpine`, `sha256:e3f0919762d96b1e85f09c3ac67bb56716f97c919e90bc6667b0a350f56e89ef` (`X/sc6/metadata.json`, BuildKit provenance). |
| Registry SDK metadata (remediation run) | Local repo digest and current registry manifest list: `sha256:044eb0d119adb0b9f8a2a9ad039742d61aa70ff17a8e9d67648464250da0193e`; `linux/amd64` child: `sha256:3ed389b7f22a334614d41972da79e3c924721630f7ce1c61a6fd850506071c99`. |
| Registry runtime metadata (remediation run) | Local repo digest and current registry manifest list: `sha256:9dd98219c969bce690111b002347724bbcb903c4604ec3bd09b452ed640b816a`; `linux/amd64` child: `sha256:01d37ca8bf9b6ab06a807f924bc1cd4fc3e2c09b1438a3d97fc87e407bbfde51`. |
| Digest relation (remediation run) | Each child config digest matches the local image ID. Hashing `moby.buildkit.local-image.v1:` plus each local rootfs chain ID reproduces both provenance materials (`X/w/G6/base-cache-key.txt`): local cache keys, not registry digests or evidence that either tag moved. |
| Registry verification (remediation run) | `docker buildx imagetools inspect --raw` resolved both lists and their children but returned `not found` for both material digests (`X/w/G6/base-digest-inspect.txt`, `X/w/G6/base-manifest-config.txt`). |
| Built-image libraries (remediation run) | Alpine release and all eight recorded package versions match R7. `ldd` exited 0 for each of the four shared objects, with all dependencies resolved (`X/w/G6/built-libcheck.txt`). The build reused cached package installs. |
| Built-image library check (R7) | Alpine 3.24.4; musl 1.2.6-r3; icu-libs and icu-data-full 78.1-r0; tiff 4.7.2-r0; libgdiplus 6.2-r1; libc-dev provided by musl-dev 1.2.6-r3; tzdata 2026f-r0; gcompat 1.1.0-r4; `ldd` on 4 shared objects of tiff and libgdiplus, 0 failures |
| Early probe (R7) | Four `apk add` calls exited 0; package versions and `ldd` results matched the built image. Only local-store digests matched. R7 lacks a build-linked runtime digest, so base equality was not established and the probe does not carry over. |
| Image behaviour (R7) | Entrypoint `dotnet Nop.Web.dll`, `ASPNETCORE_URLS=http://+:80`, port 80, `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false`, no `USER` (root), as before |
| Installed container (R7) | Install on SQL Server through the container network, `docker restart`, `GET /` 200, 27 plugins installed, queue empty |
| MySQL compose native AIO | Remediation run: default `mysql:latest` startup failed; InnoDB `io_setup()` returned `EAGAIN` with 65,410/65,536 host AIO slots used (`X/aio/aio.txt`, `X/aio/mysql.log`). QA passed on both snapshots only with `--innodb-use-native-aio=0`. Host limit, not .NET; native AIO unverified, compose unchanged. |
| Runtime and globalization (R7) | `/proc/1/maps`: Microsoft.AspNetCore.App and Microsoft.NETCore.App 10.0.16, `libicuuc.so.78.1`; home-page prices `$1,200.00`, `$1,800.00`, `$245.00`, `$25.00` |
| HarfBuzzSharp runtime use | The R7 map excerpt lists the shared frameworks and ICU; it does not show `libHarfBuzzSharp.so`. Remediation run: `ldd` resolves the shipped musl asset (`X/w/G6/container-native-assets.txt`), but does not show the application loading it. Runtime use remains unverified. |
| Page (R7) | `swiper nop-slider` markup and title "Your store. Home page title". The title omits the installed store name "Your store name"; SC6 is not met. |
| Build (fresh closing verification) | Clean context without generated `App_Data` settings or plugin state. Native `linux/amd64` builder (`docker` driver, BuildKit v0.35.2). `BUILDX_METADATA_PROVENANCE=max docker build --platform linux/amd64 --progress=plain --pull --iidfile <iidfile> --metadata-file <metadata-file> .` exited 0; solution build 0 errors. |
| Image ID (fresh closing verification) | `sha256:3022090114da606395db784642b5c21097a9af0ff5ece796e005c1db62e10382` matched the `iid` file, BuildKit export, image inspect and the image of the tested container before and after restart. |
| SDK base digest (fresh closing verification) | `sdk:10.0-alpine` `FROM` digest `sha256:044eb0d119adb0b9f8a2a9ad039742d61aa70ff17a8e9d67648464250da0193e`; `linux/amd64` child `sha256:3ed389b7f22a334614d41972da79e3c924721630f7ce1c61a6fd850506071c99`. The plain log and BuildKit provenance agree on the `FROM` digest. |
| Runtime base digest (fresh closing verification) | `aspnet:10.0-alpine` `FROM` digest `sha256:9dd98219c969bce690111b002347724bbcb903c4604ec3bd09b452ed640b816a`; `linux/amd64` child `sha256:01d37ca8bf9b6ab06a807f924bc1cd4fc3e2c09b1438a3d97fc87e407bbfde51`. The plain log and BuildKit provenance agree on the `FROM` digest. |
| Early probe carry-over (fresh closing verification) | Pulled the same runtime digest as the build. Four `apk add` exits 0; Alpine 3.24.4, package versions and all four normalized `ldd` outputs and exits match the built image. The probe supports this build. |
| Built-image libraries (fresh closing verification) | Alpine 3.24.4; musl/musl-dev 1.2.6-r3 (`libc-dev` provided by musl-dev); icu-libs and icu-data-full 78.1-r0; tiff 4.7.2-r0; libgdiplus 6.2-r1; tzdata 2026f-r0; gcompat 1.1.0-r4. `ldd`: `libgdiplus.so.0`, `libgdiplus.so.0.0.0`, `libtiff.so.6`, `libtiff.so.6.3.0` in `/usr/lib`; all resolved, exit 0 each, no loader errors. |
| Installed container (fresh closing verification) | SQL Server 2019 on a private network, container port 80. Sample-data `POST /install` returned 200 in 67.2 s with the restart marker. Restarted the same container; all 27 expected plugin names matched, queue empty. |
| Runtime and globalization (fresh closing verification) | `/proc/1/maps`: Microsoft.AspNetCore.App and Microsoft.NETCore.App 10.0.16, `libicuuc.so.78.1`. Home-page prices: `$1,200.00`, `$1,800.00`, `$245.00`, `$25.00`. |
| Page (fresh closing verification) | `GET /` 200 with `swiper nop-slider` markup and two slides. Title "Your store. Home page title" omits the installed name "Your store name", which appears in the footer and logo accessible name. SC6 is not met. |
| Log | Valid installation path only: no unhandled exception, `fail:` or Fontconfig line; 0 error-level log rows. For the separate pre-install antiforgery rejection, see E21 (Compose and installer); fresh closing verification, `web-negative.log`. |

### E20 Obsolete APIs left in place

Claim: these APIs are obsolete in .NET 10 but still work, and were left unchanged as non-blocking (plan decision D1). Source: E14 warning logs; code locations below.

| API | Location | Status |
| --- | --- | --- |
| Razor runtime compilation (ASPDEPR003) | `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/ServiceCollectionExtensions.cs:310` | Obsolete type in the 10.0.16 package; no warning emitted for the extension call; runtime compilation works (E18) |
| Forwarded headers `KnownNetworks` and `IPNetwork` (ASPDEPR005) | `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/ApplicationBuilderExtensions.cs:504,524,529` | Obsolete, functional; 4 warnings |
| `IActionContextAccessor` (ASPDEPR006) | Public `WebHelper` constructor `src/Libraries/Nop.Core/WebHelper.cs:33` and 11 further files | Obsolete, functional; 23 warnings; clearing it changes public constructors |
| System.Linq.Async 7.0.0 methods superseded by the framework (CS0618) | 19 call sites, 13 of them in `src/Libraries/Nop.Data/Extensions/AsyncIEnumerableExtensions.cs` | Obsolete, functional; only the ordering methods fail and were changed (E10) |

### E21 Pre-existing defects and smells (recorded, not fixed)

Claim: these defects predate the migration and are recorded under the scope rule instead of being fixed. Source: locations listed; this run, per-file migration work, paired acceptance QA load and concurrency runs, final acceptance QA (build and test part 1; SDK and installation configuration; running-application parts 1 and 2; UI and performance part 3), and fresh closing verification. Remediation run spot checks used fresh SQL Server installs with sample data on baseline 9.0.23 and target 10.0.16 (`X/w/P3/spot.py`, `X/w/P3/log-rows.txt`). The refine code review, refine QA and refine closing run supply the rows the refine paragraphs below name.

| Area | Item | Location |
| --- | --- | --- |
| Container (1 of 6) | `.dockerignore` excludes the browscap crawler-only file but not a generated `App_Data/appsettings.json` | `.dockerignore:168` |
| Container (2 of 6) | `.dockerignore` excludes all plugin output, so the image lacks the `Plugins/Uploaded` folder until runtime creates it | `.dockerignore:176` |
| Container (3 of 6) | The image and Compose web service run as root | `Dockerfile:35-54`; `docker-compose.yml:1-8`, `mysql-docker-compose.yml:1-8`, `postgresql-docker-compose.yml:1-8` |
| Container (4 of 6) | The image listens on port 80. Compose publishes `80:80` on all interfaces and has no health checks; `depends_on` orders startup without waiting for readiness. | `Dockerfile:51-52`; `docker-compose.yml:1-15`, `mysql-docker-compose.yml:1-14`, `postgresql-docker-compose.yml:1-14` |
| Container (5 of 6) | tiff and libgdiplus come from Alpine edge over plain HTTP with `--allow-untrusted` | `Dockerfile:43-44` |
| Container (6 of 6) | Build-context exclusions for `bin` and `obj` match only the root. Nested build output was sent to Docker, producing a 1.02 GB context on target and an 893 MB context on `BASE`. | `.dockerignore:19-20`; paired container checks |
| Packages (1 of 8) | Unused `Nito.AsyncEx.Coordination` 5.1.2 reference (no source use) | `src/Libraries/Nop.Core/Nop.Core.csproj:24` |
| Packages (2 of 8) | Deprecated `FluentValidation.AspNetCore` 11.3.0 | `src/Presentation/Nop.Web.Framework/Nop.Web.Framework.csproj:16` |
| Packages (3 of 8) | `MySqlConnector` 2.4.0: [GHSA-473q-m89c-ghf8](https://github.com/advisories/GHSA-473q-m89c-ghf8), Moderate (CVSS v4 6.9), fixed in 2.6.1. | `src/Libraries/Nop.Data/Nop.Data.csproj:19`; 32 projects in both audits. |
| Packages (4 of 8) | `AutoMapper` 14.0.0: [GHSA-rvv3-g6hj-g44x](https://github.com/advisories/GHSA-rvv3-g6hj-g44x) (CVE-2026-32933), [GHSA-gpwp-5797-mjff](https://github.com/advisories/GHSA-gpwp-5797-mjff) (CVE-2026-128081), [GHSA-6vhm-j9h7-f9gh](https://github.com/advisories/GHSA-6vhm-j9h7-f9gh) (CVE-2026-128082). All High (CVSS 7.5); 15.1.4 or 16.3.0 fixes all three. | `src/Libraries/Nop.Core/Nop.Core.csproj:16`; 33 projects in both audits. The first advisory was individually fixed in 15.1.1 and 16.1.1. |
| Packages (5 of 8) | The NU1901–NU1904 suppression also hides the transitive NuGet audit that .NET 10 performs | `src/Directory.Build.props:13` |
| Packages (6 of 8) | Redundant `System.Net.NameResolution` 4.3.0 reference (NU1510) | `src/Libraries/Nop.Data/Nop.Data.csproj:22` |
| Packages (7 of 8) | Unused `HarfBuzzSharp.NativeAssets.Linux` 8.3.1.1 reference. Both publishes ship identical native assets under `runtimes/`; neither ships `HarfBuzzSharp.dll` or `SkiaSharp.HarfBuzz.dll`. The native library was not mapped by either host (E18). | `src/Libraries/Nop.Services/Nop.Services.csproj:17-18` (unchanged from `BASE`); remediation run, `X/w/G6/host-native-assets.txt` |
| Packages (8 of 8) | Suppressed advisories: `System.Drawing.Common` 4.7.0 Critical, 31 projects (via EPPlus 4.5.3.3); `System.Security.Cryptography.Xml` 8.0.2, 12 High, 31→30 projects (via System.ServiceModel.Http 8.1.2); `MailKit` and `MimeKit` 4.13.0 Moderate, 31 projects each (MailKit directly referenced by Nop.Services, bringing MimeKit). | `dotnet list src/NopCommerce.sln package --vulnerable --include-transitive`: BASE→HEAD, 6 vulnerable versions retained, 9 removed, 0 introduced. Drawing: [GHSA-rxg9-xrhp-64gj](https://github.com/advisories/GHSA-rxg9-xrhp-64gj). MailKit: [GHSA-9j88-vvj5-vhgr](https://github.com/advisories/GHSA-9j88-vvj5-vhgr). MimeKit: [GHSA-g7hc-96xr-gvvx](https://github.com/advisories/GHSA-g7hc-96xr-gvvx). XML: [GHSA-37gx-xxp4-5rgx](https://github.com/advisories/GHSA-37gx-xxp4-5rgx), [GHSA-w3x6-4m5h-cxqf](https://github.com/advisories/GHSA-w3x6-4m5h-cxqf), [GHSA-cvvh-rhrc-wg4q](https://github.com/advisories/GHSA-cvvh-rhrc-wg4q), [GHSA-g8r8-53c2-pm3f](https://github.com/advisories/GHSA-g8r8-53c2-pm3f), [GHSA-23rf-6693-g89p](https://github.com/advisories/GHSA-23rf-6693-g89p), [GHSA-8q5v-6pqq-x66h](https://github.com/advisories/GHSA-8q5v-6pqq-x66h), [GHSA-mmjf-rqrv-855v](https://github.com/advisories/GHSA-mmjf-rqrv-855v), [GHSA-6588-8gv4-xfgh](https://github.com/advisories/GHSA-6588-8gv4-xfgh), [GHSA-r955-8q5j-3h83](https://github.com/advisories/GHSA-r955-8q5j-3h83), [GHSA-7hqp-7c5m-4vq6](https://github.com/advisories/GHSA-7hqp-7c5m-4vq6), [GHSA-vrv5-2jg9-4mmr](https://github.com/advisories/GHSA-vrv5-2jg9-4mmr), [GHSA-c399-9853-6jmj](https://github.com/advisories/GHSA-c399-9853-6jmj). |
| Build and test (1 of 12) | Dangling `Connections.resx` embedded-resource item; the file does not exist | `src/Tests/Nop.Tests/Nop.Tests.csproj:31-34` |
| Build and test (2 of 12) | Helper project has empty `ApplicationIcon` and `StartupObject` and repeats `ImplicitUsings` from the shared properties | `src/Build/src/ClearPluginAssemblies/ClearPluginAssemblies.csproj:6-8` |
| Build and test (3 of 12) | Pruning visits plugin roots and, only when locale folders are not preserved, their immediate subfolders. Host-named DLLs can remain under `runtimes/` (excluded from publish). | `src/Build/src/ClearPluginAssemblies/Program.cs:9-19` |
| Build and test (4 of 12) | Pruning deletes matching DLLs and PDBs plus fixed filenames, including `Nop.Web.exe` and `Nop.Web.exe.config`. Plugins referencing the web project can retain the extensionless Linux apphost and JSON files. | `src/Build/src/ClearPluginAssemblies/Program.cs:5,23-38`; remediation run, `X/w/G8a/helper-source.log` |
| Build and test (5 of 12) | Deprecated `PackageLicenseUrl` metadata in 33 `.csproj` files and the helper `.proj` (34 files total). | `src/Build/ClearPluginAssemblies.proj:8`; remediation run, `git grep -l '<PackageLicenseUrl' -- '*.csproj' '*.proj'` (`X/w/G8a/license-count.txt`) |
| Build and test (6 of 12) | Trailing whitespace and whitespace-only lines in the helper build file; a leading tab on line 13 and trailing spaces in all 24 plugin-authoring templates. | `src/Build/ClearPluginAssemblies.proj:8-10,14,17,20,22-23`; `src/Plugins/*/Notes.txt:10,13-14,20,31`, except `src/Plugins/Nop.Plugin.Payments.Manual/Notes.txt:10,13-14,19,30` (BASE and HEAD). |
| Build and test (7 of 12) | Formatter findings on query-expression indentation in the country and state services | `src/Libraries/Nop.Services/Directory/CountryService.cs`, `StateProvinceService.cs` |
| Build and test (8 of 12) | `Distributed_CanCancelAsync` failed in 2 of 25 `BASE` runs and 0 of 25 target runs in earlier paired verification. The heartbeat can read `Running` before cancellation, then overwrite `Canceled` and lose the cancellation. | `src/Libraries/Nop.Core/Caching/DistributedCacheLocker.cs:83-106,125-134`; `src/Tests/Nop.Tests/Nop.Core.Tests/Caching/LockerTests.cs:149-159`; remediation run: 0 failures in 25 isolated fixture runs per snapshot (`X/w/G8a/locker-summary.txt`) |
| Build and test (9 of 12) | A distributed-cache key's in-flight load stays until a thread-pool continuation removes it; immediate re-reads reuse it (rethrown failure, stale null, earlier value). Reproduced on both runtimes; four tests fail intermittently, three on both, `GetsLazily` only on `BASE` so far (below). | `src/Libraries/Nop.Core/Caching/DistributedCacheManager.cs:26,161-196` (reuse 171-172, removal 192-194); `src/Tests/Nop.Tests/Nop.Core.Tests/Caching/DistributedCacheManagerTests.cs:111-129,151-163,173-188,190-199` |
| Build and test (10 of 12) | The shared Redis test subscriber delivers every message to one process-wide handler list regardless of channel, never releases handlers and cannot unsubscribe, so the two baseline synchronization tests miss channel routing; edge-case tests use a per-test transport. | `src/Tests/Nop.Tests/Nop.Services.Tests/Caching/TestSubscriber.cs:8,66-72,90-101,118-121`; `TerstRedisConnectionWrapper.cs:18-28` (BASE and HEAD) |
| Build and test (11 of 12) | The distributed-cache test fixture's per-test cleanup clears the cache-key registry it shares with the test memory cache, whose entries survive, so later prefix removal misses them. Filtered runs pairing it with settings or localization fixtures fail (below). | `src/Tests/Nop.Tests/Nop.Core.Tests/Caching/DistributedCacheManagerTests.cs:30-34` (26-30 on BASE); `src/Libraries/Nop.Services/Caching/MemoryDistributedCacheManager.cs:26-32`; `src/Libraries/Nop.Core/Caching/DistributedCacheManager.cs:51-55`; `src/Libraries/Nop.Core/Caching/MemoryCacheManager.cs:37,60,263-267`; `src/Tests/Nop.Tests/BaseNopTest.cs:272,274,282` (BASE and HEAD); refine closing run (`V/summary-full.txt`) |
| Build and test (12 of 12) | Publishing fails (`MSB3030`) when a plugin folder holds a host-named DLL at publish start: the publish lists it, its own build prunes it, and the copy fails. Output is partial; republishing into a fresh directory succeeds. Same on both runtimes. | `src/Presentation/Nop.Web/Nop.Web.csproj:40` (publish list), `68-85` (pruning after build); `src/Build/ClearPluginAssemblies.proj:21` (BASE and HEAD); refine final QA, part 3 (in that part's evidence); refine closing run (`V/final-qa/summary.txt`); details below |
| Database (1 of 7) | In both MySQL installs, bounded `varchar` columns used `utf8mb3`. Saving an emoji in a product name or searching for one returned HTTP 500. | `src/Libraries/Nop.Data/Mapping/Builders/Catalog/ProductBuilder.cs:17-27`; `src/Libraries/Nop.Data/DataProviders/MySqlDataProvider.cs:81-95`; paired provider checks |
| Database (2 of 7) | Position sorting on PostgreSQL emitted no `ORDER BY` for the admin product grid or keyword search. Paging can skip or repeat products. | `src/Libraries/Nop.Services/Catalog/ProductExtensions.cs:62-69`; `src/Libraries/Nop.Services/Catalog/ProductService.cs:1126-1138`; paired provider checks |
| Database (3 of 7) | During a database outage, the error-handler pipeline itself fails; both host and container checks received an empty HTTP 500 instead of the friendly error page. | `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/ApplicationBuilderExtensions.cs:73-116`; paired provider and container checks |
| Database (4 of 7) | PostgreSQL keyword search with a NUL character returned HTTP 500 (`PostgresException` 22021). | `src/Libraries/Nop.Services/Catalog/ProductService.cs:883-914`; paired provider checks |
| Database (5 of 7) | Admin product pricing accepted negative prices and saved `1,5` as `15` in the tested culture. | `src/Presentation/Nop.Web.Framework/Mvc/ModelBinding/Binders/InvariantNumberModelBinder.cs:67-89`; `src/Presentation/Nop.Web/Areas/Admin/Validators/Catalog/ProductValidator.cs:12-32`; `src/Presentation/Nop.Web/Areas/Admin/Controllers/ProductController.cs:1216-1219`; paired provider checks |
| Database (6 of 7) | Sample-data installation adds product reviews by independent random draws, so ProductReview counts can differ between fresh installs on either runtime; the recorded counts did not match. | `src/Libraries/Nop.Services/Installation/InstallSampleData.Products.cs:407-418`; E17 |
| Database (7 of 7) | linq2db drops `StringComparer.InvariantCultureIgnoreCase` from `DeleteLocaleResourcesAsync(list)` and its sync twin. Matching follows collation: on PostgreSQL, upgrade cleanup leaves obsolete resources whose names differ in case (8→6 rows in the probe). SQL Server and MySQL case-insensitive collations mask it. | `src/Libraries/Nop.Services/Localization/LocalizationService.cs:882-889,896-901,912-916`; prefix overload unaffected. Identical on 9.0.23 and 10.0.16 in final acceptance QA, build and test part 1 (`pg-base.log`, `pg-head.log` in that part's evidence). |
| Compose and installer (1 of 6) | All three Compose files declare but do not mount `nopcommerce_data`. Bringing the stack down loses web `App_Data` and returns the store to installation. SQL Server has no volume mount either. | `docker-compose.yml:1-18`; `mysql-docker-compose.yml:1-17`; `postgresql-docker-compose.yml:1-17`; paired Compose checks |
| Compose and installer (2 of 6) | Pre-install `POST /install` missing the antiforgery field fails validation (400). Database-dependent handling fails: 302 to `/install`, three `fail:` entries (two unhandled), "The ConnectionString property has not been initialized." No database created; next GET 200; valid installation succeeded. | `src/Presentation/Nop.Web/Controllers/InstallController.cs:22,195-228`; `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/ApplicationBuilderExtensions.cs:73-116,206-217`; `src/Libraries/Nop.Data/Configuration/DataConfig.cs:14,20`. Fresh closing verification: identical on 9.0.23 and 10.0.16; SQL Server host and container also returned 302 with that message (container state unchanged). Paired Compose checks: subsequent PostgreSQL setup in-process failed with `function nextval(character) does not exist`. |
| Compose and installer (3 of 6) | The first application request after a PostgreSQL restart returned HTTP 500 in both Compose checks. Stale pooled connections are suspected, not confirmed. | `src/Libraries/Nop.Data/DataProviders/PostgreSqlDataProvider.cs:43-57`; paired Compose checks |
| Compose and installer (4 of 6) | With automatic restarts, MySQL repeatedly failed on the same partially initialized volume after initial setup failed. | `mysql-docker-compose.yml:9-14`; paired Compose checks |
| Compose and installer (5 of 6) | The installer rejected an invalid email but displayed an empty validation message. | `src/Presentation/Nop.Web/Validators/Install/InstallValidator.cs:13-15`; `src/Presentation/Nop.Web/Views/Install/Index.cshtml:46`; paired Compose checks |
| Compose and installer (6 of 6) | Before any install POST, first startup with `InstallationConfig__DisabledPlugins=None` writes `DisabledPlugins` as `"None"` into `App_Data/appsettings.json`. Removing the variable and restarting preserves the saved value rather than restoring the 25-plugin default. Compare defaults and overrides in fresh directories. | `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/ServiceCollectionExtensions.cs:79-85`; `src/Libraries/Nop.Core/Configuration/AppSettingsHelper.cs:44-65`; final acceptance QA, SDK and installation configuration (`seed10.json`, `seed9.json` in that part's evidence). Fresh closing verification: first GET `/install` and restart without the variable confirmed `"None"`; setup installed all 27 on 10.0.16 and 9.0.23. |
| Helper (1 of 7) | `NopClear` can report success without pruning: missing arguments or a non-directory output path return silently with exit 0 and no usage message; per-plugin I/O exceptions are swallowed. | `src/Build/ClearPluginAssemblies.proj:21`; `src/Build/src/ClearPluginAssemblies/Program.cs:44-48,52-60,83-98`; paired helper checks |
| Helper (2 of 7) | Path arguments are split without escaping the pipe, equals or semicolon delimiters. An equals sign can truncate a path, and trailing spaces in directory names are trimmed. | `src/Build/src/ClearPluginAssemblies/Program.cs:9,58-75`; paired helper checks |
| Helper (3 of 7) | Subfolder traversal follows symlinks and can remove matching files outside the plugin folder. | `src/Build/src/ClearPluginAssemblies/Program.cs:13-38`; paired helper checks |
| Helper (4 of 7) | A first run can leave an empty plugin root because the root is checked before its immediate subfolders; a second run removes it. | `src/Build/src/ClearPluginAssemblies/Program.cs:13-19,41-42`; paired helper checks |
| Helper (5 of 7) | A non-boolean `SaveLocalesFolders` value silently means false, allowing traversal into locale folders. | `src/Build/src/ClearPluginAssemblies/Program.cs:16-17,77-79`; paired helper checks |
| Helper (6 of 7) | No guard prevents `PluginPath` from containing the host output; pruning can delete the host's assemblies and symbols. | `src/Build/src/ClearPluginAssemblies/Program.cs:9-30,89-98`; paired helper checks |
| Helper (7 of 7) | `NopClear` interpolates build-path values into a shell command. Double quotes do not block all shell interpretation (CWE-78). This assumes trusted build paths and is not reachable through ordinary web requests. | `src/Build/ClearPluginAssemblies.proj:16-21` |
| Admin (1 of 7) | Both snapshots returned HTTP 500 for `length=0` on `POST /Admin/Log/LogList` and `POST /Admin/Product/ProductList`: model validation divided by zero in `BaseSearchModel.Page`. | `src/Presentation/Nop.Web/Areas/Admin/Controllers/LogController.cs:62-67`, `src/Presentation/Nop.Web/Areas/Admin/Controllers/ProductController.cs:974-979`; `src/Presentation/Nop.Web.Framework/Models/BaseSearchModel.cs:26,51`; paired admin checks and remediation run |
| Admin (2 of 7) | In the remediation run, the product grid returned HTTP 500 for `start=-15` on both hosts: SQL Server rejected the negative OFFSET. | `src/Presentation/Nop.Web.Framework/Models/BaseSearchModel.cs:26,46`; `src/Presentation/Nop.Web/Areas/Admin/Factories/ProductModelFactory.cs:780-789`; `src/Libraries/Nop.Data/Extensions/AsyncIQueryableExtensions.cs:666` |
| Admin (3 of 7) | The product grid does not cap `length` server-side. With `length=100000`, both hosts returned HTTP 200 with all 47 sample products in one page in the remediation run. | `src/Presentation/Nop.Web.Framework/Models/BaseSearchModel.cs:31`; `src/Presentation/Nop.Web/Areas/Admin/Factories/ProductModelFactory.cs:780-789` |
| Admin (4 of 7) | XML declares `encoding="utf-16"` but sends UTF-8, which strict parsers can reject. Remediation run: product export returned HTTP 200, `application/xml`, 111,250 bytes, no BOM on either host. | `src/Libraries/Nop.Services/ExportImport/ExportManager.cs:1009-1010,1143-1144,1241-1242,1793-1794,2158-2159` writes through `StringWriter`; admin controllers encode with `Encoding.UTF8.GetBytes`: `ProductController.cs:2777,2809`, `OrderController.cs:315,342`, `CustomerController.cs:1544,1571`, `CategoryController.cs:397`, `ManufacturerController.cs:385`. |
| Admin (5 of 7) | Abandoned exports and large grids keep running. Acceptance QA: 20 aborted XML exports used 7–12 s CPU per burst; zero SQL attention events. After timeouts, the backlog lasted minutes; the SqlClient pool reached 100 connections, then fell to 2–6. | `src/Presentation/Nop.Web/Areas/Admin/Controllers/ProductController.cs:974-979,2736-2777` does not pass cancellation to the grid or export. |
| Admin (6 of 7) | Acceptance QA: exporting 4,700 products allocated about 2.1 GB for a 7.5 MB XML file and about 4.7 GB for XLSX on both hosts. | `src/Libraries/Nop.Services/ExportImport/ExportManager.cs:1241-1244,1572,594-602`; the exports build the document or workbook in memory. |
| Admin (7 of 7) | Importing a newsletter subscriber list in which a new email appears twice, in any letter case, creates two subscriptions for the same store and type instead of one carrying the last row's values. Identical on both runtimes. | `src/Libraries/Nop.Services/ExportImport/ImportManager.cs:2714-2795`: lookup only in the list read at 2721 (2762-2765); inserts (2774-2784) never join it. `src/Libraries/Nop.Services/Messages/NewsLetterSubscriptionService.cs:72-85`; non-unique `src/Libraries/Nop.Data/Migrations/Installation/Indexes.cs:181-184`; refine review paired fixture runs (SDK 10.0.405 and 9.0.321) |
| Storefront (1 of 10) | A read-modify-write race loses quantities and creates duplicate lines despite 20 successful parallel adds for one guest. Lines/quantity (baseline; target): acceptance QA 11/14, 16/18; 3/5, 15/16. Remediation run: 2/7; 1/4. | `src/Libraries/Nop.Services/Orders/ShoppingCartService.cs:1580-1704`: find at 1620, update at 1646 or insert at 1704. |
| Storefront (2 of 10) | On both hosts, `pagenumber=2147483647` on the notebooks category and storefront search produced HTTP 500 in the remediation run: integer overflow yielded a negative SQL OFFSET. | `src/Libraries/Nop.Core/PagedList.cs:30`; `src/Libraries/Nop.Data/Extensions/AsyncIQueryableExtensions.cs:666`; `src/Presentation/Nop.Web/Factories/CatalogModelFactory.cs:799,945,1166,1473` |
| Storefront (3 of 10) | The home page renders every eligible `ShowOnHomepage` product without a cap. Acceptance QA: with 400 such products, home-page requests took over 60 s on both hosts. | `src/Libraries/Nop.Services/Catalog/ProductService.cs:531-543`; `src/Presentation/Nop.Web/Components/HomepageProductsViewComponent.cs:30-36` |
| Storefront (4 of 10) | Acceptance QA: on both hosts, overview cards kept old picture `alt` and `title` text after a rename. The fallback text is cached from the product name and not invalidated on product update. | `src/Presentation/Nop.Web/Factories/ProductModelFactory.cs:695,700-726`; `src/Presentation/Nop.Web/Infrastructure/Cache/ModelCacheEventConsumer.cs:303-311` |
| Storefront (5 of 10) | Each lookup opens an undisposed `DatabaseReader`; memory-mapped views keep the finalizer busy. Acceptance QA: about 12 lookups per request, each costing 1.2 ms CPU and two first-chance exceptions on both hosts. | `src/Libraries/Nop.Services/Directory/GeoLookupService.cs:44-60` |
| Storefront (6 of 10) | SQL Server distributed cache reads individual keys. Acceptance QA: a storefront search page showing 18 products issued 661 SQL statements cold and 500 warm on both hosts. | `src/Libraries/Nop.Core/Caching/DistributedCacheManager.cs:111-117,161-185,213-218`; `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/ServiceCollectionExtensions.cs:214-221` |
| Storefront (7 of 10) | Parallel duplicate `POST /checkout/OpcConfirmOrder` creates one order. The second response exposes the raw `AK_Order_OrderGuid` error to the shopper (CWE-209): PostgreSQL 23505 unique-constraint violation or SQL Server duplicate-key text. Both runtimes behaved identically on both providers. | `src/Libraries/Nop.Services/Orders/OrderProcessingService.cs:1605-1606`, `result.AddError(exc.Message)`; final acceptance QA, running-application part 1 (`checkout-net9-double.json`, `checkout-net10-double.json`, `checkout-pg9-double.json`, `checkout-pg10-double.json` in that part's evidence). |
| Storefront (8 of 10) | Non-interpolated route patterns use doubled braces. Estimate-shipping and checkout-attribute URLs contain literal `%7BProductId%3Amin(0)%7D` and `%7BisEditable%7D`, respectively. Values bind from the query string; `min(0)` never applies (`ProductId=-5` returns 200). Both endpoints work on both runtimes. | `src/Presentation/Nop.Web/Infrastructure/RouteProvider.cs:76,241`; final acceptance QA, running-application part 1 (`cart-ae.json` in that part's evidence). |
| Storefront (9 of 10) | `POST /cart` (`updatecart`) returns 404 (end of middleware pipeline) with `Accept-Encoding: identity` or `identity;q=1, *;q=0`; no header, `gzip`, `br` or `*` returns 200. `GET /cart`, login and admin grid POSTs are unaffected. Same on both runtimes; cause not isolated. | `src/Presentation/Nop.Web/Controllers/ShoppingCartController.cs:1215-1217`; `src/Presentation/Nop.Web.Framework/Controllers/FormValueRequiredAttribute.cs:52-95`; suspected compression/WebMarkupMin pipeline: `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/ApplicationBuilderExtensions.cs:224-231,547`. Remediation run: identity 404/gzip 200 with multipart and URL-encoded forms (`X/w/P3/spot.json`). Final acceptance QA, running-application part 2: URL-encoded 404 (`cart-*.json` in that part's evidence). |
| Storefront (10 of 10) | After an offline add-to-cart failure, the handler throws a TypeError reading `AjaxCartFailure` and leaves `loadWaiting` set. After reconnecting, retries send zero POSTs until a page reload clears the guard. Identical on both runtimes. | `src/Presentation/Nop.Web/wwwroot/js/public.ajaxcart.js:131,180-181`; final acceptance QA, UI and performance part 3 (`perf-product-offline.png`, `perf-product-base-offline.png`, `perf-product-cart-readback.png` in that part's evidence). |
| Libraries (1 of 7) | The card validator accepts non-ASCII decimal digits: any Basic Multilingual Plane decimal digit (one UTF-16 code unit) passes, so 16-digit Arabic-Indic and fullwidth numbers whose checksum over code-point offsets ends in 0 are accepted (CWE-20). Supplementary-plane digits are rejected. | `src/Presentation/Nop.Web.Framework/Validators/CreditCardPropertyValidator.cs:31-36` (per-`char` loop at 31, `char.IsDigit` at 33, offset at 36; unchanged from `BASE`); refine code review, card-validator part (independent re-implementation in that part's evidence). |
| Libraries (2 of 7) | Assembly lookup by simple name is nondeterministic: the fallback takes the first name in an unordered map that starts with the requested one, so `Nop.Web` returned `Nop.Web.Framework` in 1 of 6 runs on 10.0.16 and 2 of 6 on 9.0.23. | `src/Libraries/Nop.Core/Infrastructure/WebAppTypeFinder.cs:23,278`; refine QA, helper part (`probe-HP-3.log`, `probe-B-2.log`, `probe-B-6.log` in that part's evidence). Flaky on both runtimes (class F, E3): no deterministic test is possible. |
| Libraries (3 of 7) | A subscriber email over 255 characters is silently truncated to a different address with no exception: a 256-character address ending `.com` came back as 255 characters ending `.co`, still valid; a 300-character one came back as 255 ending `dddddd`. | `src/Libraries/Nop.Core/CommonHelper.cs:35-45` (truncation at 39, validation at 41); refine QA, helper part (`probe-email-HP.log`, `probe-email-B.log` in that part's evidence); identical on 9.0.23 and 10.0.16. Characterisation test: `CommonHelperEmailValidatorTests.WhenTheSubscriberEmailIsLongerThanTheMaximumAllowedLengthThenItShouldBeTruncated` (256- and 257-character rows); invert it when the defect is fixed. |
| Libraries (4 of 7) | Canonically equivalent names get different SEO slugs under the installed defaults (`ConvertNonWesternChars` false, `AllowUnicodeCharsInUrls` true): NFC `café` gives `café`, NFD gives `cafe`. With both false: `caf` and `cafe`; with conversion on, `cafe` for both. | `src/Libraries/Nop.Services/Seo/UrlRecordService.cs:1439-1455`; defaults `src/Libraries/Nop.Services/Installation/InstallRequiredData.cs:1328-1329`; refine QA, helper part (`probe-seo-HP.log`, `probe-seo-B.log` in that part's evidence); identical on both runtimes. |
| Libraries (5 of 7) | A negative cache time makes distributed `GetAsync` throw `ArgumentOutOfRangeException`: only zero means do-not-cache, so a negative relative expiration is built. `SetAsync` stores nothing; the memory cache returns the loaded value uncached. | `src/Libraries/Nop.Core/Caching/DistributedCacheManager.cs:81,179,243`; `src/Libraries/Nop.Core/Caching/MemoryCacheManager.cs:134-135`; refine QA, cache part (probes on 10.0.16 and 9.0.23 in that part's evidence). A distributed-cache test asserting the memory cache's behaviour fails on both runtimes (class D, E3), so it is recorded without a test. |
| Libraries (6 of 7) | The number binder lists big integers as supported but cannot build their fallback binder, so binding any big-integer field throws an argument error. No current model uses the type. Same on both runtimes. | `src/Presentation/Nop.Web.Framework/Mvc/ModelBinding/Binders/InvariantNumberModelBinderProvider.cs:15-19,45-46`; `src/Presentation/Nop.Web.Framework/Mvc/ModelBinding/Binders/InvariantNumberModelBinder.cs:22-24`; refine review paired fixture runs, three per side |
| Libraries (7 of 7) | The card-number check, used by Manual payments, accepts input of only dashes or dashes and spaces, such as `-` or `----`: separators are stripped after the blank check, and the empty remainder passes the checksum. Same on both runtimes. | `src/Presentation/Nop.Web.Framework/Validators/CreditCardPropertyValidator.cs:21-25,46`; `src/Plugins/Nop.Plugin.Payments.Manual/Validators/PaymentInfoValidator.cs:20`; refine review paired fixture runs, three per side |
| Documentation (1 of 3) | All 24 plugin templates say to replace the entire project file but omit `ProjectReference`. The template alone cannot compile code that uses host types; retain or restore the appropriate host-layer reference. | `src/Plugins/*/Notes.txt:6` (BASE and HEAD); compare `src/Plugins/Nop.Plugin.Payments.Manual/Nop.Plugin.Payments.Manual.csproj:48` (reference to `Nop.Web`) and `src/Plugins/Nop.Plugin.Payments.Manual/ManualPaymentProcessor.cs:12`. |
| Documentation (2 of 3) | `OrderByDescendingAwait` describes its source parameter as an async-enumerable sequence, but the receiver is `IEnumerable<TSource>`. | `src/Libraries/Nop.Data/Extensions/AsyncIEnumerableExtensions.cs:189,196` (BASE and HEAD). |
| Documentation (3 of 3) | `GetTableIdentAsync` documents a `null` result when no sequence value is obtained, but returns `1`. | `src/Tests/Nop.Tests/SqLiteNopDataProvider.cs:213,224` (HEAD); lines 213,223 on BASE. |

The paired audit found these vulnerable versions only on BASE: `Microsoft.IdentityModel.JsonWebTokens` 6.8.0, `SQLitePCLRaw.lib.e_sqlite3` 2.1.10, `System.Drawing.Common` 5.0.0, `System.Formats.Asn1` 5.0.0, `System.IdentityModel.Tokens.Jwt` 6.8.0, `System.Net.Http` 4.1.0 and 4.3.2, `System.Security.Cryptography.Pkcs` 9.0.4, and `System.Text.RegularExpressions` 4.3.0. `System.Security.Cryptography.Xml` 8.0.2 remained vulnerable in the upgrade but was no longer resolved by `Nop.Web`.

Refine run: the paired runs found no edge-case key that failed on both runtimes or varied between runs (class D or F, E13). A later paired edge case, a new subscriber repeated in one newsletter import, failed 3 of 3 on each runtime with two subscriptions created; its test was removed rather than committed, and the defect is recorded as Admin (7 of 7). The refine code review and refine QA recorded nine further pre-existing defects in code unchanged from `BASE`: Build and test (9 of 12) to (12 of 12) and Libraries (1 of 7) to (5 of 7). The refine QA reproduced each on both 9.0.23 and 10.0.16 except the card-validator, Redis test-subscriber and test-isolation rows, which come from code review, and the publish row, which refine final QA, part 3 found on two 10.0.16 snapshots; the refine closing run reproduced the test-isolation and publish rows on both (below). Values cited to a refine review or QA part are as that part reported them; its evidence lies outside the repository and is not re-derived here.

Build and test (9 of 12), failing runs observed by the refine QA directory and cache parts (in those parts' evidence): `SholdThrowsExceptionButNotCacheIt` 1 of 20 and 3 of 25 on `BASE`, 3 of 274 on the tree before the edge-case tests, 4 of 291 and 8 of 30 on the delivered tree; `CanGet`, with `CanGetAsObject` failing after it, 1 of 25 on `BASE` and 3 of 291 and 2 of 30 on the delivered tree; `GetsLazily` 1 of 25 on `BASE` and 0 of 30 on the delivered tree. A probe reading a key straight after a null load reused the stale null in 1,946 of 2,000 iterations on 10.0.16 and 1,964 of 2,000 on 9.0.23.

Build and test (11 of 12), refine closing run (in `V`): four `git archive` trees, `B` (`BASE`; SDK 9.0.321, testhost 9.0.23), `BH` (`BASE` with the 33 edge-case test files of `fe3eaa3c9f` copied in; SDK 9.0.321, testhost 9.0.23), `P` (`6220929426`, the tree before the edge-case tests; SDK 10.0.405, testhost 10.0.16) and `H` (`fe3eaa3c9f`; SDK 10.0.405, testhost 10.0.16). From each tree root, `dotnet test src/Tests/Nop.Tests -nodeReuse:false --filter "<filter>" --logger "trx;LogFileName=<tree>-<run>.trx" --logger "console;verbosity=normal" --results-directory V/tests --diag V/tests/diag-<tree>-<run>.txt` ran filter `A` (`FullyQualifiedName~Nop.Tests.Nop.Core.Tests.Caching.DistributedCacheManagerTests|FullyQualifiedName~Nop.Tests.Nop.Services.Tests.Configuration.SettingServiceTests`) and filter `B` (the same with `Nop.Tests.Nop.Services.Tests.Localization.LocalizationServiceTests` second) three times each, and each second fixture alone once. On `B` and `P`, every filter `A` run failed 3 of 20 keys: `SettingServiceTests.CanSaveSetting` (`Expected setting.ServerName to be "Ruby", but found <null>.`), `CanDeleteSetting` (`Expected setting.Username to be "admin", but found <null>.`) and `TestCrudAsync` (`System.NullReferenceException : Object reference not set to an instance of an object.`); every filter `B` run failed 1 of 19, `LocalizationServiceTests.AddOrUpdateLocaleResourceShouldApdateAllResorcesIfLangIdIsNull` (`Expected LocaleResourceConsumer.UpdateCount to be 6, but found 3.`); alone, the fixtures passed 8 of 8 and 7 of 7. On `BH` and `H`, every filter `A` run failed those three keys and the same 37 edge-case `SettingServiceTests` keys with identical messages (40 of 117 on `BH`; 41 of 117 on `H`, adding the E27 halt key, which also fails alone); every filter `B` run failed the same localization key, 1 of 105; alone, `SettingServiceTests` passed 68 of 68 on `BH` and 67 of 68 on `H` (only E27 failing), and `LocalizationServiceTests` 56 of 56 on both. Each tree's three runs per filter failed the same keys with the same messages. Full-suite runs pass every key this defect fails (E13), so their classification is unchanged. Source: `V/summary-full.txt` (per-run keys and messages, from `V/tests/<tree>-<run>.trx`), `V/tests/diag-<tree>-<run>.host.*.txt` (testhost runtime), `V/<tree>-sdk.txt` and `V/run-tree.sh`.

Build and test (12 of 12), mechanism: when publish starts, the web project lists every file under `Plugins/` for copying (excluding `runtimes/`, `ref/` and PDBs, but not `refs/`); publish then runs the build, whose `NopTarget` calls `NopClear` over every plugin folder, deleting host-named DLLs and PDBs in each plugin root and its immediate subfolders; the copy then cannot find the listed files. A later publish lists the folders after pruning and succeeds. The involved lines are identical on `BASE` and HEAD; the helper build file changed only its framework token. Refine final QA, part 3 (SDK 10.0.405, runtime 10.0.16; in that part's evidence): on `524cb53572`, a Release build with `-m:2` exited 0, but the host pruning step reused an earlier result that saw only Shipping.UPS, and the immediate publish exited 1 with 311 `MSB3030` errors for Shipping.UPS `refs` files (`build-detailed.log`, `publish.log`); an exact clean build and publish exited 0 (`publish-exact.log`); a seeded stale reference failed the publish on `524cb53572` and on `6220929426`, the tree before the edge-case tests (`head-stale-ref-publish.log`, `pre-stale-ref-publish.log`), and the next publish on `524cb53572` to a fresh directory exited 0 (`head-stale-ref-recovery.log`). Refine closing run (in `V/final-qa/`): `git archive` trees of `524cb53572` (SDK 10.0.405, runtime 10.0.16) and `BASE` (SDK 9.0.321, runtime 9.0.23), each built with `dotnet build src/NopCommerce.sln -c Release --no-incremental -nodeReuse:false -m:2` (exit 0) and published with `dotnet publish src/Presentation/Nop.Web/Nop.Web.csproj -c Release -o <fresh empty directory> -nodeReuse:false`. Unseeded, the publish exited 0 on both. After the host's `bin/Release/<tfm>/refs/System.Xml.ReaderWriter.dll` was copied into a newly created `Plugins/Shipping.UPS/refs/`, the publish exited 1 on both with one `MSB3030` naming that file, which the publish's own build had deleted with its folder. The failed output was partial, 1,547 of 4,983 files on HEAD and 1,553 of 4,982 on `BASE`, without the apphost or host `refs/`, yet held 27 plugin folders plus `Uploaded`, each with its main assembly. A further publish into a fresh directory exited 0 on both: `tfm` net10.0 or net9.0, both GC flags false, 27 plugin folders plus `Uploaded`, every main `Nop.Plugin.*.dll`, no host-named plugin DLL, and a file list identical to the unseeded publish. Recovery: discard the failed output, republish into a fresh empty directory and check the plugin inventory. Source: `V/final-qa/summary.txt`, `V/final-qa/{H,B}-publish-{clean,seeded,recovery}.log` with their `.exit` files, `V/final-qa/{H,B}-seed.txt` and `V/final-qa/publish-inventory.txt`.

Refine review: the separator-only rows `"-"`, `"----"` and `" - "` of `CreditCardValidatorTests.IsValidEdgeCaseTests` failed on both `BASE` (runtime 9.0.23) and the target (runtime 10.0.16) in every run, each expecting `false` and finding `true`, so they were removed and recorded as Libraries (7 of 7). Source: `dotnet test src/Tests/Nop.Tests --filter "FullyQualifiedName~Nop.Tests.Nop.Web.Tests.Public.Validators.CreditCardValidatorTests"`, three runs per side. The four big-integer keys of `InvariantNumberModelBinderTests`, `ShouldProvideInvariantNumberModelBinderForSupportedType(System.Numerics.BigInteger)`, `CanBindBigIntegerBeyondUInt64RangeThroughProvider("en-US")`, `CanBindBigIntegerBeyondUInt64RangeThroughProvider("de-DE")` and `ShouldRejectNonNumericBigIntegerThroughProviderFallback`, failed on both `BASE` (runtime 9.0.23) and the target (runtime 10.0.16) in every run with `ArgumentNullException` (parameter `globalizedBinder`), so they were removed and recorded as Libraries (6 of 7). Source: `dotnet test src/Tests/Nop.Tests --filter "FullyQualifiedName~Nop.Tests.Nop.Web.Tests.Mvc.ModelBinding.Binders.InvariantNumberModelBinderTests"`, three runs per side, the second and third on 21 of its cases. No other key added in the culture-scope review failed on both or varied between runs (E13).

### E22 Leftover references (SC3)

Claim: every match outside the report is intentional and listed below with its file, line and justification; matches inside it record old values, search patterns or the previous platform. Source: R7 `git grep --untracked -n -I` searches on the staged snapshot before and after the original report (`E/search/pre-*.txt`, `E/search/post-*.txt`, unavailable to this pass). The remediation-run re-audit repeated the same searches from the repository root on the revised working tree, using `-E` for the first two patterns below. This pass repeated all three from the repository root on the delivered working tree, after the last edit to the project guide, `blitzy/documentation/Project Guide - f545bdc6-825e-4598-8e38-25207ec9db7b.md` (ledger row 68; "guide" below).

| Search | Matches outside the report, this pass | Justification |
| --- | --- | --- |
| Exact tokens `net9\.0\|9\.0\.9` | 3, all in the guide (table below). The pre-report R7 search exited 1; the guide was added after R7 | Historical before-and-after version references in the tracked guide |
| Framework and package audit `net9\|9\.0\.[0-9]+\|9\.0-alpine` over `*.csproj`, `*.props`, `*.proj`, `*.targets`, `global.json`, `Dockerfile` and `*.runtimeconfig.json` | 1: `src/Libraries/Nop.Data/Nop.Data.csproj:20`, Npgsql 9.0.3 (unchanged from R7) | Kept under the third-party rule (E8) |
| Documentation pattern `\.NET 9` | 42: `README.md:13` (as in R7) and 41 guide lines (table below) | README product line: out of scope by plan; listed in Open Items. Guide lines: table below |

| Exact-token match outside the report | Content | Justification |
| --- | --- | --- |
| Guide line 75 | Section 2.1 package row: seven references moved from the old patch to 10.0.16 | Historical before-and-after version reference in the tracked guide |
| Guide line 479 | Appendix D target-framework row, before and after | Historical before-and-after version reference in the tracked guide |
| Guide line 484 | Appendix D Microsoft and System package row, before and after | Historical before-and-after version reference in the tracked guide |

| Documentation-pattern guide lines | Justification |
| --- | --- |
| 5, 240, 262, 288 | Migration scope and the previous runtime's support status |
| 29, 32, 63, 78, 81, 84, 115, 120, 126, 128, 130, 132, 146, 147, 150, 152, 153, 170, 172, 185, 202, 227, 275, 282, 284, 431 | Results, tests and measurements compared with the baseline runtime |
| 44, 83, 98, 186, 212, 235 | Plugins and binaries compiled for the previous runtime |
| 210, 233, 298, 505 | Keeping stores on, or reproducing, the baseline runtime |
| 473 | Pointer to the `README.md:13` product line |

Per-section counts of this report's own matches, this pass, from this command run at the repository root:

```sh
for p in 'net9\.0|9\.0\.9' '\.NET 9'; do echo "$p"; git grep --untracked -n -I -E "$p" -- NET10_UPGRADE_REPORT.md | cut -d: -f2 | awk 'NR==FNR{if(/^## /){n++;s[n]=FNR;h[n]=substr($0,4)};next}{for(i=n;i>0;i--)if($1>=s[i]){c[i]++;t++;break}}END{for(i=1;i<=n;i++)print "  " h[i] ": " c[i]+0; print "  total: " t+0}' NET10_UPGRADE_REPORT.md -; done
```

| Audit snapshot | Exact-token lines inside the report | Documentation-pattern lines inside the report |
| --- | --- | --- |
| R7 audit of the original report (reported) | Evidence Appendix 41; Glossary 1 (42 total) | At a Glance 1; Scope and Approach 1; Findings by topic 4; Open Items 3; Evidence Appendix 11 (20 total) |
| Remediation-run re-audit of the revised report | Evidence Appendix 79; Glossary 2 (81 total) | Scope and Approach 1; Findings by topic 2; Open Items 2; Evidence Appendix 11 (16 total) |
| This pass, delivered report | At a Glance 0; Scope and Approach 0; Findings by topic 0; Open Items 0; Evidence Appendix 80; Glossary 2 (82 total) | At a Glance 0; Scope and Approach 1; Findings by topic 2; Open Items 2; Evidence Appendix 14; Glossary 0 (19 total) |

SC3a (every match, wherever it occurs, is intentional and individually justified in the report): met. Each of the 3 exact-token matches outside this report has its own entry above, and this report's own matches are accounted for by section and count. Outside the report, the exact-token set differs from the R7 pre-report set (no match) only by these 3 guide lines, and the documentation-pattern set only by the 41 guide lines above; no code, build, container or plugin file holds an exact-token match. SC3b (no 9.0.x framework or package reference in the named file types): not met; one match, Npgsql 9.0.3 (E8). Helper binary: target framework v10.0 (E5).

### E23 Host and pipeline prerequisites

Claim: the migration-specific prerequisites apply to external environments; Kudu's existing tooling requirements still apply. The repository holds no pipeline to update. Source: repository root listing (no `.github/workflows`, Azure Pipelines, GitLab, Jenkins, AppVeyor, Travis or Bitbucket file); `Dockerfile:2` (`--platform=$BUILDPLATFORM`); `src/deploy.cmd:11–16,41–48,69–75`; `src/Presentation/Nop.Web/web.config`.

| Environment | Migration-specific prerequisite |
| --- | --- |
| Build machines and Kudu deployments | .NET SDK 10.0.100 or later |
| IIS hosts | ASP.NET Core 10 Hosting Bundle (`AspNetCoreModuleV2`, in-process hosting unchanged) |
| Image builds | Docker with BuildKit |
| Baseline reproduction only | .NET 9 SDK |

| Unchanged Kudu prerequisite | When required |
| --- | --- |
| Node.js on `PATH` | Always. The script fails when `where node` cannot find the executable. |
| npm for KuduSync installation | When `KUDU_SYNC_CMD` is unset. The script installs KuduSync with npm and fails if the install fails. |

### E24 Change ledger and changed-set checks

Claim: the delivered snapshot changes exactly the allow-listed files, the tracked project guide (added by commit `6220929426` before the refine) and the edge-case test files and test deltas a human refine directive authorised (E3), under which the report and the guide were then updated; each file has a scope category and reason; the changed-set, production-code, project-reference and protected-area checks below hold. Behaviour and binary-contract verdicts are in E1 (K1, K2). Source: R7 staged-snapshot checks `git diff --cached --name-status "$BASE"` (`E/changed-set.txt`) and `git diff --cached "$BASE" -U0`; fresh closing verification of the committed tree (Delivered tree row below); refine run `git diff --name-status "$BASE" HEAD` (`Y/changed-set.txt`) and `git diff 6220929426caee28ce3b5dc841a7f395dc2e053c HEAD -- src/Tests` (`Y/refine-test.diff`).

Categories: (a) code using an API whose behaviour changed in .NET 10; (b) build, dependency or environment configuration needed on .NET 10; (c) a dependent or test that stopped running because of (a) or (b). Human refine directive D1 (edge-case tests): test files a human review of this migration requested; they change no production code (E3).

| # | File | Category | Reason |
| --- | --- | --- | --- |
| 1 | Dockerfile | (b) | Build and runtime base images moved to the 10.0 Alpine line so the image builds and runs on .NET 10. |
| 2 | global.json | (b) | SDK pin moved to 10.0.100 so every build resolves a .NET 10 SDK; roll-forward settings unchanged. |
| 3 | src/Build/ClearPluginAssemblies.dll | (b) | Pruning helper rebuilt for .NET 10 from unchanged source so it runs where only the .NET 10 runtime exists. |
| 4 | src/Build/ClearPluginAssemblies.proj | (b) | Redeclared helper target framework moved to net10.0 so pruning compares against the .NET 10 host output. |
| 5 | src/Build/ClearPluginAssemblies.runtimeconfig.json | (b) | Helper runtime configuration moved to net10.0 and framework 10.0.0 so the helper starts on .NET 10. |
| 6 | src/Build/src/ClearPluginAssemblies/ClearPluginAssemblies.csproj | (b) | Helper source project retargeted to net10.0 so its rebuilt output targets .NET 10. |
| 7 | src/Directory.Build.props | (b) | Shared target framework moved to net10.0; LangVersion 13.0 added so linq2db 5.4.1 can translate the queries on .NET 10. |
| 8 | src/Libraries/Nop.Core/Nop.Core.csproj | (b) | Four packages joined patch 10.0.16; Azure.Identity forced to 1.17.1 (NU1605); System.Linq.Async forced to 7.0.0 (CS0433). |
| 9 | src/Libraries/Nop.Data/Extensions/AsyncIEnumerableExtensions.cs | (a) | System.Linq.Async ordering method fails to bind at runtime on net10.0; the framework overload is used instead. |
| 10 | src/Libraries/Nop.Data/Nop.Data.csproj | (b) | System.Configuration.ConfigurationManager joined patch 10.0.16; Microsoft.Data.SqlClient forced to 6.1.7 (NU1605). |
| 11 | src/Libraries/Nop.Services/Directory/CountryService.cs | (a) | System.Linq.Async ordering method fails to bind at runtime on net10.0; the framework overload is used instead. That overload still fails on a cold cache (halt, E25). |
| 12 | src/Libraries/Nop.Services/Directory/StateProvinceService.cs | (a) | System.Linq.Async ordering method fails to bind at runtime on net10.0; the framework overload is used instead. That overload still fails on a cold cache (halt, E25). |
| 13 | src/Plugins/Nop.Plugin.DiscountRules.CustomerRoles/Nop.Plugin.DiscountRules.CustomerRoles.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 14 | src/Plugins/Nop.Plugin.DiscountRules.CustomerRoles/Notes.txt | (b), in scope by the prompt | Plugin-authoring template shows net10.0, since a net9.0 plugin cannot reference the net10.0 host (NU1201). |
| 15 | src/Plugins/Nop.Plugin.ExchangeRate.EcbExchange/Nop.Plugin.ExchangeRate.EcbExchange.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 16 | src/Plugins/Nop.Plugin.ExchangeRate.EcbExchange/Notes.txt | (b), in scope by the prompt | Plugin-authoring template shows net10.0, since a net9.0 plugin cannot reference the net10.0 host (NU1201). |
| 17 | src/Plugins/Nop.Plugin.ExternalAuth.Facebook/Nop.Plugin.ExternalAuth.Facebook.csproj | (b) | Redeclared plugin target framework moved to net10.0; Microsoft.AspNetCore.Authentication.Facebook joined patch 10.0.16. |
| 18 | src/Plugins/Nop.Plugin.ExternalAuth.Facebook/Notes.txt | (b), in scope by the prompt | Plugin-authoring template shows net10.0, since a net9.0 plugin cannot reference the net10.0 host (NU1201). |
| 19 | src/Plugins/Nop.Plugin.Misc.AzureBlob/Nop.Plugin.Misc.AzureBlob.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 20 | src/Plugins/Nop.Plugin.Misc.Brevo/Nop.Plugin.Misc.Brevo.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 21 | src/Plugins/Nop.Plugin.Misc.Brevo/Notes.txt | (b), in scope by the prompt | Plugin-authoring template shows net10.0, since a net9.0 plugin cannot reference the net10.0 host (NU1201). |
| 22 | src/Plugins/Nop.Plugin.Misc.CloudflareImages/Nop.Plugin.Misc.CloudflareImages.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 23 | src/Plugins/Nop.Plugin.Misc.Dynamics365/Nop.Plugin.Misc.Dynamics365.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 24 | src/Plugins/Nop.Plugin.Misc.Dynamics365/Notes.txt | (b), in scope by the prompt | Plugin-authoring template shows net10.0, since a net9.0 plugin cannot reference the net10.0 host (NU1201). |
| 25 | src/Plugins/Nop.Plugin.Misc.NopMobileApp/Nop.Plugin.Misc.NopMobileApp.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 26 | src/Plugins/Nop.Plugin.Misc.NopMobileApp/Notes.txt | (b), in scope by the prompt | Plugin-authoring template shows net10.0, since a net9.0 plugin cannot reference the net10.0 host (NU1201). |
| 27 | src/Plugins/Nop.Plugin.Misc.OmnibusDirective/Nop.Plugin.Misc.OmnibusDirective.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 28 | src/Plugins/Nop.Plugin.Misc.OmnibusDirective/Notes.txt | (b), in scope by the prompt | Plugin-authoring template shows net10.0, since a net9.0 plugin cannot reference the net10.0 host (NU1201). |
| 29 | src/Plugins/Nop.Plugin.Misc.Omnisend/Nop.Plugin.Misc.Omnisend.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 30 | src/Plugins/Nop.Plugin.Misc.Omnisend/Notes.txt | (b), in scope by the prompt | Plugin-authoring template shows net10.0, since a net9.0 plugin cannot reference the net10.0 host (NU1201). |
| 31 | src/Plugins/Nop.Plugin.Misc.PowerBI/Nop.Plugin.Misc.PowerBI.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 32 | src/Plugins/Nop.Plugin.Misc.PowerBI/Notes.txt | (b), in scope by the prompt | Plugin-authoring template shows net10.0, since a net9.0 plugin cannot reference the net10.0 host (NU1201). |
| 33 | src/Plugins/Nop.Plugin.Misc.RFQ/Nop.Plugin.Misc.RFQ.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 34 | src/Plugins/Nop.Plugin.Misc.WebApi.Frontend/Nop.Plugin.Misc.WebApi.Frontend.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 35 | src/Plugins/Nop.Plugin.Misc.WebApi.Frontend/Notes.txt | (b), in scope by the prompt | Plugin-authoring template shows net10.0, since a net9.0 plugin cannot reference the net10.0 host (NU1201). |
| 36 | src/Plugins/Nop.Plugin.Misc.Zettle/Nop.Plugin.Misc.Zettle.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 37 | src/Plugins/Nop.Plugin.Misc.Zettle/Notes.txt | (b), in scope by the prompt | Plugin-authoring template shows net10.0, since a net9.0 plugin cannot reference the net10.0 host (NU1201). |
| 38 | src/Plugins/Nop.Plugin.MultiFactorAuth.GoogleAuthenticator/Nop.Plugin.MultiFactorAuth.GoogleAuthenticator.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 39 | src/Plugins/Nop.Plugin.MultiFactorAuth.GoogleAuthenticator/Notes.txt | (b), in scope by the prompt | Plugin-authoring template shows net10.0, since a net9.0 plugin cannot reference the net10.0 host (NU1201). |
| 40 | src/Plugins/Nop.Plugin.Payments.CheckMoneyOrder/Nop.Plugin.Payments.CheckMoneyOrder.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 41 | src/Plugins/Nop.Plugin.Payments.CheckMoneyOrder/Notes.txt | (b), in scope by the prompt | Plugin-authoring template shows net10.0, since a net9.0 plugin cannot reference the net10.0 host (NU1201). |
| 42 | src/Plugins/Nop.Plugin.Payments.Manual/Nop.Plugin.Payments.Manual.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 43 | src/Plugins/Nop.Plugin.Payments.Manual/Notes.txt | (b), in scope by the prompt | Plugin-authoring template shows net10.0, since a net9.0 plugin cannot reference the net10.0 host (NU1201). |
| 44 | src/Plugins/Nop.Plugin.Payments.PayPalCommerce/Nop.Plugin.Payments.PayPalCommerce.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 45 | src/Plugins/Nop.Plugin.Payments.PayPalCommerce/Notes.txt | (b), in scope by the prompt | Plugin-authoring template shows net10.0, since a net9.0 plugin cannot reference the net10.0 host (NU1201). |
| 46 | src/Plugins/Nop.Plugin.Pickup.PickupInStore/Nop.Plugin.Pickup.PickupInStore.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 47 | src/Plugins/Nop.Plugin.Pickup.PickupInStore/Notes.txt | (b), in scope by the prompt | Plugin-authoring template shows net10.0, since a net9.0 plugin cannot reference the net10.0 host (NU1201). |
| 48 | src/Plugins/Nop.Plugin.Search.Lucene/Nop.Plugin.Search.Lucene.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 49 | src/Plugins/Nop.Plugin.Search.Lucene/Notes.txt | (b), in scope by the prompt | Plugin-authoring template shows net10.0, since a net9.0 plugin cannot reference the net10.0 host (NU1201). |
| 50 | src/Plugins/Nop.Plugin.Shipping.FixedByWeightByTotal/Nop.Plugin.Shipping.FixedByWeightByTotal.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 51 | src/Plugins/Nop.Plugin.Shipping.FixedByWeightByTotal/Notes.txt | (b), in scope by the prompt | Plugin-authoring template shows net10.0, since a net9.0 plugin cannot reference the net10.0 host (NU1201). |
| 52 | src/Plugins/Nop.Plugin.Shipping.UPS/Nop.Plugin.Shipping.UPS.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 53 | src/Plugins/Nop.Plugin.Shipping.UPS/Notes.txt | (b), in scope by the prompt | Plugin-authoring template shows net10.0, since a net9.0 plugin cannot reference the net10.0 host (NU1201). |
| 54 | src/Plugins/Nop.Plugin.Tax.Avalara/Nop.Plugin.Tax.Avalara.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 55 | src/Plugins/Nop.Plugin.Tax.Avalara/Notes.txt | (b), in scope by the prompt | Plugin-authoring template shows net10.0, since a net9.0 plugin cannot reference the net10.0 host (NU1201). |
| 56 | src/Plugins/Nop.Plugin.Tax.FixedOrByCountryStateZip/Nop.Plugin.Tax.FixedOrByCountryStateZip.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 57 | src/Plugins/Nop.Plugin.Tax.FixedOrByCountryStateZip/Notes.txt | (b), in scope by the prompt | Plugin-authoring template shows net10.0, since a net9.0 plugin cannot reference the net10.0 host (NU1201). |
| 58 | src/Plugins/Nop.Plugin.Widgets.FacebookPixel/Nop.Plugin.Widgets.FacebookPixel.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 59 | src/Plugins/Nop.Plugin.Widgets.FacebookPixel/Notes.txt | (b), in scope by the prompt | Plugin-authoring template shows net10.0, since a net9.0 plugin cannot reference the net10.0 host (NU1201). |
| 60 | src/Plugins/Nop.Plugin.Widgets.GoogleAnalytics/Nop.Plugin.Widgets.GoogleAnalytics.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 61 | src/Plugins/Nop.Plugin.Widgets.GoogleAnalytics/Notes.txt | (b), in scope by the prompt | Plugin-authoring template shows net10.0, since a net9.0 plugin cannot reference the net10.0 host (NU1201). |
| 62 | src/Plugins/Nop.Plugin.Widgets.Swiper/Nop.Plugin.Widgets.Swiper.csproj | (b) | Redeclared plugin target framework moved to net10.0 to match the host it references. |
| 63 | src/Plugins/Nop.Plugin.Widgets.Swiper/Notes.txt | (b), in scope by the prompt | Plugin-authoring template shows net10.0, since a net9.0 plugin cannot reference the net10.0 host (NU1201). |
| 64 | src/Tests/Nop.Tests/Nop.Data.Tests/EntityRepositoryTests.cs | Added test; human refine directive D1 (edge-case tests) | Characterisation test the AAP specifies under the prompt's testing exception, plus 24 appended repository edge cases on the SQLite test provider only (soft deletion, paging, missing, duplicate and long ID lists, null or empty input); no existing test changed. |
| 65 | src/Tests/Nop.Tests/Nop.Tests.csproj | (b) | Microsoft.Data.Sqlite joined patch 10.0.16. |
| 66 | src/Tests/Nop.Tests/SqLiteNopDataProvider.cs | (c) | Test-only provider stopped running because the SQLite engine shipped with the (b) package change rejects its double-quoted literals. |
| 67 | NET10_UPGRADE_REPORT.md | Project guide | Final report and the project guide the scope rule requires (new file). |
| 68 | blitzy/documentation/Project Guide - f545bdc6-825e-4598-8e38-25207ec9db7b.md | Project guide | Tracked project guide summarising the migration, its validation and remaining work; added by commit `6220929426` before the refine, then updated under human refine directive D1 (item D1.25) to record the edge-case tests and their results. |
| 69 | src/Tests/Nop.Tests/Nop.Core.Tests/Caching/DistributedCacheManagerTests.cs | Human refine directive D1 (edge-case tests) | 37 cases: decimals, dates, Unicode, empty, nested and null values round-tripping through the distributed cache serializer. |
| 70 | src/Tests/Nop.Tests/Nop.Core.Tests/Caching/MemoryCacheManagerTests.cs | Human refine directive D1 (edge-case tests) | 34 cases: non-positive cache times, null keys, default results, clearing, missing-key removal and prefix removal in the memory cache. |
| 71 | src/Tests/Nop.Tests/Nop.Core.Tests/CommonHelperEmailValidatorTests.cs | Human refine directive D1 (edge-case tests) | 33 cases: boundary valid and invalid email addresses, maximum length, and subscriber email trimming and truncation. |
| 72 | src/Tests/Nop.Tests/Nop.Core.Tests/CommonHelperIpAddressValidatorTests.cs | Human refine directive D1 (edge-case tests) | 24 cases: boundary valid and invalid IP address text. |
| 73 | src/Tests/Nop.Tests/Nop.Core.Tests/CommonHelperTests.cs | Human refine directive D1 (edge-case tests) | 112 cases: length, numeric and null checks, array equality, random ranges, culture-independent type conversion and property setting at their edges; hosts the shared culture scope other fixtures use. |
| 74 | src/Tests/Nop.Tests/Nop.Core.Tests/ComponentModel/GenericListTypeConverterTests.cs | Human refine directive D1 (edge-case tests) | 51 cases: null, empty, whitespace, duplicate, Unicode and non-numeric items in list type conversion. |
| 75 | src/Tests/Nop.Tests/Nop.Core.Tests/Domain/Shipping/ShippingOptionListTypeConverterTests.cs | Human refine directive D1 (edge-case tests) | 39 cases: empty lists, null elements, special characters, line breaks, boundary rates and comma-decimal cultures in shipping-option list round trips. |
| 76 | src/Tests/Nop.Tests/Nop.Core.Tests/Domain/Shipping/ShippingOptionTypeConverterTests.cs | Human refine directive D1 (edge-case tests) | 54 cases: special characters, markup escaping, line breaks, nulls, empty strings and rates in shipping-option round trips. |
| 77 | src/Tests/Nop.Tests/Nop.Core.Tests/Infrastructure/ConcurrentTrieTests.cs | Human refine directive D1 (edge-case tests) | 37 cases: null and empty keys, empty-prefix search, removal of keys that prefix each other and node merging in the concurrent trie. |
| 78 | src/Tests/Nop.Tests/Nop.Core.Tests/Infrastructure/TypeFinderTests.cs | Human refine directive D1 (edge-case tests) | 14 cases with test-only types: concrete, abstract, open and closed generic type discovery and assembly listing. |
| 79 | src/Tests/Nop.Tests/Nop.Core.Tests/WebHelperTests.cs | Human refine directive D1 (edge-case tests) | 119 cases: query-string modification and removal, encoding, fragments, ports, relative URLs and query-string reading. |
| 80 | src/Tests/Nop.Tests/Nop.Data.Tests/AsyncIEnumerableExtensionsOrderingTests.cs | Human refine directive D1 (edge-case tests) | New database-independent fixture: 32 ordering, grouping and dictionary cases for the async wrappers, including the order-changing key (E11) and five sorting-halt reproductions (E12). |
| 81 | src/Tests/Nop.Tests/Nop.Data.Tests/AsyncIEnumerableExtensionsTests.cs | Human refine directive D1 (edge-case tests) | New database-independent fixture: 101 projection, filtering, aggregation and cancellation cases for the async wrappers, including the list-change halt reproduction (E33). |
| 82 | src/Tests/Nop.Tests/Nop.Data.Tests/NopDataProviderTests.cs | Human refine directive D1 (edge-case tests) | 18 cases on the SQLite test provider only: identity values without sequence rows, identity resets, truncation, string parameters and empty bulk operations. |
| 83 | src/Tests/Nop.Tests/Nop.Services.Tests/Caching/RedisSynchronizedMemoryCacheTests.cs | Human refine directive D1 (edge-case tests) | 14 cases: broadcast of special-key, prefix and clear removals, unknown keys and publisher self-ignore. |
| 84 | src/Tests/Nop.Tests/Nop.Services.Tests/Catalog/CategoryServiceTests.cs | Human refine directive D1 (edge-case tests) | New fixture: 22 category breadcrumb cases over reversed parent chains, deep hierarchies and unpublished or restricted parents. |
| 85 | src/Tests/Nop.Tests/Nop.Services.Tests/Catalog/PriceFormatterTests.cs | Human refine directive D1 (edge-case tests) | 81 cases: edge amounts, cultures, currency labels, zero fees, tax rates, base prices and rental periods in price formatting. |
| 86 | src/Tests/Nop.Tests/Nop.Services.Tests/Catalog/ProductServiceTests.cs | Human refine directive D1 (edge-case tests) | 107 cases: product search filters, literal keywords, paging, lookups by IDs and SKUs, product-type checks and parser edge input. |
| 87 | src/Tests/Nop.Tests/Nop.Services.Tests/Configuration/SettingServiceTests.cs | Human refine directive D1 (edge-case tests) | 60 cases: missing and blank keys, key case under Turkish culture and through the synchronous methods, invariant number and date formats, overflow, store fallback and configuration-binding errors in settings. |
| 88 | src/Tests/Nop.Tests/Nop.Services.Tests/Directory/CountryServiceTests.cs | Human refine directive D1 (edge-case tests) | New fixture: 30 country-list ordering, language, visibility and lookup cases, including two cache-miss sorting reproductions (E25). |
| 89 | src/Tests/Nop.Tests/Nop.Services.Tests/Directory/CurrencyServiceTests.cs | Human refine directive D1 (edge-case tests) | 72 cases: boundary amounts and rates, overflow, zero rates, primary currencies and code lookup under Turkish culture. |
| 90 | src/Tests/Nop.Tests/Nop.Services.Tests/Directory/MeasureServiceTests.cs | Human refine directive D1 (edge-case tests) | 59 cases: weight and dimension conversion at boundaries and with zero-ratio measures. |
| 91 | src/Tests/Nop.Tests/Nop.Services.Tests/Directory/StateProvinceServiceTests.cs | Human refine directive D1 (edge-case tests) | New fixture: 27 state-list ordering, filtering and abbreviation cases, including three cache-miss sorting reproductions (E25). |
| 92 | src/Tests/Nop.Tests/Nop.Services.Tests/ExportImport/ImportManagerTests.cs | Human refine directive D1 (edge-case tests) | New fixture: 89 subscriber and state text-import cases: blank input, line endings, byte-order marks, Unicode, invalid lines, repeated subscriber rows and reader buffer boundaries. |
| 93 | src/Tests/Nop.Tests/Nop.Services.Tests/Helpers/DateTimeHelperTests.cs | Human refine directive D1 (edge-case tests) | 65 cases: daylight-saving gaps and overlaps, value kinds, IANA and Windows time-zone IDs, fallbacks and range clamping. |
| 94 | src/Tests/Nop.Tests/Nop.Services.Tests/Localization/LocalizationServiceTests.cs | Human refine directive D1 (edge-case tests) | 49 cases: empty, case-variant, Unicode and long resources, deletion, lookup defaults and XML import in localization. |
| 95 | src/Tests/Nop.Tests/Nop.Services.Tests/Security/EncryptionServiceTests.cs | Human refine directive D1 (edge-case tests) | 67 cases: empty, Unicode and long text, baseline cipher and hash reproduction, invalid keys and input, and salt keys, including salt variability. |
| 96 | src/Tests/Nop.Tests/Nop.Services.Tests/Seo/SeoExtensionsTests.cs | Human refine directive D1 (edge-case tests) | 86 cases: null and slug-free names, spacing, Unicode normalisation, non-Western names, Turkish-culture lowercasing, length limits and reserved slugs. |
| 97 | src/Tests/Nop.Tests/Nop.Services.Tests/Vendors/VendorServiceTests.cs | Human refine directive D1 (edge-case tests) | New fixture: 89 vendor lookup, filtering, paging, note-formatting and null-argument cases. |
| 98 | src/Tests/Nop.Tests/Nop.Web.Tests/Mvc/ModelBinding/Binders/InvariantNumberModelBinderTests.cs | Human refine directive D1 (edge-case tests) | New fixture: 102 invariant-number binding cases across cultures, number styles, empty values, large integers and null arguments. |
| 99 | src/Tests/Nop.Tests/Nop.Web.Tests/Public/Factories/CountryModelFactoryTests.cs | Human refine directive D1 (edge-case tests) | 8 cases: placeholder and other-state lists and state order taken from the service. |
| 100 | src/Tests/Nop.Tests/Nop.Web.Tests/Public/Validators/CreditCardValidatorTests.cs | Human refine directive D1 (edge-case tests) | 22 cases: blank, edge and non-decimal card numbers, 100-character and 100-digit input and culture independence in card validation. |

Row 95 vector provenance: the 17 cipher-text literals of `CanDecryptAndReproduceNet9CipherText` are the `BASE` outputs of `EncryptionService.EncryptText(text, key)` for the fixed plain text and each row's key, and the 14 hash literals of `CreatePasswordHashMatchesNet9Hash` are the `BASE` outputs of `CreatePasswordHash(password, saltKey, format)`, on SDK 9.0.321 and runtime 9.0.23. The four rows with an empty or null key fall back to the fixture's settings key, `273ece6f97dd844d`, set in its one-time setup. This pass reproduced them in `git archive "$BASE"` with the 33 refine test files of `bca1773140` copied in: `dotnet test src/Tests/Nop.Tests -nodeReuse:false --filter "FullyQualifiedName~Nop.Tests.Nop.Services.Tests.Security.EncryptionServiceTests"` exited 0 with 70 of 70 passed on testhost `Microsoft.NETCore.App/9.0.23`; every cipher row decrypted and re-encrypted to its literal and every hash row re-hashed to its literal. `EncryptionService.cs` is unchanged between `BASE` and `HEAD`.

| Check | Result |
| --- | --- |
| Changed set | Refine run: 100 files, 90 modified and 10 added (this report, the project guide and 8 test fixtures); no deletion, rename or other file; equal to the ledger above. R7: 67 files, equal to the applied manifest |
| Files outside the plan, amendments, reverted changes | Outside the plan: D1 edge-case test files and deltas (rows 64, 69–100; E3); the guide (row 68), added by `6220929426` before the refine, updated under D1. Amendments, reverted files: none; one nondeterministic test method removed in review (E13) |
| Added members | Production: none. Tests (`src/Tests/Nop.Tests`): `CanOrderByDescendingAwait`; as authorised (E3), 677 edge-case test methods (675 + 2; E13) with private helpers, 5 setup methods, 8 fixture classes, 11 private test-only types, 2 internal helper types and 9 private nested classes, one subclassing `ProductService` |
| Production code (`src/Libraries`, `src/Presentation`, plugin sources) | Only the three ordering lines and their comments; no added type, member, controller action, route registration or view; no `.cshtml` file changed (K3) |
| Project references | No `ProjectReference` line changed |
| Protected areas | Nothing under `upgradescripts/`, migrations or `App_Data/`; no `appsettings*.json`, localization resource, `NopVersion.cs` or `plugin.json` changed; `web.config`, `src/deploy.cmd`, `Nop.Web.csproj`, `.dockerignore`, `README.md` and the three compose files unchanged (B3, K6) |
| R7 snapshot | R7 staged the working tree; `git diff --quiet` exited 0. Diffs compared the index with `BASE`. The untracked screenshots directory was outside the delivery. |
| Delivered tree | Committed; `git status --porcelain --untracked-files=all` is empty. Refine run: `git diff --name-status "$BASE" HEAD` lists 100 paths (90 modified, 10 added). Commits after `1008bcdec3` change only this report, the project guide and the 33 test files. |

Refine slices: the 24 test sub-items of human refine directive D1, each with its test files (under `src/Tests/Nop.Tests`), its new keys in the delivered tree and its halt-reproducing (H) keys, from the delivered-tree record at `bf84881211` (E13; `V/remeasure/summary.txt`, generated by `V/remeasure/slices.py` into `V/remeasure/slices.txt` with one `TESTS-ADDED` line per slice in `V/remeasure/tests-added.txt`) plus the final QA remediation's 3 keys for D1.19 and 12 for D1.20 (E13; `V/final-qa/tests/discovery-T0-vs-T.diff`). The 33 files map to exactly one slice each:

| Slice | Test files | New keys | H keys (halt) |
| --- | --- | ---: | --- |
| D1.1 | `Nop.Data.Tests/AsyncIEnumerableExtensionsOrderingTests.cs` | 32 | 5 (E12) |
| D1.2 | `Nop.Data.Tests/AsyncIEnumerableExtensionsTests.cs` | 101 | 1 (E33) |
| D1.3 | `Nop.Services.Tests/Directory/CountryServiceTests.cs` | 30 | 2 (E25) |
| D1.4 | `Nop.Services.Tests/Directory/StateProvinceServiceTests.cs`, `Nop.Web.Tests/Public/Factories/CountryModelFactoryTests.cs` | 35 | 3 (E25) |
| D1.5 | `Nop.Data.Tests/NopDataProviderTests.cs` | 18 | 0 |
| D1.6 | `Nop.Data.Tests/EntityRepositoryTests.cs` | 24 | 0 |
| D1.7 | `Nop.Services.Tests/Localization/LocalizationServiceTests.cs` | 49 | 0 |
| D1.8 | `Nop.Services.Tests/Catalog/ProductServiceTests.cs` | 107 | 0 |
| D1.9 | `Nop.Services.Tests/Vendors/VendorServiceTests.cs` | 89 | 0 |
| D1.10 | `Nop.Services.Tests/Catalog/PriceFormatterTests.cs` | 81 | 0 |
| D1.11 | `Nop.Services.Tests/Directory/CurrencyServiceTests.cs`, `Nop.Services.Tests/Directory/MeasureServiceTests.cs` | 131 | 0 |
| D1.12 | `Nop.Services.Tests/Helpers/DateTimeHelperTests.cs` | 65 | 0 |
| D1.13 | `Nop.Core.Tests/CommonHelperTests.cs`, `Nop.Core.Tests/CommonHelperEmailValidatorTests.cs`, `Nop.Core.Tests/CommonHelperIpAddressValidatorTests.cs` | 169 | 0 |
| D1.14 | `Nop.Core.Tests/WebHelperTests.cs` | 119 | 0 |
| D1.15 | `Nop.Core.Tests/Caching/MemoryCacheManagerTests.cs` | 34 | 0 |
| D1.16 | `Nop.Core.Tests/Caching/DistributedCacheManagerTests.cs`, `Nop.Services.Tests/Caching/RedisSynchronizedMemoryCacheTests.cs` | 51 | 0 |
| D1.17 | `Nop.Core.Tests/ComponentModel/GenericListTypeConverterTests.cs`, `Nop.Core.Tests/Domain/Shipping/ShippingOptionTypeConverterTests.cs`, `Nop.Core.Tests/Domain/Shipping/ShippingOptionListTypeConverterTests.cs` | 144 | 0 |
| D1.18 | `Nop.Services.Tests/Configuration/SettingServiceTests.cs` | 60 | 1 (E27) |
| D1.19 | `Nop.Services.Tests/Security/EncryptionServiceTests.cs` | 67 | 0 |
| D1.20 | `Nop.Services.Tests/Seo/SeoExtensionsTests.cs` | 86 | 0 |
| D1.21 | `Nop.Web.Tests/Public/Validators/CreditCardValidatorTests.cs`, `Nop.Services.Tests/Catalog/CategoryServiceTests.cs` | 44 | 0 |
| D1.22 | `Nop.Services.Tests/ExportImport/ImportManagerTests.cs` | 89 | 0 |
| D1.23 | `Nop.Core.Tests/Infrastructure/TypeFinderTests.cs`, `Nop.Core.Tests/Infrastructure/ConcurrentTrieTests.cs` | 51 | 0 |
| D1.24 | `Nop.Web.Tests/Mvc/ModelBinding/Binders/InvariantNumberModelBinderTests.cs` | 102 | 0 |
| Total | 33 files | 1,778 | 12 |

D1.25, the re-measure and the updates to this report and the project guide, changes no test file.

### E25 Directory sorting fails on cache misses after a reset or expiry, or under distributed caching (halt)

Claim: on runtime 10.0.16 the framework async `ThenBy` used by the F1 fix (E10) fails when display orders tie and the localized-name lookup suspends. After both a cache reset and natural expiry with in-process caching, the first requests for the states list, address form and checkout returned HTTP 500 on the target but not on the baseline. With Redis or SQL Server distributed caching, each localized-name lookup awaits network I/O, so the secondary key always suspends; sorts with tied display orders keep failing and never cache a result. Source for the in-process probes: remediation run against H10 (target publish, runtime 10.0.16) and H9 (`BASE` publish, runtime 9.0.23), both SQL Server installations with sample data, en-US the only published language and all localized properties loaded at startup (`X/w/G4a/languages.txt`); cache-clear probes without a restart: script `X/w/G4a/requests.py`, statuses `X/w/G4a/requests.log`, and earlier pre-check `X/lead/cold-states-precheck.txt`; separate paired restart check: `X/lead/restart-first-request.txt`; natural expiry (remediation run): `X/w/P2/expiry.py`, `X/w/P2/expiry.json` (states list), `X/w/P2/expiry2.py`, `X/w/P2/expiry2.json` (address form and checkout).

| Service method | Sort on the allow-listed line | Reached by |
| --- | --- | --- |
| `CountryService.GetAllCountriesAsync`, `src/Libraries/Nop.Services/Directory/CountryService.cs:86-94` | `OrderBy(DisplayOrder)`, then async `ThenBy` on the localized name, inside the cache lambda (line 71) | Address forms (`CustomerController.AddressAdd`); checkout country lists, for billing through `GetAllCountriesForBillingAsync` (line 112) |
| `StateProvinceService.GetStateProvincesByCountryIdAsync`, `src/Libraries/Nop.Services/Directory/StateProvinceService.cs:121-127` | The same pattern, inside the cache lambda (line 112) | States JSON `country/getstatesbycountryid/` used by address and checkout forms; server-rendered state lists |

| Condition | Why it matters |
| --- | --- |
| `languageId > 0` | Storefront callers pass the working language, so an English-only store reaches the sort |
| Equal display orders | The comparer reads the secondary keys only for ties; all 62 United States states share one display order, and the 249 countries use two (`X/w/G4a/languages.txt`) |
| The name lookup suspends | `GetLocalizedAsync` (`src/Libraries/Nop.Services/Localization/LocalizationService.cs:576-595`) awaits the working language, the language list and, with two or more published languages, localized values; on a cold in-process cache these read the database |
| Cold cache (in-process) | Admin Clear cache triggered failure. Restart reloads language entries; both English-only hosts returned 200 (first request; 30/30 concurrent). Earlier paired review: first post-restart German request (second published language) failed only on target. |
| Natural expiry (in-process) | First requests for states JSON, address form and checkout: target 500, baseline 200 (3/3 rounds per probe). The default 60-minute lifetime uses the same absolute expiry. |
| Distributed cache (Redis or SQL Server) | A directory-cache miss still requires network I/O for localized-name lookups even when the language entries are cached. |

| Request, each first after admin Clear cache | H10 target | H9 baseline |
| --- | --- | --- |
| States JSON, `?countryId=237&addSelectStateItem=true` | 500, error page | 200, 63 entries (select item and 62 states), first state "AA (Armed Forces Americas)" |
| Same request repeated, cache not cleared | 200, the same 63 entries | 200, the same 63 entries |
| 30 concurrent state requests, three rounds | 29, 30 and 27 of 30 returned 500; the rest 200 | 30 of 30 returned 200 in each round |
| `/customer/addressadd` as administrator; then repeated | 500; repeat 200 with the address form | 200 with the form; repeat 200 |
| Guest `/onepagecheckout` with a notebook in the cart; then repeated | 500; repeat 200 with the checkout form | 200 with the form; repeat 200 |
| Earlier pre-check: states single, repeat, 30 concurrent | 500, 200, 13 of 30 returned 500 | 200, 200, 0 of 30 |
| `Log` rows matching "Failed to compare two elements" | 14 before (the pre-check's 14 failures), 103 after: 89 new, one per HTTP 500 | 0 before and after |

Each 500 logs `System.InvalidOperationException: Failed to compare two elements in the array.` with an inner `NullReferenceException` at ``System.Linq.AsyncEnumerable.EnumerableSorter`2.Compare``, through `QuickSort` and ``EnumerableSorter`1.SortAsync``, from `StateProvinceService.cs:line 123` (states), `CountryService.cs:line 89` (address) or `GetAllCountriesForBillingAsync` at `CountryService.cs:line 112` (checkout). The new H10 host-log lines (`X/host-h10.log`, excerpt `X/w/G4a/h10-sort-frames.txt`) hold 267 such messages, three per failure; the H9 excerpt `X/w/G4a/h9-sort-frames.txt` is empty. Sources: `X/w/G4a/stack-summary.txt`, `X/w/G4a/h10-first-stack.txt`, `X/w/G4a/sql-before.txt`, `X/w/G4a/sql-after.txt`. In the in-process-backed modes, repeats succeed because the abandoned lookup of the failed request still completes and fills the language cache. Under Redis or SQL Server distributed caching, the affected sorts do not recover on repeat.

**Natural expiry (remediation run).** Both probes used the same fresh SQL Server installs with sample data, pairing the delivered snapshot (10.0.16) with the baseline (9.0.23). Only the environment variable `CacheConfig__DefaultCacheTime=1` shortened expiry; `appsettings.json` was unchanged. In each of three states-list rounds, requests warmed `/`, `/notebooks` and `/country/getstatesbycountryid/?countryId=237&addSelectStateItem=true` on both hosts. After 75 s without requests, the run fetched the states list first, then repeated it.

| After natural expiry | H10 target | H9 baseline |
| --- | --- | --- |
| First states request | 500 in 3/3 rounds (89.2, 23.5, 25.1 ms) | 200 with 63 entries in 3/3 rounds (43.9, 35.2, 36.1 ms) |
| Repeat states request | 200 with 63 entries | 200 with 63 entries |
| `/notebooks` | 200 | 200 |
| `Log` rows matching "Failed to compare two elements" | 0 → 3 | 0 → 0 |

In each of six page-probe rounds, both hosts warmed the same three routes plus `/customer/addressadd` as administrator and guest `/onepagecheckout` with a notebook in the cart. Each route was requested twice; all warm-up requests returned 200 on both hosts. After 75 s without requests, each host received only one of the two pages as its first probe, then the probe was repeated. The rounds alternated between address form and checkout.

| Page probes after natural expiry | H10 target | H9 baseline |
| --- | --- | --- |
| First administrator address form | 500 in 3/3 rounds (88.4, 22.2, 22.4 ms) | 200 with form in 3/3 rounds (90.5, 77.7, 74.0 ms) |
| First guest one-page checkout | 500 in 3/3 rounds (24.8, 22.4, 21.9 ms) | 200 with form in 3/3 rounds (93.7, 109.4, 88.8 ms) |
| Repeat of either page | 200 with form in every round | 200 with form in every round |
| Log entries matching "Failed to compare two elements" | 5 → 11, one per failure | 0 → 0 |

The one-minute probe setting changes only the duration, not the absolute-expiry mechanism used by the 60-minute default (`src/Libraries/Nop.Core/Configuration/CacheConfig.cs:11`, `src/Libraries/Nop.Core/Caching/MemoryCacheManager.cs:54`, `src/Libraries/Nop.Core/Caching/DistributedCacheManager.cs:81`). The failure can recur whenever the directory and localization entries expire together.

Acceptance QA (caching part 3; `expiry.json` in that part's evidence) independently saw 500 on the target and 200 on the baseline in all three states-list rounds. The target's log count of comparison errors rose from 9 to 18, with none on the baseline.

**Final acceptance QA, running-application part 2**

| Cache mode | Target | Baseline |
| --- | --- | --- |
| Redis distributed | 42/67 countries with states failed 3/3 (126/201); US was already cached. After deleting the host's keys: US 30/30 and still failing after 60 s idle, Canada 5/5; address and checkout failed on every request in 3/3 rounds. | 0 failures in 201 requests; all post-reset probes returned 200. |
| SQL Server distributed (`Microsoft.Extensions.Caching.SqlServer` 10.0.16, `Microsoft.Data.SqlClient` 6.1.7) | From the first post-start request, 43/67 countries including US failed 2/2 (86/134). After Clear cache (302, zero cache rows): US 5/5, Canada 3/3, address 3/3, checkout 3/3. | 0 failures in 134 requests; all post-clear probes returned 200. |
| `RedisSynchronizedMemory` (default distributed type) | First request after Clear cache returned 500; repeats returned 200. | 200 throughout. |
| `Memory` distributed | First request after Clear cache returned 500; repeats returned 200. | 200 throughout. |
| In-process memory: SQL Server, MySQL and PostgreSQL, English only | States, address and guest checkout each returned 500 on first request in 3/3 rounds after Clear cache; repeats returned 200. Ten concurrent requests after a clear returned 500 in every round. | 200 throughout. |

The target's `Log` table held 385 rows matching “Failed to compare two elements in the array”; the 1,155-line host log traces the exception through `DistributedCacheManager.GetAsync` (line 177) to `StateProvinceService.cs:line 123`. The baseline logged zero matching errors. Sources: `redis-sweep-pgredis10.json`, `redis-sweep-pgredis9.json`, `redis-flushprobe-pgredis10.json`, `redis-flushprobe-pgredis9.json`, `redis-persist.json`, `sqlcache.json`, `redis-rsm.json`, `dmem.json`, `host-pgredis10.log` and `host-pgredis9.log` in that part's evidence.

With Redis distributed caching, every target state XHR returned HTTP 500 (`text/html`) and prompted “Failed to retrieve states..”. Estimate shipping kept only “Other”; guest billing kept 63 US entries with Canada selected. The baseline had no HTTP errors; Canada had 14 entries, the US 63 and Germany 17. Sources: `redis-net10-estimate-canada.png`, `redis-net9-estimate-canada.png`, `redis-net10-checkout-canada.png`, `redis-net9-checkout-canada.png`, `redis-net10-estimate-us.png` and `redis-net10-estimate-germany.png` in that part's evidence.

**Final acceptance QA, UI part 1.** After Clear cache and after natural expiry (`CacheConfig__DefaultCacheTime=1`, 75 s idle), the target's first guest `/onepagecheckout` returned HTTP 500 with “We're sorry, an internal error occurred.”; retry returned 200 with the billing form. In separate rounds the first US states GET returned 500 HTML, then 200 with 63 JSON entries. The address form independently returned 500 then 200 after Clear cache. The baseline returned 200 throughout. The checkout comparison is shown in `f11_cold_checkout_9_1280.png`, `f11_cold_checkout_10_1280.png` and `f11_cold_checkout_retry_10_1280.png` in that part's evidence; paired HTTP and host logs corroborate the state and expiry probes.

**Final acceptance QA, UI and performance part 3.** Timings below are in states, signed-in address and guest checkout order. All immediate repeats returned 200 with expected content. The target logged six sort exceptions with an inner `NullReferenceException` in `EnumerableSorter`; the baseline logged zero. Sources: `cache.json`, `expiry.json` and the fixture SQL error count in that part's evidence.

| First request | Target | Baseline |
| --- | --- | --- |
| After Clear cache | HTTP 500 at 157.99 / 60.97 / 72.85 ms | HTTP 200 at 102.03 / 892.99 / 150.72 ms |
| After natural expiry | HTTP 500 at 103.56 / 119.58 / 115.72 ms | HTTP 200 at 41.18 / 131.03 / 151.05 ms |

Root cause: the framework sorter awaits the primary key computation, then starts the next sorter's computation without awaiting it ([`OrderBy.cs` at v10.0.16](https://github.com/dotnet/runtime/blob/v10.0.16/src/libraries/System.Linq.AsyncEnumerable/src/System/Linq/OrderBy.cs#L284-L367), line 351: `_next?.ComputeKeysAsync(elements, count, cancellationToken);`). When the secondary key suspends, sorting starts while its key array is still null; the first tie dereferences it and the array sort wraps the `NullReferenceException`. Ix.NET 6.0.3, the baseline sorter, awaits the chained computation ([`OrderedAsyncEnumerable.cs`](https://github.com/dotnet/reactive/blob/ixnet-v6.0.3/Ix.NET/Source/System.Linq.Async/System/Linq/Operators/OrderedAsyncEnumerable.cs#L777-L816), lines 787-789 and 813-815). The defect is [dotnet/runtime#135343](https://github.com/dotnet/runtime/issues/135343), fixed by [PR #135356](https://github.com/dotnet/runtime/pull/135356), merged to `main` for 12.0-preview1 (`X/w/G4a/pr135356.json`). No 10.0.x servicing release contains it; 10.0.16, released 2026-12-08, is the latest. The `Nop.Data` wrapper (E11, E12) is unaffected: its only key is the primary one, which is awaited. Sources: `X/w/G4a/OrderBy.cs`, `X/w/G4a/OrderedAsyncEnumerable.cs`; every link answered `curl -sI` with 200 (`X/w/G4a/links.log`).

Standalone probe (remediation run): `X/w/G4a/probe/Program.cs` targets net9.0 with System.Linq.Async 6.0.3 and net10.0 with the framework library. From `X/w/G4a/probe/`, `bash run-probe.sh` builds it with SDK 10.0.405 (0 warnings, 0 errors, `X/w/G4a/probe-build.log`) and runs both; each exited 0 with every expected outcome met (`X/w/G4a/probe.log`). Input `[2,3,1]`; the secondary key is the negated item.

| Case | Runtime 9.0.23, Ix.NET `ThenByAwait` | Runtime 10.0.16, framework `ThenBy` |
| --- | --- | --- |
| Tied primary keys; secondary key suspended until released | Sort waits for the key; `3,2,1` after release | `InvalidOperationException` "Failed to compare two elements in the array.", inner `NullReferenceException` |
| Tied primary keys; secondary key already complete (the test-suite path) | Not run | `3,2,1` |
| Suspending key as the only key, descending (the wrapper path) | Not run | `1,2,3`, correct |
| Secondary key faults after suspending; distinct primary keys | `InvalidDataException` reaches the caller | `1,2,3`; the lookup fault is never observed |
| Secondary key faults after suspending; tied primary keys | `InvalidDataException` reaches the caller | `InvalidOperationException` with inner `NullReferenceException`; the lookup fault is lost |
| Keys awaited into a list first, then a synchronous tie-and-key sort | `3,2,1` | `3,2,1` |

A failure in the localized-name lookup, such as a database error, therefore either goes unobserved (no ties) or is replaced by the comparison error (ties); the reproducing tests below run both directory services with a failing lookup and observe both outcomes.

Why SC1 did not detect it: the 14 F1 tests (E10) run these lines on in-memory SQLite (`src/Tests/Nop.Tests/NopTestConfiguration.cs:23`), whose async methods complete synchronously ([Microsoft.Data.Sqlite async limitations](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/async)), behind an in-process cache (`src/Tests/Nop.Tests/BaseNopTest.cs:274`). Every localized-name key therefore completes synchronously, the probe's passing path. `CanOrderByDescendingAwait` uses a completed primary key only (`src/Tests/Nop.Tests/Nop.Data.Tests/EntityRepositoryTests.cs:311`). The recorded SC1 outcomes stand; before the edge-case tests, the suite never reached a suspended secondary key.

**Reproducing tests (refine closing run, delivered tree).** Edge-case tests whose localized-name lookup suspends now reach this path. Commit `8f196e21644ceb799b3e8d0c75c61adf01b60c35` rewrote the five reproductions in `src/Tests/Nop.Tests/Nop.Services.Tests/Directory/CountryServiceTests.cs` and `StateProvinceServiceTests.cs`, and `bf848812111ef7c96bf0d0abede71acd347ce459` leaves their bodies unchanged. A shared coordinator, `CountryServiceTests.PendingLookup`, runs the service call on an exclusive task scheduler and queues the completion, or the fault, of the first localized-name lookup on that same scheduler, so the lookup is still pending when the sort reads its key whatever the thread timing; it replaces a gate the test released after starting the call, or in the faulting country case a bare `Task.Yield`. Each test then asserts `HandedOffWhilePending`, that the first lookup ran on that scheduler. Both fixtures now derive from `BaseNopTest` instead of `ServiceTest`, and the country tie-break test's rows now cover the test language, English and language 0; they pass on both sides.

Paired proof on the test sources the delivered-tree record measured (E13): tree T is `git archive bf848812111ef7c96bf0d0abede71acd347ce459` (SDK 10.0.405, testhost `Microsoft.NETCore.App/10.0.16`). Tree BH is `git archive "$BASE"` with the 33 files of `git diff --name-only 6220929426caee28ce3b5dc841a7f395dc2e053c bf848812111ef7c96bf0d0abede71acd347ce459 -- src/Tests` written from `bf84881211` (`V/remeasure/refine-files.txt`; SDK 9.0.321, testhost `Microsoft.NETCore.App/9.0.23`); its `src/Tests` differs from T only in `Nop.Tests.csproj` and `SqLiteNopDataProvider.cs`. From each tree root, `V/remeasure/run-tree.sh` ran runs 1 to 3 in sequence, the two trees at the same time, with `V` the absolute evidence directory and no filter:

```sh
DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 CI=true MSBUILDDISABLENODEREUSE=1 dotnet test src/Tests/Nop.Tests -nodeReuse:false --logger "trx;LogFileName=$tree-$n.trx" --logger "console;verbosity=normal" --results-directory "$V/remeasure/tests" --diag "$V/remeasure/tests/diag-$tree-$n.txt" > "$V/remeasure/$tree-$n.log" 2>&1
```

T-1 to T-3 exited 1 and BH-1 to BH-3 exited 0 (`V/remeasure/exits.txt`). The SDK is in `V/remeasure/T-sdk.txt`, `V/remeasure/BH-sdk.txt` and the `sdk/` path of `V/remeasure/tests/diag-<run>.txt`; the testhost runtime is the "Runtime location" line of `V/remeasure/tests/diag-<run>.host.*.txt`. Each key below failed in T-1, T-2 and T-3 with the same message and passed in BH-1, BH-2 and BH-3 (`V/remeasure/tests/T-{1,2,3}.trx`, `V/remeasure/tests/BH-{1,2,3}.trx`; full messages `V/remeasure/h-messages.txt`). History: for the superseded test code, the E13 paired-run record on `bca1773140` (`Z/tests/target-{1,2,3}.trx`, `Z/tests/base-{1,2,3}.trx`) and the historical refine run (`Y/tests/refine-{1,2,3}.trx`; `Y/btests/base-paired-1.trx`, `base-hfix-{2,3}.trx`; unverified) recorded the same outcomes and messages. Numeric arguments are display orders.

| Test key | Target 10.0.16, failed 3 of 3: message, identical in T-1 to T-3 | `BASE` 9.0.23, BH-1 to BH-3 |
| --- | --- | --- |
| `CountryServiceTests.GetAllCountriesAsyncShouldOrderTiesByLocalizedNameWhenLookupCompletesAsynchronously` | "System.InvalidOperationException : Failed to compare two elements in the array." with inner `NullReferenceException` | Passed 3 of 3 |
| `CountryServiceTests.GetAllCountriesAsyncShouldSurfaceLookupFailureWhenLookupFaultsAsynchronously` | "Expected a <System.IO.InvalidDataException> to be thrown, but found <System.InvalidOperationException>:", then "System.InvalidOperationException: Failed to compare two elements in the array." with inner `NullReferenceException` | Passed 3 of 3 |
| `StateProvinceServiceTests.ShouldSortStateProvincesWhenLocalizedNameCompletesAsynchronously(1,1,1,"Bravo","Charlie","Alpha")` | Same `InvalidOperationException` with inner `NullReferenceException` | Passed 3 of 3 |
| `StateProvinceServiceTests.ShouldSurfaceLocalizedNameLookupFailureWhenSortingStateProvinces(1,1,1)` | "Expected type to be System.IO.InvalidDataException, but found System.InvalidOperationException." | Passed 3 of 3 |
| `StateProvinceServiceTests.ShouldSurfaceLocalizedNameLookupFailureWhenSortingStateProvinces(1,3,2)` | "Expected System.IO.InvalidDataException, but no exception was thrown." | Passed 3 of 3 |

The tied cases match the probe's tied-key rows; in the two tied sorting cases and the faulting country case, the recorded stack runs through ``EnumerableSorter`1.SortAsync`` from `CountryService.cs:line 89` or `StateProvinceService.cs:line 123`, the frames of the host-log failures above. The distinct-order failure case matches the row in which the lookup fault is never observed; its sorting counterpart, `(1,3,2,"Alpha","Charlie","Bravo")`, passed in all six runs.

| Option | Result |
| --- | --- |
| Framework `ThenBy` with the async name key (the delivered, allow-listed line) | Fails on a cold in-process cache; affected sorts keep failing with Redis or SQL Server distributed caching |
| Keep `ThenByAwait` from System.Linq.Async 7.0.0 | Tried in R3: `MissingMethodException` at runtime (E10, F1) |
| Keep System.Linq.Async 6.0.3 | Tried: does not compile, CS0433 ambiguity with the framework library (E8) |
| A synchronous secondary key | Not available: the localized name is exposed only asynchronously; blocking on it changes the allow-listed line and risks thread-pool starvation |
| Warm, extend or bypass the cache; change callers, endpoints or settings | Outside the allow-list, and settings must keep their meaning (§0.10.1); a warmed cache still expires |
| Documented runtime switch or 10.0.x servicing release with the fix | No switch was identified; no servicing release contains PR #135356 |

Change that would be needed: in both services, await each localized name into a list of entity and name pairs, then sort that list synchronously by display order and name and return the entities, as in the probe's last row; or adopt a 10.0.x servicing release that contains PR #135356 once published. For either remedy, re-run paired first-hit and repeat requests for states, address and checkout after both Clear cache and natural expiry, in the in-process-backed modes and in Redis and SQL Server distributed modes. Verify display order and localized tie-breaking with asynchronously resolved names, and verify that a lookup failure reaches the caller.

Invariant unmet: observable behaviour does not change (K1; the §0.10.1 constraint checked by SC1, SC5 and the provider comparison). In an English-only store, the first requests for the states list, address form and checkout returned 500 on the target and 200 on the baseline, both after a cache reset and after natural expiry. Earlier review runs reported the same failure on MySQL and PostgreSQL with a second published language and none on the baseline. Final acceptance QA, running-application part 2, reproduced it after a clear on both providers with English-only in-process memory caching. The cause lies in the runtime sorter, not the database provider; Redis and SQL Server distributed caching make the failures persist on repeat. The recorded SC1 and SC5 outcomes do not change, and the case is not an accepted exception.

Decision (AAP §0.10.2): authorise the two-service change outside the allow-list; wait for a 10.0.x servicing release with PR #135356 and re-verify; or keep stores on the baseline runtime (E30) until one of these lands. Single-language stores are affected, so limiting the upgrade to them does not avoid the halt. Web farms using Redis or SQL Server distributed caching lose state selection and checkout on affected requests until a remedy lands; the keep-on-baseline option applies to them.

### E26 SQL Server certificate pinning and Windows sign-in (halts)

Claim: SqlClient 6.1.7 enforces explicit certificate pins on managed SNI and changes the default Windows sign-in flow for interactive Entra SQL connections. Source: the [6.1.7 pinning fix](https://github.com/dotnet/SqlClient/blob/main/release-notes/6.1/6.1.7.md#L14), [6.1.6 broker release note](https://github.com/dotnet/SqlClient/blob/main/release-notes/6.1/6.1.6.md), and the remediation run and code paths below.

**Managed SNI certificate pinning (halt).** Linux SQL Server probes in the remediation run used the same server, local CA bundle (`SSL_CERT_FILE`), `Encrypt=True` and `TrustServerCertificate=False`, with the certificate hostname validated. The BASE and target applications both select their SqlClient package's Unix `net9.0` asset (`X/out-t9/assets/Nop.Web.project.assets.json`, `X/out-t10/assets/Nop.Web.project.assets.json`); the fix applies to that asset on the target runtime.

| Configured `ServerCertificate` | BASE: runtime 9.0.23, SqlClient 6.1.1 | Target: runtime 10.0.16, SqlClient 6.1.7 | Driver control: runtime 10.0.16, SqlClient 6.1.1 |
| --- | --- | --- | --- |
| None | Connected | Connected | Connected |
| Matching certificate | Connected | Connected | Connected |
| Non-matching certificate | Connected | `SqlException`, TCP error 35; inner `AuthenticationException`: “The certificate provided by the server does not match the certificate provided by the ServerCertificate option.” | Connected |
| Missing certificate file | Connected | `SqlException`, TCP error 35; inner `AuthenticationException`: “The certificate file specified by the 'ServerCertificate' option could not be loaded or parsed: 'X/tls/nonexistent-fixture.cer'.” | Connected |

Every successful probe also returned `1` for `SELECT 1`. The driver control isolates the change to SqlClient, not the runtime. Source: `X/w/G5/Program.cs`, `X/w/G5/tls-controls.log` and `run.log` in each of `X/w/G5/probe-base/`, `X/w/G5/probe-target/` and `X/w/G5/probe-driver-control/`.

| Installer with raw non-matching pin (remediation run, target first) | Result |
| --- | --- |
| Target publish, runtime 10.0.16 | HTTP 200, exit 1, no restart script or saved connection. “Setup failed: An error occurred while creating the database” followed by the pre-login handshake error (TCP error 35). |
| BASE publish, runtime 9.0.23 | HTTP 200, exit 0, restart script present. Saved the SQL Server connection, created the database and queued 27 plugins. |

Source: `X/tools/nop_install.py`, `X/w/G5/installer-pair.log`, and the redacted request/log excerpts `X/w/G5/installer-u10.log`, `X/w/G5/installer-u9.log`, `X/w/G5/host-u10-install.log` and `X/w/G5/host-u9-install.log`. Neither host was restarted; the one disposable database created was dropped.

| Consumer | Connection path and effect |
| --- | --- |
| Primary SQL Server database | `src/Presentation/Nop.Web/Controllers/InstallController.cs:195–208` saves the raw string. `src/Libraries/Nop.Data/DataProviders/BaseDataProvider.cs:58–60` passes it to `MsSqlDataProvider.cs:33–37` in the same directory, which constructs `SqlConnection`. |
| Existence and creation checks | `MsSqlDataProvider.cs:101–114,122–134` maps connection failures to `false`. The installer reports an inaccessible database or, with create enabled, the error from the `master` connection attempt (`InstallController.cs:210–225`; `MsSqlDataProvider.cs:53–71`). |
| Installer form fields | `MsSqlDataProvider.cs:269–289` builds the string with `TrustServerCertificate=True` and no pin, so form-built installations are not implicated. Only a raw or later edited connection string carries a pin. |
| SQL Server distributed cache | `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/ServiceCollectionExtensions.cs:214–220` passes the separate cache connection string to `Microsoft.Extensions.Caching.SqlServer` 10.0.16, which uses the same driver. Pin rejection follows from that path; cache operations were not exercised by the installer probe. |

The driver now checks the configured pin on managed SNI even after ordinary chain and hostname checks succeed. Managed SNI is the driver's only network path on Linux, including the container image; on Windows the driver uses native networking unless the `Switch.Microsoft.Data.SqlClient.UseManagedNetworkingOnWindows` switch is set, which the repository does not set (`X/w/G5/managed-switch-grep.log`; driver source `X/w/G5/sqlclient-v6.1.7-factory-Unix.txt`, `X/w/G5/sqlclient-v6.1.7-factory-Windows.txt`). Windows hosts were not tested for pinning. Unchanged behaviour is not met for affected pinned deployments; connections without a pin are not implicated. Before rollout, verify that each configured database or cache pin points to a certificate the process can read and that matches the server; correct stale or unusable pins without weakening validation.

**Windows Entra Interactive SQL cache sign-in (halt).** A cache connection using `Authentication=Active Directory Interactive` with SqlClient's built-in Entra application ID moves from the system browser to the Windows Web Account Manager (WAM) broker. In the [6.1.6 provider source](https://github.com/dotnet/SqlClient/blob/v6.1.6/src/Microsoft.Data.SqlClient/src/Microsoft/Data/SqlClient/ActiveDirectoryAuthenticationProvider.cs#L85-L108), the built-in ID enables WAM regardless of the opt-in flag; a custom ID must opt in. The same branch and Windows-only broker setup (`ActiveDirectoryAuthenticationProvider.cs:647–655`) are present in 6.1.7 and absent in 6.1.1 (`X/w/G5/sqlclient-v6.1.7-provider.txt`, `X/w/G5/sqlclient-v6.1.1-provider.txt`).

| Remediation run evidence | BASE | Target |
| --- | --- | --- |
| `Nop.Web` restore graph | SqlClient 6.1.1; neither broker package resolved. | SqlClient 6.1.7 adds `Microsoft.Identity.Client.Broker` 4.84.2, which brings `Microsoft.Identity.Client.NativeInterop` 0.20.6. |
| Native broker publish files under `runtimes/` | None. | `win-arm64/native/msalruntime_arm64.dll`, `win-x64/native/msalruntime.dll`, `win-x86/native/msalruntime_x86.dll`, `linux-x64/native/libmsalruntime.so`, `osx-arm64/native/msalruntime_arm64.dylib`, `osx-x64/native/msalruntime.dylib`. |
| Windows sign-in | Not run. | Not run: the remediation host was Linux. The SQL-password installer probes do not exercise this mode. |

Source: `X/out-t9/assets/Nop.Web.project.assets.json`, `X/out-t10/assets/Nop.Web.project.assets.json`, `X/publish-t10/runtimes/` and the inventory in `X/w/G5/broker-assets.log`. Unchanged interactive sign-in behaviour is not met for the affected Windows configuration; sign-in success has not been established. Choose the supported authentication mode and verify an actual cache connection and sign-in on a representative Windows host under its deployed account and sign-in policies. The primary database connection uses the same driver, so a raw database connection string with this mode and ID is affected in the same way. Deployments that do not use the affected authentication mode and client ID are not implicated by this change.

The other Entra modes (Managed Identity, Default, Service Principal, Password and Integrated) use SqlClient's updated identity stack [E9]: `Azure.Core` 1.47.3 → 1.50.0, `Azure.Identity` 1.16.0 → 1.17.1, `Microsoft.Identity.Client` 4.76.0 → 4.84.2, `Microsoft.Identity.Client.Extensions.Msal` 4.76.0 → 4.78.0, and `Microsoft.IdentityModel.Abstractions` 7.7.1 → 8.14.0. The remediation run used Linux and had no Azure account; none of these modes was exercised, so sign-in remains unverified for the primary SQL Server database and the SQL Server distributed cache.

**Decision for affected deployments (AAP §0.10.2).** The required cache package sets the minimum SqlClient version to 6.1.7; the remediation restore with 6.1.1 exited 1 with NU1605 (`X/w/G5/downgrade-control/restore.log`). No source or configuration remedy is allow-listed. Disabling certificate validation is not an option. The opt-in flag does not restore browser sign-in for the built-in ID; that would need a source change that sets a caller-supplied application ID whose registration allows the loopback redirect. Decide whether to proceed after the relevant operator validation, authorise a compatibility change outside the plan, or keep affected deployments on .NET 9 (E30). The ordinary SQL Server startup check does not clear either halt. No success criterion exercised a pin or this sign-in mode, so the SC1–SC7 results stand; the unchanged-behaviour invariant is unmet for affected deployments only.

### E27 Package behaviour changes without a permitted remedy

Claim: the new framework and package versions change behaviour that no allow-listed change restores: the Newtonsoft MVC formatter stops reading a JSON body at the model-error limit (halt), failed outbound HTTP requests gain two Information log entries (halt), typed-setting error output changes and admin saves would change the persisted format (halt), and Facebook sign-in moves from Graph API v14.0 to v22.0 (halt). Source: remediation-run probes, scans, startups and host-log snapshots under `X/w/G6b/`, and the linked upstream sources.

**Newtonsoft JSON input stops at the model-error limit (halt).** An in-process test-server probe (remediation run; no network port) registers `AddControllers().AddNewtonsoftJson(o => o.SerializerSettings.ContractResolver = new DefaultContractResolver())` as `AddNopMvc` does, sets `MaxModelValidationErrors = 2` and posts JSON to a `[FromBody]` model with `int`, `bool` and `Guid` fields followed by an `int` field `Later`. From `X/w/G6b/newtonsoft/`, `dotnet run --project Probe.csproj --framework net9.0` and `dotnet run --project Probe.csproj --framework net10.0` both exited 0 (`newtonsoft-9.log`, `newtonsoft-10.log`; source `Program.cs`, `Probe.csproj`).

| JSON body | BASE: runtime 9.0.23, formatter 9.0.9 | Target: runtime 10.0.16, formatter 10.0.16 |
| --- | --- | --- |
| Three invalid leading values, then `"Later":42` | 400; 2 model-state errors (one message-only error, one `TooManyModelErrorsException`); model null; `Later` read as 42 | 400; the same 2 errors; model null; `Later` never read |
| All four values valid | 200; 0 errors; `Later` bound to 42 | 200; 0 errors; `Later` bound to 42 |

The formatter's former behaviour is the cause of the CPU denial of service (CWE-407; advisory and baseline status in E30). The probe shows the BASE package still continuing. The probed package files equal the published ones byte for byte: `X/publish-t10` holds the 10.0.16 file and `X/publish-t9` the 9.0.9 file (SHA-256 in `X/w/G6b/newtonsoft-switch-scan.txt`).

Consumer audit (remediation run): `git grep -niE 'FromBody|ApiController|BindingSource\.Body|Request\.Body|ReadFromJsonAsync' -- 'src/*.cs'` on the delivered snapshot (`X/w/G6b/formatter-consumers.rerun.txt`).

| Consumer | Reach |
| --- | --- |
| Global registration | `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/ServiceCollectionExtensions.cs:331` adds the formatter for every MVC controller, including those of loaded plugins. No code sets `MaxModelValidationErrors`, so the MVC default of 200 applies. |
| Core and the 27 bundled plugins | No `[FromBody]`, `[ApiController]`, `BindingSource.Body` or `ReadFromJsonAsync` in production code, so no bundled action binds a JSON body. |
| Direct body reads | The Brevo, Zettle, PayPal Commerce and Avalara webhook handlers read `Request.Body` with a `StreamReader`, which bypasses the formatter. |
| Remaining matches | A binder comment (`NopModelBinderProvider.cs:19`) and a unit test asserting that the Nop binder leaves body sources to MVC (`NopModelBinderProviderTests.cs:15`). |
| Third-party plugins | Any loaded action binding a JSON body with more invalid values than the limit stops reading at the limit. |

Options tried: neither formatter assembly contains an `AppContext` switch (remediation-run scan, `X/w/G6b/newtonsoft-switch-scan.txt`), so no documented runtime switch exists; an earlier 10.0 patch, or 9.0.9 on the target, breaks the one-patch version set, and those 10.0 patches are listed as vulnerable. Restoring the old reading needs a replacement input formatter outside the allow-list, which would reintroduce the advisory's CPU exposure; raising `MaxModelValidationErrors` in `AddNopMvc` only moves the stop point and is also outside the allow-list. Unmet invariant: unchanged observable behaviour (K1) for JSON bodies whose invalid values reach the limit. Status, error count and the null model stay the same, but later values are no longer read, so their setters and converters no longer run. This is a measured change, separate from the unverified third-party source coverage in E16. For a user decision: accept the upstream security hardening, authorise a compatibility change outside the plan, or keep affected deployments on the baseline runtime (E30).

**Failed outbound HTTP requests gain two log entries (halt).** Both running hosts load `Microsoft.Extensions.Http` from their ASP.NET Core shared framework (remediation run, `/proc/<pid>/maps`: `Microsoft.AspNetCore.App/10.0.16` on the target, `Microsoft.AspNetCore.App/9.0.23` on BASE). The [10.0.16 helper](https://github.com/dotnet/runtime/blob/v10.0.16/src/libraries/Microsoft.Extensions.Http/src/Logging/LogHelper.cs) adds EventId 104 (`RequestFailed`, `RequestPipelineFailed`) at Information, "HTTP request failed after {ElapsedMilliseconds}ms", written with the exception; the [9.0.0 helper](https://github.com/dotnet/runtime/blob/v9.0.0/src/libraries/Microsoft.Extensions.Http/src/Logging/LogHelper.cs) defines only events 100–103. The handlers log it only for an [`HttpRequestException`](https://github.com/dotnet/runtime/blob/v10.0.16/src/libraries/Microsoft.Extensions.Http/src/Logging/LoggingHttpMessageHandler.cs#L76-L80), so timeouts and cancellations are not logged. Nop.Web configures no `Logging` section, so the default Information level applies.

Paired probe (remediation run): from `X/w/G6b/httplog/`, `dotnet build Probe.csproj -c Release -f net9.0` and `dotnet build Probe.csproj -c Release -f net10.0`, then `dotnet bin/Release/net9.0/Probe.dll` and `dotnet bin/Release/net10.0/Probe.dll`, each exit 0 (`run-net9.0.log`, `run-net10.0.log`, `probe-counts.txt`). The probe keeps the web host's default logging and sends the scheduler's form POST to `/scheduletask/runtask` through the `default` client to a closed loopback port.

| One refused request | BASE: runtime 9.0.23 | Target: runtime 10.0.16 |
| --- | --- | --- |
| Caller outcome | `HttpRequestException`, connection refused | Same |
| Console records | `LogicalHandler[100]`, `ClientHandler[100]` | The same two, then `ClientHandler[104]` and `LogicalHandler[104]`, each with the full exception stack |
| Console lines | 4 | 39 |

Host logs (remediation run): snapshot copies of the running hosts' console logs, counted by category from each host's last start to the snapshot, 19.4 minutes on BASE and 18.1 minutes on the target (`X/w/G6b/hostlogs/`, `eventid104-counts.txt`). Every outbound request succeeded on both hosts, so neither logged EventId 104.

| Host-log measure | BASE host | Target host |
| --- | --- | --- |
| "HTTP request failed after" lines; EventId 104 records | 0; 0 | 0; 0 |
| Scheduler self-POST (`default` client, `TaskScheduler`) | 23, 71.3 per hour | 22, 73.1 per hour |
| Admin dashboard news feed (`NopHttpClient`, `HomeModelFactory`) | 9 | 9 |
| Keep-alive task (`StoreHttpClient`, `KeepAliveTask`) | 3 | 3 |
| Messages of events 100 and 101 | Same texts on both hosts | Same texts on both hosts |

Earlier paired review runs (not repeated in this pass) observed the same two Information records with exception stacks per failed outbound request. The scheduler self-POST was refused at host startup. In the container, it failed repeatedly because the store URL named a host-published port that the container could not reach.

| Earlier review measure | BASE | Target |
| --- | --- | --- |
| Host stdout, EventId 104 records at startup | 0 | 4 |
| Container stdout, EventId 104 records in about one hour | 0 | 110 |
| Container log, total lines over the same workload | 3,985 | 5,878 (+47%) |

The store's own log rows were unchanged in those comparisons; `src/Libraries/Nop.Services/ScheduleTasks/TaskScheduler.cs:208-223` catches the scheduler failure on both runtimes. At the remediation run's measured target cadence of 73.1 self-POSTs per hour, two entries per failure would add about 146 records per hour if every call failed. That is a projection, not an observed hourly count.

Halt: unchanged logging (Rule 1, K1) is not met for failed outbound requests. No allow-listed remedy restores the baseline output. Setting `System.Net.Http.HttpClient` to `Warning` through `Logging:LogLevel` requires an out-of-scope configuration change and would also hide events 100 and 101. For a user decision: accept the new entries, authorise a filter and its trade-off, or keep the baseline runtime (E30) where unchanged logging is required.

**Typed-setting diagnostics and persisted format change (halt).** Paired startup (remediation run): copies of `X/publish-t10` and `X/publish-t9` as `X/w/G6b/bad10` and `X/w/G6b/bad9`, each with an `App_Data/appsettings.json` built from the installed target's file, `ConnectionStrings:DataProvider` set to `foo` and a dummy connection string, started with `dotnet Nop.Web.dll` (`X/w/G6b/startup-bad10.*`, `X/w/G6b/startup-bad9.*`).

| `DataProvider` set to `foo` | BASE: runtime 9.0.23 | Target: runtime 10.0.16 |
| --- | --- | --- |
| Exit and listener | Exit 134 after 1.8 s; never listened | Exit 134 after 1.3 s; never listened |
| Outer message (stderr) | "Failed to convert configuration value at 'ConnectionStrings:DataProvider' to type 'Nop.Data.DataProviderType'." | "Failed to convert configuration value 'foo' at 'ConnectionStrings:DataProvider' to type 'Nop.Data.DataProviderType'." |
| Inner messages | "foo is not a valid value for DataProviderType." and "Requested value 'foo' was not found." | Same |
| Origin | `BindApplicationSettings` (`ServiceCollectionExtensions.cs:79`), called from `Program.Main` before the host is built | Same |

The shared-framework binder resource reads `Failed to convert configuration value at '{0}' to type '{1}'.` in 9.0.23 and `Failed to convert configuration value '{0}' at '{1}' to type '{2}'.` in 10.0.16 (`X/w/G6b/binder-resource-strings.txt`); [dotnet/runtime#116677](https://github.com/dotnet/runtime/pull/116677) made the change (`X/w/G6b/binder-pr116677-strings.txt`). The inner messages already named the value on BASE, so the console and the host's stdout log carried it on both runtimes; the new exposure is the outer message, so a sink that records only the exception message now carries the value too. Only non-string settings are converted, so the value is normally a mistyped number, flag or name; a secret appears only if placed in such a setting.

**Measured bind.** The same framework change [keeps JSON `null` values as null](https://learn.microsoft.com/en-us/dotnet/core/compatibility/extensions/10.0/configuration-null-values-preserved). A binder probe (remediation run) of the null settings the installer writes (`X/w/G6b/binder/`, `run-net9.0.log`, `run-net10.0.log`; both exit 0) bound `Collation` and `CharacterSet` as `""` on BASE and null on the target, and `SQLCommandTimeout` and `ScheduleTaskRunTimeout` as null on both. Provider consumers test those strings with `string.IsNullOrEmpty` or `string.IsNullOrWhiteSpace` (`MsSqlDataProvider.cs:64`, `MySqlDataProvider.cs:85-89`, `PostgreSqlDataProvider.cs:131-135`, `NopMySql5TypeMap.cs:17-20`), so their meaning is unchanged.

**Admin write (code-traced, not exercised).** The POST action maps into the bound `DataConfig` and calls `AppSettingsHelper.SaveAppSettings` (`src/Presentation/Nop.Web/Areas/Admin/Controllers/SettingController.cs:206–226`). The model-to-config map ignores `Collation` and `CharacterSet` (`src/Presentation/Nop.Web/Areas/Admin/Infrastructure/Mapper/AdminMapperConfiguration.cs:220–222`), leaving their bound values intact. `src/Libraries/Nop.Core/Configuration/AppSettingsHelper.cs:48–65` serializes the configuration with `JToken.FromObject` and writes it, so saving would persist `""` on BASE and JSON `null` on the target for both unset settings.

**Options and invariants (AAP §0.10.2).** The binder has no documented compatibility switch; `System.Resources.UseSystemResourceKeys` substitutes resource keys, restoring neither the old message nor the old binding. Keeping the baseline binder on the target is outside the mandated framework. No source workaround was tried: restoring outer-message text without changing failure handling and normalizing the two unset values at save time would require changes outside the allow-list. Rule 1's error and logging output (K1, measured) and persisted-format (B3, traced) invariants are not met. SC5 exercises valid startup, not this failure or an admin settings save; the recorded criterion verdicts stand.

Decision awaited: proceed with both invariants still unmet and keep secrets out of typed settings, authorise compatibility work and verify both paths, or keep affected deployments on the baseline runtime (E30).

**Facebook sign-in moves from Graph API v14.0 to v22.0 (halt).** A reflection probe (remediation run) read the three `FacebookDefaults` endpoints, and the matching `FacebookOptions` defaults, from each package (`X/w/G6b/facebook/`; `run-net9.0.log`, `run-net10.0.log`; both exit 0). The probed files equal the plugin's published copies in `X/publish-t9` and `X/publish-t10` (`sha256.txt`).

| `FacebookDefaults` field | BASE: package 9.0.9, runtime 9.0.23 | Target: package 10.0.16, runtime 10.0.16 |
| --- | --- | --- |
| `AuthorizationEndpoint` | `https://www.facebook.com/v14.0/dialog/oauth` | `https://www.facebook.com/v22.0/dialog/oauth` |
| `TokenEndpoint` | `https://graph.facebook.com/v14.0/oauth/access_token` | `https://graph.facebook.com/v22.0/oauth/access_token` |
| `UserInformationEndpoint` | `https://graph.facebook.com/v14.0/me` | `https://graph.facebook.com/v22.0/me` |

[dotnet/aspnetcore#59387](https://github.com/dotnet/aspnetcore/pull/59387) changed the three defaults in the required `Microsoft.AspNetCore.Authentication.Facebook` 10.0.16 package (`pr59387-defaults.txt`; plugin manifest, line 61). The bundled registrar sets credentials, `SaveTokens` and the remote-failure handler but does not set endpoints (`src/Plugins/Nop.Plugin.ExternalAuth.Facebook/Infrastructure/FacebookAuthenticationRegistrar.cs:21–46`). The package defaults therefore change the initial authorization redirect as well as the token and profile URLs, independently of whether a live sign-in completes.

**Options and invariant (AAP §0.10.2).** Pinning the old package on the target would violate the shared patch requirement. Overriding endpoints would require a registrar change outside the allow-list, and reverting to v14.0 is not viable: Meta's [version table](https://developers.facebook.com/docs/graph-api/changelog/versions) lists its availability ending on 17 September 2024 and v22.0 availability through 20 May 2027. No downgrade or override was tried; the required package and registrar remain unchanged. The OAuth endpoint contract is not preserved (K1). Live v22.0 sign-in, token exchange and profile retrieval remain unverified; SC5 confirmed the plugin loaded, not that its sign-in flow worked (E18).

Decision awaited: proceed with the changed contract only after sandbox verification with a Facebook test app, authorise separate compatibility work against a supported endpoint if needed, or defer rollout for affected deployments.

Refine review: the review added `SettingServiceTests.BindInvalidTypedConfigurationValueReportsPathAndTypeOnly` (`src/Tests/Nop.Tests/Nop.Services.Tests/Configuration/SettingServiceTests.cs`). Without reading the database (its fixture still sets up SQLite), it binds `ConnectionStrings:DataProvider` = `foo` into `DataConfig` through the binder call of `BindApplicationSettings` and asserts the BASE outer message, then both inner messages. It passed 3 of 3 runs on BASE (runtime 9.0.23) and failed 3 of 3 on the target (runtime 10.0.16), whose outer message adds the rejected value; the inner messages match on both runtimes (startup table above). Source: `dotnet test src/Tests/Nop.Tests --filter "FullyQualifiedName~SettingServiceTests.BindInvalidTypedConfigurationValueReportsPathAndTypeOnly"`, three runs per side. The JSON, logging and Facebook halts still rest on the probes and source evidence above; the other settings, distributed-cache serialization and type-converter edge cases pass on both sides (E13).

### E28 Restore assets of the 48 direct package declarations

Claim: the remediation run resolved all 48 direct declarations at their pinned versions; the table records what each consuming project selected. Source: `git grep -n '<PackageReference' HEAD -- '*.csproj'`, each project's `net10.0` target in `X/out-t10/assets/<Project>.project.assets.json`, `X/out-t10/restore.log`, and `X/publish-t10/runtimes/`. Extractor and full asset paths: `X/w/G2b/extract_assets.py` and `X/w/G2b/restore-assets.json`. `—` means no entry; `_._` is a placeholder. Files on disk establish presence, not runtime use (E18, E19).

| Consuming project | Package | Resolved | Class | Compile | Runtime | Build / buildTransitive | runtimeTargets (RIDs) |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Nop.Core | Autofac.Extensions.DependencyInjection | 10.0.0 | Regular | 1: `lib/net8.0/Autofac.Extensions.DependencyInjection.dll` | 1 (same as compile) | — | — |
| Nop.Core | AutoMapper | 14.0.0 | Regular | 1: `lib/net8.0/AutoMapper.dll` | 1 (same as compile) | — | — |
| Nop.Core | Azure.Identity | 1.17.1 | Regular | 1: `lib/net8.0/Azure.Identity.dll` | 1 (same as compile) | — | — |
| Nop.Core | Humanizer | 2.14.1 | Metapackage (dependencies below) | — | — | — | — |
| Nop.Core | Microsoft.AspNetCore.Mvc.NewtonsoftJson | 10.0.16 | Regular | 1: `lib/net10.0/Microsoft.AspNetCore.Mvc.NewtonsoftJson.dll` | 1 (same as compile) | — | — |
| Nop.Core | Microsoft.AspNetCore.Mvc.Razor.RuntimeCompilation | 10.0.16 | Regular | 1: `lib/net10.0/Microsoft.AspNetCore.Mvc.Razor.RuntimeCompilation.dll` | 1 (same as compile) | 1: `buildTransitive/net10.0/Microsoft.AspNetCore.Mvc.Razor.RuntimeCompilation.targets` | — |
| Nop.Core | Microsoft.Extensions.Caching.StackExchangeRedis | 10.0.16 | Regular | 1: `lib/net10.0/Microsoft.Extensions.Caching.StackExchangeRedis.dll` | 1 (same as compile) | — | — |
| Nop.Core | Microsoft.Extensions.Caching.SqlServer | 10.0.16 | Regular | 1: `lib/net10.0/Microsoft.Extensions.Caching.SqlServer.dll` | 1 (same as compile) | — | — |
| Nop.Core | Nito.AsyncEx.Coordination | 5.1.2 | Regular | 1: `lib/netstandard2.0/Nito.AsyncEx.Coordination.dll` | 1 (same as compile) | — | — |
| Nop.Core | System.IO.FileSystem.AccessControl | 5.0.0 | Regular | 1: `ref/netstandard2.0/System.IO.FileSystem.AccessControl.dll` | 1: `lib/netstandard2.0/System.IO.FileSystem.AccessControl.dll` | — | 1: win |
| Nop.Core | System.Linq.Async | 7.0.0 | Regular | 1: `ref/net10.0/System.Linq.Async.dll` | 1: `lib/net10.0/System.Linq.Async.dll` | — | — |
| Nop.Data | FluentMigrator | 7.1.0 | Regular | 1: `lib/netstandard2.0/FluentMigrator.dll` | 1 (same as compile) | — | — |
| Nop.Data | FluentMigrator.Runner | 7.1.0 | Regular | 1: `lib/netstandard2.0/FluentMigrator.Runner.dll` | 1 (same as compile) | — | — |
| Nop.Data | linq2db | 5.4.1 | Regular | 1: `lib/net6.0/linq2db.dll` | 1 (same as compile) | — | — |
| Nop.Data | Microsoft.Data.SqlClient | 6.1.7 | Regular | 1: `ref/net9.0/Microsoft.Data.SqlClient.dll` | 1: `lib/net9.0/Microsoft.Data.SqlClient.dll` | — | 2: unix, win |
| Nop.Data | MySqlConnector | 2.4.0 | Regular | 1: `lib/net9.0/MySqlConnector.dll` | 1 (same as compile) | — | — |
| Nop.Data | Npgsql | 9.0.3 | Regular | 1: `lib/net8.0/Npgsql.dll` | 1 (same as compile) | — | — |
| Nop.Data | System.Configuration.ConfigurationManager | 10.0.16 | Regular | 1: `lib/net10.0/System.Configuration.ConfigurationManager.dll` | 1 (same as compile) | 0 (`_._`) | — |
| Nop.Data | System.Net.NameResolution | 4.3.0 | Framework-supplied (NU1510) | 0 (`_._`) | — | — | win (`_._` only) |
| Nop.Services | ClosedXML | 0.105.0 | Regular | 1: `lib/netstandard2.1/ClosedXML.dll` | 1 (same as compile) | — | — |
| Nop.Services | Google.Apis.Auth | 1.70.0 | Regular | 1: `lib/net6.0/Google.Apis.Auth.dll` | 1 (same as compile) | — | — |
| Nop.Services | HarfBuzzSharp.NativeAssets.Linux | 8.3.1.1 | Native-asset | 0 (`_._`) | 0 (`_._`) | — | 11: linux-arm, linux-arm64, linux-loongarch64, linux-musl-arm, linux-musl-arm64, linux-musl-loongarch64, linux-musl-riscv64, linux-musl-x64, linux-riscv64, linux-x64, linux-x86; `libHarfBuzzSharp.so`: 11/11 in web publish |
| Nop.Services | MailKit | 4.13.0 | Regular | 1: `lib/net8.0/MailKit.dll` | 1 (same as compile) | — | — |
| Nop.Services | Markdig | 0.42.0 | Regular | 1: `lib/net9.0/Markdig.dll` | 1 (same as compile) | — | — |
| Nop.Services | MaxMind.GeoIP2 | 5.3.0 | Regular | 1: `lib/net9.0/MaxMind.GeoIP2.dll` | 1 (same as compile) | — | — |
| Nop.Services | PdfRpt.Core | 1.5.16 | Regular | 1: `lib/netstandard2.0/PdfRpt.Core.dll` | 1 (same as compile) | — | — |
| Nop.Services | System.ServiceModel.Http | 8.1.2 | Regular | 1: `ref/net8.0/System.ServiceModel.Http.dll` | 1: `lib/net8.0/System.ServiceModel.Http.dll` | — | — |
| Nop.Services | SkiaSharp | 3.119.0 | Regular | 1: `ref/net8.0/SkiaSharp.dll` | 1: `lib/net8.0/SkiaSharp.dll` | — | — |
| Nop.Services | SkiaSharp.NativeAssets.Linux.NoDependencies | 3.119.0 | Native-asset | 0 (`_._`) | 0 (`_._`) | — | 11: linux-arm, linux-arm64, linux-loongarch64, linux-musl-arm, linux-musl-arm64, linux-musl-loongarch64, linux-musl-riscv64, linux-musl-x64, linux-riscv64, linux-x64, linux-x86; `libSkiaSharp.so`: 11/11 in web publish |
| Nop.Services | Svg.Skia | 3.0.6 | Regular | 1: `lib/net8.0/Svg.Skia.dll` | 1 (same as compile) | — | — |
| Nop.Services | System.Linq.Dynamic.Core | 1.6.7 | Regular | 1: `lib/net9.0/System.Linq.Dynamic.Core.dll` | 1 (same as compile) | — | — |
| Nop.Plugin.ExternalAuth.Facebook | Microsoft.AspNetCore.Authentication.Facebook | 10.0.16 | Regular | 1: `lib/net10.0/Microsoft.AspNetCore.Authentication.Facebook.dll` | 1 (same as compile) | — | — |
| Nop.Plugin.Misc.AzureBlob | Azure.Storage.Blobs | 12.24.0 | Regular | 1: `lib/net8.0/Azure.Storage.Blobs.dll` | 1 (same as compile) | — | — |
| Nop.Plugin.Misc.Brevo | brevo_csharp | 1.0.0 | Regular | 1: `lib/netstandard2.0/brevo_csharp.dll` | 1 (same as compile) | — | — |
| Nop.Plugin.MultiFactorAuth.GoogleAuthenticator | GoogleAuthenticator | 3.2.0 | Regular | 1: `lib/netstandard2.0/Google.Authenticator.dll` | 1 (same as compile) | — | — |
| Nop.Plugin.Tax.Avalara | Avalara.AvaTax | 23.5.0 | Regular | 1: `lib/netstandard2.0/Avalara.AvaTax.RestClient.dll` | 1 (same as compile) | — | — |
| Nop.Web.Framework | DeepL.net | 1.15.0 | Regular | 1: `lib/net5.0/DeepL.net.dll` | 1 (same as compile) | — | — |
| Nop.Web.Framework | FluentValidation.AspNetCore | 11.3.0 | Regular | 1: `lib/net6.0/FluentValidation.AspNetCore.dll` | 1 (same as compile) | — | — |
| Nop.Web.Framework | Google.Cloud.Translation.V2 | 3.4.0 | Regular | 1: `lib/netstandard2.0/Google.Cloud.Translation.V2.dll` | 1 (same as compile) | — | — |
| Nop.Web.Framework | LigerShark.WebOptimizer.Core | 3.0.477 | Regular | 1: `lib/net8.0/WebOptimizer.Core.dll` | 1 (same as compile) | 2: `build/LigerShark.WebOptimizer.Core.props`, `build/LigerShark.WebOptimizer.Core.targets` | — |
| Nop.Web.Framework | WebMarkupMin.AspNetCoreLatest | 2.19.0 | Regular | 1: `lib/net9.0/WebMarkupMin.AspNetCoreLatest.dll` | 1 (same as compile) | — | — |
| Nop.Web.Framework | WebMarkupMin.NUglify | 2.19.0 | Regular | 1: `lib/netstandard2.0/WebMarkupMin.NUglify.dll` | 1 (same as compile) | — | — |
| Nop.Tests | FluentAssertions | 7.2.0 | Regular | 1: `lib/net6.0/FluentAssertions.dll` | 1 (same as compile) | — | — |
| Nop.Tests | Microsoft.Data.Sqlite | 10.0.16 | Metapackage (dependencies below) | 0 (`_._`) | 0 (`_._`) | — | — |
| Nop.Tests | Microsoft.NET.Test.Sdk | 17.14.1 | Build-only | 0 (`_._`) | 0 (`_._`) | 2: `build/net8.0/Microsoft.NET.Test.Sdk.props`, `build/net8.0/Microsoft.NET.Test.Sdk.targets` | — |
| Nop.Tests | Moq | 4.20.72 | Regular | 1: `lib/net6.0/Moq.dll` | 1 (same as compile) | — | — |
| Nop.Tests | NUnit | 4.4.0 | Regular | 2: `lib/net8.0/nunit.framework.dll`, `lib/net8.0/nunit.framework.legacy.dll` | 2 (same as compile) | 1: `build/NUnit.props` | — |
| Nop.Tests | NUnit3TestAdapter | 5.1.0 | Build-only | — | — | 2: `build/netcoreapp3.1/NUnit3TestAdapter.props`, `build/netcoreapp3.1/NUnit3TestAdapter.targets` | — |

| Metapackage | Resolved dependency | Selected assets |
| --- | --- | --- |
| Humanizer | Humanizer.Core 2.14.1 | Compile and runtime: `lib/net6.0/Humanizer.dll`; 48 locale packages supply `Humanizer.resources.dll` satellites |
| Microsoft.Data.Sqlite | Microsoft.Data.Sqlite.Core 10.0.16 | Compile and runtime: `lib/net8.0/Microsoft.Data.Sqlite.dll` |
| Microsoft.Data.Sqlite | SQLitePCLRaw.bundle_e_sqlite3 2.1.14 | Compile and runtime: `lib/netstandard2.0/SQLitePCLRaw.batteries_v2.dll` |
| Microsoft.Data.Sqlite | SQLitePCLRaw.core 2.1.14 | Compile and runtime: `lib/netstandard2.0/SQLitePCLRaw.core.dll` |
| Microsoft.Data.Sqlite | SQLitePCLRaw.provider.e_sqlite3 2.1.14 | Compile and runtime: `lib/net6.0/SQLitePCLRaw.provider.e_sqlite3.dll` |
| Microsoft.Data.Sqlite | SQLitePCLRaw.lib.e_sqlite3 2.1.14 | 22 native RID entries; `libe_sqlite3.so` for linux-x64 and linux-musl-x64 in test output only, not web publish. `buildTransitive/net9.0/SQLitePCLRaw.lib.e_sqlite3.targets` |

### E29 Pre-existing integration, plugin, logging and security defects

Claim: Paired QA observed the same defects on BASE and the target; they are recorded, not fixed (Rule 1). Source: Paired runtime QA and the repository locations below, checked at both commits (`X/w/G8b/source-check.tsv`); later rows cite locations in files the migration did not change. Rows naming final acceptance QA or fresh closing verification cite those runs; S1–S33 are sourced after the replay table. The remediation run spot-checked existing hosts; it did not repeat external-account, outage or verbose-logging tests.

| Area | Item | Location |
| --- | --- | --- |
| Security — high | Hosting logs full query strings, including password-recovery tokens and customer GUIDs, at Information. When the application writes a log row, it keeps the query in `Log.PageUrl` and the verbatim Referer in `Log.ReferrerUrl`. | `Microsoft.AspNetCore.Hosting.Diagnostics[1]`/`[2]`; remediation run: both hosts returned 302 and logged both synthetic values (`X/w/G8b/recovery-info.log`). `src/Libraries/Nop.Services/Logging/DefaultLogger.cs:76–77`; `src/Libraries/Nop.Core/WebHelper.cs:92–99`, `src/Libraries/Nop.Core/WebHelper.cs:120–133`; `src/Libraries/Nop.Services/Messages/MessageTokenProvider.cs:1313`. |
| Security — high | At Trace and Debug, respectively, `ControllerActionInvoker[102]` and `DefaultViewComponentInvoker[1]` log model `ToString()` output: account and proxy passwords, installer admin password and connection string, Facebook/Brevo/Avalara/PayPal secrets, and Google Authenticator secret and codes. Never enable Debug/Trace logging in production. | `src/Presentation/Nop.Web/Models/Customer/LoginModel.cs:27`; `src/Presentation/Nop.Web/Models/Customer/RegisterModel.cs:38–45`; `src/Presentation/Nop.Web/Models/Customer/ChangePasswordModel.cs:10–23`; `src/Presentation/Nop.Web/Models/Install/InstallModel.cs:20–47`; `src/Presentation/Nop.Web/Areas/Admin/Models/Settings/SettingModel.cs:27`; `src/Plugins/Nop.Plugin.ExternalAuth.Facebook/Models/ConfigurationModel.cs:15`; `src/Plugins/Nop.Plugin.Misc.Brevo/Models/ConfigurationModel.cs:33`; `src/Plugins/Nop.Plugin.Tax.Avalara/Models/Configuration/ConfigurationModel.cs:46`; `src/Plugins/Nop.Plugin.Payments.PayPalCommerce/Models/Admin/ConfigurationModel.cs:56`; `src/Plugins/Nop.Plugin.MultiFactorAuth.GoogleAuthenticator/Models/AuthModel.cs:11–14`; `src/Plugins/Nop.Plugin.MultiFactorAuth.GoogleAuthenticator/Models/TokenModel.cs:12`. |
| Privacy — medium | At Debug, `DefaultViewComponentInvoker[1]` logs customer names, emails, phone numbers and addresses from header, cart and checkout models; `DefaultLinkGenerator[100]` logs the recovery token and customer GUID during link generation. | `src/Presentation/Nop.Web/Models/Common/HeaderLinksModel.cs:6–9`; `src/Presentation/Nop.Web/Models/ShoppingCart/ShoppingCartModel.cs:10–41`; `src/Presentation/Nop.Web/Models/Checkout/OnePageCheckoutModel.cs:5–13`; `src/Presentation/Nop.Web/Models/Common/AddressModel.cs:20–83`; `src/Libraries/Nop.Services/Messages/MessageTokenProvider.cs:1313`. |
| Privacy — low | When enabled, the failed-login activity comment stores the attempted email address, including mistyped or unknown addresses, against the guest customer. | `src/Presentation/Nop.Web/Controllers/CustomerController.cs:510–511`; `src/Libraries/Nop.Services/Logging/CustomerActivityService.cs:94–97`, `src/Libraries/Nop.Services/Logging/CustomerActivityService.cs:115–131`. |
| Facebook | A forged-state `/signin-facebook` callback returned an empty HTTP 500 because `OnRemoteFailure` dereferences null `context.Properties`. | `src/Plugins/Nop.Plugin.ExternalAuth.Facebook/Infrastructure/FacebookAuthenticationRegistrar.cs:36–43`. |
| Facebook | A previously accepted data-deletion `signed_request` can be replayed; the callback validates the signature but does not check `expires`. | `src/Plugins/Nop.Plugin.ExternalAuth.Facebook/Controllers/FacebookDataDeletionController.cs:62–108`. |
| ECB rates | Admin live rates waited 100 seconds on an unreachable ECB endpoint, with no retry or circuit breaker. The failure misleadingly appeared as an unsupported primary currency for the tested non-euro currency. | `src/Plugins/Nop.Plugin.ExchangeRate.EcbExchange/EcbExchangeRateProvider.cs:69–70`, `src/Plugins/Nop.Plugin.ExchangeRate.EcbExchange/EcbExchangeRateProvider.cs:100–111`; `src/Presentation/Nop.Web/Areas/Admin/Controllers/CurrencyController.cs:80–92`. |
| ECB rates | The feed parser reads `1,5` as 15 and accepts negative rates, including parentheses notation. The client does not decompress gzip; an HTML page without the expected feed nodes triggers a logged null-reference exception. | `src/Plugins/Nop.Plugin.ExchangeRate.EcbExchange/EcbExchangeRateProvider.cs:69–102`; `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/ServiceCollectionExtensions.cs:445`; `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/HttpClientBuilderExtensions.cs:16–25`. |
| EU VAT | Saving a changed VAT number on `/customer/info` waited 60 seconds when VIES was unreachable. | `src/Presentation/Nop.Web/Controllers/CustomerController.cs:1277–1285`; `src/Libraries/Nop.Services/Tax/CheckVatService.cs:116–132`. |
| EU VAT | The NewVATSubmitted email shows the submitted VAT number in “Received name,” not the name returned by VIES. | `src/Presentation/Nop.Web/Controllers/CustomerController.cs:864–868`, `src/Presentation/Nop.Web/Controllers/CustomerController.cs:1284–1290`; `src/Libraries/Nop.Services/Messages/WorkflowMessageService.cs:2535–2539`; `src/Libraries/Nop.Services/Installation/InstallRequiredData.cs:843–845`. |
| Mail | The default email account is installed with `MaxNumberOfEmails` set to zero, so the queue sends nothing until an administrator saves a positive limit. | `src/Libraries/Nop.Services/Installation/InstallRequiredData.cs:694–709`; `src/Libraries/Nop.Services/Messages/QueuedMessagesSendTask.cs:51`; `src/Presentation/Nop.Web/Areas/Admin/Validators/Messages/EmailAccountValidator.cs:19–20`. |
| Mail | The app sets no SMTP timeout. When the server accepted a connection but did not greet, the send task waited for MailKit’s 120-second timeout. | `src/Libraries/Nop.Services/Messages/SmtpBuilder.cs:120–135`. |
| Redis cache | Clear cache in Redis mode invokes `FLUSHDB` and fails unless admin mode (`allowAdmin`) is enabled. | `src/Presentation/Nop.Web/Areas/Admin/Controllers/CommonController.cs:382–386`; `src/Libraries/Nop.Services/Caching/RedisCacheManager.cs:80–84`; `src/Libraries/Nop.Services/Caching/RedisConnectionWrapper.cs:200–210`. |
| Redis cache | A Redis outage returned HTTP 500 for every request tested in Redis cache mode. There is no local fallback; requests recovered once Redis returned. | `src/Presentation/Nop.Web.Framework/Infrastructure/NopStartup.cs:112–116`; `src/Libraries/Nop.Core/Caching/DistributedCacheManager.cs:111–117`, `src/Libraries/Nop.Core/Caching/DistributedCacheManager.cs:161–177`. |
| Redis cache | An unreachable Redis server aborted startup in Redis cache mode while the host was loading common settings. | `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/ApplicationBuilderExtensions.cs:224–231`; `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/ServiceCollectionExtensions.cs:223–228`; `src/Libraries/Nop.Services/Configuration/SettingService.cs:496–502`. |
| SQL Server cache | Enabling SQL Server distributed cache does not create its table. The tested hosts aborted at startup until it was provisioned; dropping it while running made requests return HTTP 500. | `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/ServiceCollectionExtensions.cs:214–221`; `src/Libraries/Nop.Services/Caching/MsSqlServerCacheManager.cs:23–29`; `src/Libraries/Nop.Core/Caching/DistributedCacheManager.cs:111–117`. |
| SQL Server and Redis cache | On both runtimes, the admin dashboard news card stayed empty on serialized cache hits: `RssFeed` (`Nop.pres.admin.official.news`) lacks a parameterless constructor. Each hit logs “No access to the news…” at error level (`JsonSerializationException`). | `src/Presentation/Nop.Web/Areas/Admin/Factories/HomeModelFactory.cs:365,408`; `src/Presentation/Nop.Web/Areas/Admin/Infrastructure/Cache/NopModelCacheDefaults.cs:10`; `src/Libraries/Nop.Core/Caching/DistributedCacheManager.cs:117,218`; `src/Libraries/Nop.Core/Rss/RssFeed.cs:20,32`. Final acceptance QA, running-application part 4: SQL Server `Log` IDs 31 and 32 (baseline), 49 and 50 (target); `admin-dashboard-net10.png` in that part's evidence. |
| Redis cache (synchronized memory) | In the default distributed-cache mode (`redissynchronizedmemory`), a Redis outage caused an unhandled `RedisConnectionException` in the `BatchPublishChangeEvents` timer path. Both hosts exited 134: baseline after about 3.6 s; target after two HTTP 200 responses. Neither recovered when Redis returned. | `src/Libraries/Nop.Core/Configuration/DistributedCacheConfig.cs:15,20`; `src/Libraries/Nop.Services/Caching/RedisSynchronizedMemoryCache.cs:54,130–154`; `src/Libraries/Nop.Services/Caching/RedisConnectionWrapper.cs:70,128,194`. Final acceptance QA, running-application part 4: `host-mssql9b-rsm.log:637` and `host-mssql10b-rsm2.log:169` in that part's evidence. |
| SQL Server cache | The scheduler’s `DistributedCacheLocker` uses a non-atomic check-then-set. Four concurrent “Send emails” `RunNow` calls across two instances in `sqlserver` mode delivered one queued email twice in 6 of 7 target rounds and 4 of 6 baseline rounds. | `src/Libraries/Nop.Core/Caching/DistributedCacheLocker.cs:36,41` (`GetStringAsync`, `SetStringAsync`); `src/Libraries/Nop.Services/ScheduleTasks/ScheduleTaskRunner.cs:141`. Final acceptance QA, running-application part 4: `lock_rounds.py` output and Mailpit delivery counts in that part's evidence. |
| Multi-submit forms | With identity encoding, only one admin action was reachable (varied across restarts); browser compression accepted all tested buttons. The storefront cart instance is recorded in E21 (Storefront). | Shared `FormValueRequired`: `src/Presentation/Nop.Web.Framework/Controllers/FormValueRequiredAttribute.cs:55–82`; `src/Presentation/Nop.Web/Areas/Admin/Controllers/EmailAccountController.cs:198,232,251,270`. |
| Scheduling | `POST /scheduletask/runtask` accepts anonymous requests without an antiforgery token. Admin `RunNow` requires permission but can execute via GET without an antiforgery token. | `src/Presentation/Nop.Web/Controllers/ScheduleTaskController.cs:21–32`; `src/Libraries/Nop.Services/ScheduleTasks/ScheduleTaskService.cs:62–68`; `src/Presentation/Nop.Web/Areas/Admin/Controllers/ScheduleTaskController.cs:110–119`. Remediation run: both hosts returned HTTP 204 with no task specified (`X/w/G8b/scheduler-no-task.log`). |
| Plugin startup | `WebAppTypeFinder` enumerates `ConcurrentDictionary` values; equal startup orders and route priorities have no tie-breaker. Across starts the `IThumbService` winner (AzureBlob or CloudflareImages), Omnisend admin form URL and admin menu order varied. | `src/Libraries/Nop.Core/Infrastructure/WebAppTypeFinder.cs:23`, `src/Libraries/Nop.Core/Infrastructure/WebAppTypeFinder.cs:237`; `src/Libraries/Nop.Core/Infrastructure/NopEngine.cs:112–121`; `src/Plugins/Nop.Plugin.Misc.AzureBlob/Infrastructure/PluginNopStartup.cs:24–46`; `src/Plugins/Nop.Plugin.Misc.CloudflareImages/Infrastructure/PluginNopStartup.cs:26–48`; `src/Presentation/Nop.Web.Framework/Mvc/Routing/RoutePublisher.cs:41–50`; `src/Plugins/Nop.Plugin.Misc.Omnisend/Infrastructure/RouteProvider.cs:17–31`; `src/Presentation/Nop.Web/Infrastructure/RouteProvider.cs:797`; `src/Presentation/Nop.Web.Framework/Infrastructure/NopStartup.cs:310–318`; `src/Presentation/Nop.Web.Framework/Menu/AdminMenu.cs:1077–1081`; `src/Libraries/Nop.Services/Events/EventPublisher.cs:20–30`. |
| Plugin: Brevo | Admin error bars did not appear: newlines in API errors inserted through `Html.Raw` break the notification script’s string literal. | `src/Plugins/Nop.Plugin.Misc.Brevo/Controllers/BrevoController.cs:154–160`; `src/Presentation/Nop.Web/Areas/Admin/Views/Shared/Notifications.cshtml:16–20`. |
| Plugin: Zettle | Configuration errors direct the operator to the log, but the account lookup disables error logging; no corresponding `Log` row was written. | `src/Plugins/Nop.Plugin.Misc.Zettle/Controllers/ZettleAdminController.cs:112–122`; `src/Plugins/Nop.Plugin.Misc.Zettle/Services/ZettleService.cs:98–120`, `src/Plugins/Nop.Plugin.Misc.Zettle/Services/ZettleService.cs:772–775`. |
| Plugin: Avalara | The configuration page raises a script error when it calls `setOptions` on an undefined country selector. | `src/Plugins/Nop.Plugin.Tax.Avalara/Views/ItemClassification/_ItemClassificationConfiguration.cshtml:28–39`. |
| Plugin: AzureBlob | Unreachable storage returned HTTP 500 on product pages after about 25 seconds despite Azure SDK retries; the plugin has no fallback to local thumbnails. | `src/Plugins/Nop.Plugin.Misc.AzureBlob/Services/AzureThumbService.cs:51–80`, `src/Plugins/Nop.Plugin.Misc.AzureBlob/Services/AzureThumbService.cs:96–108`. |
| Plugin: CloudflareImages | Failed thumbnail uploads are swallowed without an application log entry; product images disappear. | `src/Plugins/Nop.Plugin.Misc.CloudflareImages/Services/CloudflareImagesHttpClient.cs:81–91`; `src/Plugins/Nop.Plugin.Misc.CloudflareImages/Services/CloudflareThumbService.cs:77–89`. |
| Plugin: Avalara | The tax SDK path sets no application timeout; a stalled call waited the full 900 seconds allowed by the test proxy. | `src/Plugins/Nop.Plugin.Tax.Avalara/Services/AvalaraTaxManager.cs:1841–1859`. |
| Plugin webhooks | Zettle, PayPal Commerce, Brevo and Avalara returned HTTP 200 for tested malformed or unauthenticated deliveries instead of surfacing rejection. Avalara item classification lacks a signature check and logs request headers at Information. | `src/Plugins/Nop.Plugin.Misc.Zettle/Controllers/ZettleWebhookController.cs:25–30`; `src/Plugins/Nop.Plugin.Payments.PayPalCommerce/Controllers/PayPalCommerceWebhookController.cs:28–33`; `src/Plugins/Nop.Plugin.Misc.Brevo/Controllers/BrevoWebhookController.cs:25–30`; `src/Plugins/Nop.Plugin.Tax.Avalara/Controllers/AvalaraWebhookController.cs:25–30`; `src/Plugins/Nop.Plugin.Tax.Avalara/Services/AvalaraTaxManager.cs:1771–1804`. |
| Plugin resilience | The tested Omnisend, Zettle, UPS, PayPal Commerce, Brevo and CloudflareImages calls made one attempt; the plugin paths have no retry policy or circuit breaker. | `src/Plugins/Nop.Plugin.Misc.Omnisend/Services/OmnisendHttpClient.cs:101`; `src/Plugins/Nop.Plugin.Misc.Zettle/Services/ZettleHttpClient.cs:110`; `src/Plugins/Nop.Plugin.Shipping.UPS/API/Rates/RateClient.cs:172`; `src/Plugins/Nop.Plugin.Payments.PayPalCommerce/Services/PayPalCommerceHttpClient.cs:128`; `src/Plugins/Nop.Plugin.Misc.Brevo/Services/MarketingAutomationHttpClient.cs:54`; `src/Plugins/Nop.Plugin.Misc.CloudflareImages/Services/CloudflareImagesHttpClient.cs:57`. |
| Security — high | V1: Both hosts exhibited stored script injection in product structured data; vendor and admin accounts could plant it, and it executed when anonymous visitors opened the product page. | `src/Presentation/Nop.Web/Factories/JsonLdModelFactory.cs:88,135,162,176`; `src/Presentation/Nop.Web.Framework/UI/NopHtmlHelper.cs:775`. |
| Security — medium | V2: Both hosts exhibited stored script injection in the Swiper admin grid through unescaped slide alternative text. | `src/Plugins/Nop.Plugin.Widgets.Swiper/Views/Configure.cshtml:139`. |
| Security — medium | V3: Both hosts stored and rendered an unsafe Swiper link that could execute script when followed. | `src/Plugins/Nop.Plugin.Widgets.Swiper/Views/_PublicInfo.Slide.cshtml:16`; `src/Plugins/Nop.Plugin.Widgets.Swiper/Controllers/WidgetSwiperController.cs:239–244`. |
| Security — medium | V4: With SVG uploads enabled (off by default), both hosts served SVGs containing active script in the store origin; vendors could also upload them. | `src/Libraries/Nop.Services/Media/PictureService.cs:839–857`; `src/Presentation/Nop.Web/Areas/Admin/Controllers/PictureController.cs:29–38`. |
| Security — medium | V5: Both hosts accepted RoxyFileman HTML uploads and served them as HTML from the store origin. | `src/Libraries/Nop.Services/Media/RoxyFileman/RoxyFilemanService.cs:42–55,194–199`; `src/Presentation/Nop.Web/Areas/Admin/Controllers/RoxyFilemanController.cs:310`. |
| Security — low | V6: Both hosts stored non-image content submitted as a picture; the decode failure was logged but did not reject the upload. | `src/Libraries/Nop.Services/Media/PictureService.cs:839–857,1004–1032`. |
| Security — low | V7: Both hosts returned HTTP 500 instead of a client error for invalid input in admin country lookup, storefront search, registration, picture upload filenames, address submission, Swiper slide editing, and RoxyFileman folder download. Closing search boundary below. | `src/Presentation/Nop.Web/Areas/Admin/Controllers/CountryController.cs:425–432`; `src/Presentation/Nop.Web/Controllers/CatalogController.cs:361`; `src/Presentation/Nop.Web/Factories/CatalogModelFactory.cs:1723,1740`; `src/Libraries/Nop.Services/Catalog/ProductService.cs:809`; `src/Presentation/Nop.Web/Controllers/CustomerController.cs:790`; `src/Presentation/Nop.Web/Areas/Admin/Controllers/PictureController.cs:29–38`; `src/Presentation/Nop.Web/Controllers/CustomerController.cs:1529–1552`; `src/Plugins/Nop.Plugin.Widgets.Swiper/Controllers/WidgetSwiperController.cs:229–240`; `src/Presentation/Nop.Web/Areas/Admin/Controllers/RoxyFilemanController.cs:205–210`. |
| Security — low | V8: Both hosts accepted a Swiper slide with a missing picture; the slide grid then returned HTTP 500, and the admin UI could not remove the slide. | `src/Plugins/Nop.Plugin.Widgets.Swiper/Controllers/WidgetSwiperController.cs:133–149,160–176,193–211`. |
| Security — low | V9: Both hosts saved defaults for invalid Swiper configuration input instead of rejecting it. | `src/Plugins/Nop.Plugin.Widgets.Swiper/Controllers/WidgetSwiperController.cs:100–119`. |
| Security — low | V10: Both hosts saved an address whose state belonged to a different country. | `src/Presentation/Nop.Web/Validators/Common/AddressValidator.cs:41–55`; `src/Presentation/Nop.Web/Controllers/CustomerController.cs:1543–1552`. |
| Security — medium | V11: Both hosts showed the full card number and CVV2 on the admin order page for Manual payments. | `src/Presentation/Nop.Web/Areas/Admin/Factories/OrderModelFactory.cs:570–588`; `src/Presentation/Nop.Web/Areas/Admin/Views/Order/_OrderDetails.Info.cshtml:538–562`. |
| Security — medium | S1: Both hosts left the auth cookie valid for `/customer/info` after sign-out; the server did not revoke it. | `src/Libraries/Nop.Services/Authentication/CookieAuthenticationService.cs:80–86,103–105`; security part 1 PE1; final part 3 `s_pe.json`. |
| Security — medium | S2: Both hosts kept other sessions signed in after a password change or reset; the installer sets `RequiredReLoginAfterPasswordChange` to `false`. | `src/Libraries/Nop.Core/Domain/Customers/CustomerSettings.cs:123`; `src/Libraries/Nop.Services/Installation/InstallRequiredData.cs:1550`; `src/Libraries/Nop.Services/Authentication/CookieAuthenticationService.cs:131–136`; security part 1 PE2; final part 3 `s_pe.json`. |
| Security — medium | S3: Both hosts allowed sign-in with the correct password after ten failures; the installer sets `FailedPasswordAllowedAttempts` to `0`, disabling lockout. | `src/Libraries/Nop.Core/Domain/Customers/CustomerSettings.cs:113`; `src/Libraries/Nop.Services/Installation/InstallRequiredData.cs:1548`; `src/Libraries/Nop.Services/Customers/CustomerRegistrationService.cs:161–171`; security part 1 PE13; final part 3 `s_pe.json`. |
| Security — medium | S4: Both hosts accepted the same Google Authenticator code in two logins, imposed no attempt limit, and allowed about five minutes of clock drift in either direction. | `src/Plugins/Nop.Plugin.MultiFactorAuth.GoogleAuthenticator/Controllers/AuthenticationController.cs:93–113`; `src/Plugins/Nop.Plugin.MultiFactorAuth.GoogleAuthenticator/Services/GoogleAuthenticatorService.cs:193–206`; security part 1 PE3 (`mfa_net*.json`); final part 3 `s_pe.json`, `s6_mfa.json`. |
| Security — low | S5: Both hosts let guests enroll in Google Authenticator, leaving a record with no customer and a blank row in the admin grid. | `src/Plugins/Nop.Plugin.MultiFactorAuth.GoogleAuthenticator/Controllers/AuthenticationController.cs:53–70`; `src/Plugins/Nop.Plugin.MultiFactorAuth.GoogleAuthenticator/Services/GoogleAuthenticatorService.cs:142–150`; security part 1 PE4; final part 3 `s_pe.json`, `n10-adm-06-ga-config.png`. |
| Security — low | S6: Both hosts trusted the enrollment secret supplied by the client and exposed the `SecretKey` field in admin grid JSON. | `src/Plugins/Nop.Plugin.MultiFactorAuth.GoogleAuthenticator/Controllers/AuthenticationController.cs:54–68`; `src/Plugins/Nop.Plugin.MultiFactorAuth.GoogleAuthenticator/Controllers/GoogleAuthenticatorController.cs:102–118`; security part 1 PE15; final part 3 Google Authenticator findings. |
| Security — low | S7: Both hosts returned HTTP 500 when Google Authenticator verification had no pending MFA session. | `src/Plugins/Nop.Plugin.MultiFactorAuth.GoogleAuthenticator/Controllers/AuthenticationController.cs:82–87`; security part 1 PE5; final part 3 `s_pe.json`, `s6_mfa.json`. |
| Security — low | S8: Both hosts revealed whether an account exists through distinct login and registration error messages. | `src/Presentation/Nop.Web/Controllers/CustomerController.cs:480–497`; `src/Libraries/Nop.Services/Customers/CustomerRegistrationService.cs:260–262`; security part 1 PE7 and part 4 P8; final part 3 `s_pe.json`. |
| Security — low | S9: Both hosts returned HTTP 500 on login or language change for a malformed app-relative return URL, which raised an invalid URI error. | `src/Presentation/Nop.Web.Framework/Mvc/Routing/NopRedirectResultExecutor.cs:55–66`; `src/Presentation/Nop.Web/Controllers/CommonController.cs:133–139`; security part 1 PE8 (`openredir.json`); final part 3 `s_pe.json`. |
| Security — low | S10: Both hosts set `.Nop.Culture` without `HttpOnly` or `Secure`, including over HTTPS. | `src/Presentation/Nop.Web.Framework/WebWorkContext.cs:145–155`; security part 1 PE12 (`https_cookies_net*.json`); final part 3 `s_pe.json`. |
| Security — low | S11: Both hosts accepted session and auth cookies as bearer credentials without binding them to the client. | `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/ServiceCollectionExtensions.cs:170–177,268–277`; security part 1 PE16. |
| Security — medium | S12: Both hosts let customers use another customer's quote because RFQ order creation trusted the submitted `CustomerId` instead of checking the quote owner. | `src/Plugins/Nop.Plugin.Misc.RFQ/Controllers/RfqCustomerController.cs:307–329`; security part 2 V1 (`idor_write_{9,10}.json`). |
| Security — medium | S13: Both hosts let vendors change the store-wide request-for-quote (RFQ) setting. | `src/Plugins/Nop.Plugin.Misc.RFQ/Controllers/RfqAdminController.cs:84–107`; security part 2 V2 (`roles_cmp.txt`). |
| Security — medium | S14: Both hosts let vendors add customer-role requirements to store-wide discounts. | `src/Plugins/Nop.Plugin.DiscountRules.CustomerRoles/Controllers/DiscountRulesCustomerRolesController.cs:104–133`; security part 2 V3. |
| Security — low | S15: Both hosts served eligible purchased downloads to any holder of the order-item GUID; the installer sets `DownloadableProductsValidateUser` to `false`. | `src/Libraries/Nop.Core/Domain/Customers/CustomerSettings.cs:178`; `src/Libraries/Nop.Services/Installation/InstallRequiredData.cs:1562`; `src/Presentation/Nop.Web/Controllers/DownloadController.cs:67–86`; security part 2 V4. |
| Security — medium | S16: Both hosts let GET requests cancel a customer's own order or add an admin order note without antiforgery validation. | `src/Presentation/Nop.Web/Controllers/OrderController.cs:218–231`; `src/Presentation/Nop.Web/Areas/Admin/Controllers/OrderController.cs:2525–2549`; security part 2 V5; final part 3 `s_pe.json`. |
| Security — low | S17: Both hosts saved one-page checkout payment information without antiforgery validation; `OpcSavePaymentInfo` returned HTTP 200 without a token. | `src/Presentation/Nop.Web/Controllers/CheckoutController.cs:1933–1935,1962–1977`; security part 2 V6 (`af_cmp.txt`); final part 3 `s23.json`. |
| Security — low | S18: Both hosts sent customers denied access to another order to a login page saying they were already logged in. Antiforgery rejection returned an empty HTTP 400. | `src/Presentation/Nop.Web/Controllers/OrderController.cs:174–180`; `src/Presentation/Nop.Web/Controllers/CustomerController.cs:423–431`; `src/Presentation/Nop.Web/Areas/Admin/Controllers/BaseAdminController.cs:12–15`; security part 2 V7 (`err{9,10}.out`). |
| Security — medium | S19: Both hosts encrypted cards with unauthenticated AES-128-CBC, reused the key as the IV, stored the key in `Setting` and displayed it in admin. Legacy 3DES remained selectable. | `src/Libraries/Nop.Services/Security/EncryptionService.cs:69–80,121–132`; `src/Libraries/Nop.Core/Domain/Security/SecuritySettings.cs:13,43`; `src/Libraries/Nop.Services/Installation/InstallRequiredData.cs:1795–1802`; `src/Presentation/Nop.Web/Areas/Admin/Views/Setting/_GeneralCommon.Security.cshtml:24–28`; security part 3 PE2. |
| Security — medium | S20: Both hosts defaulted to one SHA512 pass with an eight-character salt for passwords; an optional storage format used reversible encryption. | `src/Libraries/Nop.Core/Domain/Customers/CustomerSettings.cs:58–63`; `src/Libraries/Nop.Services/Installation/InstallRequiredData.cs:1537–1538`; `src/Libraries/Nop.Services/Customers/NopCustomerServiceDefaults.cs:13,23`; `src/Libraries/Nop.Services/Customers/CustomerRegistrationService.cs:391–398`; `src/Libraries/Nop.Services/Security/EncryptionService.cs:92–112`; security part 3 PE3; final part 3 `s_pe.json`. |
| Security — medium | S21: Both hosts persisted data-protection master keys unencrypted in the on-disk key ring. | `src/Libraries/Nop.Core/Security/NopDataProtectionDefaults.cs:11`; `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/ServiceCollectionExtensions.cs:245–251`; security part 3 PE4; final part 3 `s_pe.json`. |
| Security — low | S22: Both hosts invalidated authentication and antiforgery cookies after a content-root move because data protection had no fixed application name (`SetApplicationName`). | `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/ServiceCollectionExtensions.cs:245–251`; security part 3 PE5. |
| Security — low | S23: Both hosts could no longer read stored card data after toggling `UseAesEncryptionAlgorithm`; the admin order page returned HTTP 500. | `src/Libraries/Nop.Core/Domain/Security/SecuritySettings.cs:43`; `src/Libraries/Nop.Services/Installation/InstallRequiredData.cs:1802` (installed `true`); `src/Libraries/Nop.Services/Security/EncryptionService.cs:73,141–152`; `src/Presentation/Nop.Web/Areas/Admin/Factories/OrderModelFactory.cs:570–588`; security part 3 PE6. |
| Security — low | S24: Both hosts accepted a 40-digit Luhn-valid card number and returned .NET exception text when the expiration month was 13. | `src/Plugins/Nop.Plugin.Payments.Manual/Validators/PaymentInfoValidator.cs:19–32`; `src/Presentation/Nop.Web/Controllers/CheckoutController.cs:1992–1995`; security part 3 PE7. |
| Security — low | S25: Both hosts aborted startup with exit code 134 when the configured database was unreachable. | `src/Presentation/Nop.Web/Program.cs:42–48`; `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/ApplicationBuilderExtensions.cs:224–231`; security part 3 PE8. |
| Security — medium | S26: Both hosts left tested admin and signed-in pages without `X-Frame-Options` or CSP `frame-ancestors`, leaving them open to clickjacking. | `src/Presentation/Nop.Web/web.config:16–28` (IIS only); `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/ServiceCollectionExtensions.cs:156–163`; security part 4 P1; final part 3 `s_pe.json`. |
| Security — low | S27: Both hosts omitted `X-Content-Type-Options`, CSP, `Referrer-Policy`, `Permissions-Policy` and HSTS in Kestrel responses; the image omitted them too. | `src/Presentation/Nop.Web/web.config:16–32` (IIS only); security part 4 P2; final part 3 `s_pe.json`. |
| Security — low | S28: Both hosts disclosed the server software in the `Server: Kestrel` header. | `src/Presentation/Nop.Web/Program.cs:10–23` (Kestrel default); security part 4 P3; final part 3 `s_pe.json`. |
| Security — low | S29: Both hosts returned MVC pages with HTTP 200 for TRACE, TRACK, PROPFIND, DELETE and OPTIONS. | `src/Presentation/Nop.Web/Infrastructure/RouteProvider.cs:25–32`; security part 4 P7; final part 3 `s_pe.json` (TRACE). |
| Security — low | S30: Both hosts reflected the request's Host header into the absolute login redirect. | `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/ServiceCollectionExtensions.cs:268–277` (cookie challenge); security part 4 P9; final part 3 `s_pe.json`. |
| Security — medium | S31: Both hosts trusted forwarded IP and scheme from any source when `UseProxy` was enabled with empty `KnownProxies` and `KnownNetworks`, allowing spoofing. | `src/Libraries/Nop.Core/Configuration/HostingConfig.cs:11,26–31`; `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/ApplicationBuilderExtensions.cs:488–527,529–533`; security part 4 P4; final part 3 `s7_fwd.json`. |
| Security — low | S32: Both hosts aborted startup on an out-of-range `KnownNetworks` prefix and silently discarded other malformed entries. | `src/Libraries/Nop.Core/Configuration/HostingConfig.cs:31`; `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/ApplicationBuilderExtensions.cs:516–525`; security part 4 P5. |
| Security — low | S33: Both hosts returned HTTP 500 and wrote error-level `Log` rows for over-limit admin form submissions tested with 1,100 fields. | `src/Presentation/Nop.Web/Areas/Admin/Controllers/SettingController.cs:1562–1565`; `src/Presentation/Nop.Web.Framework/Controllers/FormValueRequiredAttribute.cs:55–60`; `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/ApplicationBuilderExtensions.cs:89–114`; security part 4 P6. |

Source for V1–V11: the external remediation-run QA security assessment, part 5, “Vulnerability Assessment” table V1–V11, records each redacted reproduction and its outcome on both hosts. The table below is the retained redacted record of this pass’s independent paired replay on fresh SQL Server installs with sample data, SVG uploads enabled, an admin account, and a vendor account managing Vendor 1. The replay scripts, browser captures, and host logs were not retained in the repository. All 11 are recorded, not fixed.

| ID | Paired replay (redacted) | Outcome on target and baseline |
| --- | --- | --- |
| V1 | Anonymous product pages for an admin-created and a vendor-created product with test names. | One alert per page; the Product JSON-LD block contained unescaped markup and an event handler. |
| V2 | Swiper slide alternative text on the admin configuration page. | An alert fired on load from the slides grid. |
| V3 | Swiper slide link with an unsafe scheme, followed as an anonymous visitor. | An alert fired on clicking the slide. |
| V4 | Admin picture upload with SVG enabled. | The store served the file from its own origin as `image/svg+xml`; both alerts fired. |
| V5 | RoxyFileman upload case. | The store served the file from its own origin as `text/html`; an alert fired. |
| V6 | Non-image picture upload with a mismatched media type. | The upload succeeded; the stored picture MIME type was `text/html`. |
| V7 | Invalid admin states lookup and picture filename; oversized storefront search and registration first name; nonexistent address country and Swiper edit picture; RoxyFileman folder download outside its permitted path. | Each case returned HTTP 500. Remediation run: both hosts returned HTTP 500 for a 5,000-character storefront search, with a SQL Server truncation error (`X/w/P3/spot.json`, `X/w/P3/log-rows.txt`). See the closing measurement below. |
| V8 | Swiper slide add, list, and delete with a nonexistent picture. | Add redirected (302); the slide list returned HTTP 500; delete returned null and the slide remained. |
| V9 | Swiper settings save with a non-numeric autoplay delay. | Validation and success messages appeared together; the delay saved as zero and rendered as zero on the storefront. |
| V10 | Address with country United States and state Tirol (Austria). | The address saved with that pair (HTTP 302). |
| V11 | Admin order view for a Manual credit-card payment made with a public test card. | The page displayed the full 16-digit card number and 3-digit CVV2; values are not recorded here. |

V7 fresh closing verification (target, SQL Server): storefront search returned HTTP 200 at 3,998 characters and HTTP 500 at 3,999, 4,000, 4,001 and 4,096, logging “String or binary data would be truncated”; a subsequent `apple` search returned HTTP 200 with three results (`search-boundaries.json`, `edges.json` and `host2.log` in QA closing part 3's evidence).

Source for S1–S33: Acceptance QA security parts 1–4 compared the baseline 9.0.23 and target 10.0.16 hosts. Final acceptance QA, running-application part 3 (security), repeated the cases cited to that part on both SQL Server hosts; selected cases also ran on .NET 10 with MySQL and PostgreSQL. See `s_pe.json`, `s6_mfa.json`, `s1_auth.json`, `s23.json` and `s7_fwd.json` in that part's evidence. All 33 are recorded, not fixed (Rule 1).

### E30 Baseline runtime support status

Claim: the baseline runtime has been out of support since 10 November 2026 and receives no security fixes. The baseline remains exposed to CVE-2026-133292 (CVSS 7.5, High), a CPU denial of service in the Newtonsoft MVC formatter. The advisory names 10.0.0–10.0.15 as affected and 10.0.16 as the first fixed patch in that line; it lists no baseline fix. The paired E27 probe confirms that the baseline formatter still reads past the error limit.

Source: Microsoft's [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core), [security announcement #552](https://github.com/dotnet/announcements/issues/552), [GHSA-ffhp-5cmr-mj35](https://github.com/advisories/GHSA-ffhp-5cmr-mj35), and [ASP.NET Core discussion #71055](https://github.com/dotnet/aspnetcore/discussions/71055); `curl -sI -L` returned HTTP 200 for all four links.

### E31 Cookie challenges for API endpoints

Claim: by default, .NET 10 cookie authentication returns 401 on challenge and 403 on forbid instead of redirecting for known API endpoints: `[ApiController]` actions, minimal APIs that read or write JSON, `TypedResults` endpoints and SignalR hubs. The bundled application and plugins do not use these endpoint types within the scan's coverage. Third-party 4.90 plugins that expose them under the store's cookie scheme inherit the new default; they were not exercised.

Source: Microsoft's [cookie authentication breaking-change notice](https://learn.microsoft.com/en-us/aspnet/core/breaking-changes/10/cookie-authentication-api-endpoints?view=aspnetcore-10.0) (`curl -sI -L`: HTTP 200); default challenge and cookie scheme registration at `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/ServiceCollectionExtensions.cs:261–276`; tracked-source scan and admin check below.

| Selector (AAP §0.7.2) | Lines | Files | Disposition |
| --- | ---: | ---: | --- |
| Q11: minimal API and hub mappings | 0 | 0 | Not reached |
| Q12: API controllers, typed results and API metadata | 0 | 0 | Not reached |
| Q18: endpoint metadata producers | 0 | 0 | Not reached |
| Q19: other endpoint mappings | 217 | 15 | 212 conventional routes, two dynamic controller routes, one controller fallback, and two `UseEndpoints` hits (one comment) |

Scan: `git grep -n -P '<AAP pattern>' -- 'src/*.cs' 'src/*.cshtml'` from the repository root, once per selector; count matching lines and distinct file paths. Q11, Q12 and Q18 exited 1 (no matches); Q19 exited 0. The anonymous controller challenge in E18 still redirects: `curl -s -o /dev/null -w '%{http_code} %{redirect_url}' http://127.0.0.1:<port>/admin` returned HTTP 302 with `/login?returnUrl=%2Fadmin` on the same origin on both the target and baseline hosts.

### E32 Storefront CPU and latency (halt)

Claim: on runtime 10.0.16, TieredPGO increases the cost of compiling expressions in unchanged storefront paths. Storefront pages and checkout take longer on the server, and the same server handles less traffic. No allow-listed change restores parity.

Source: remediation run, `X/w/P1/probe/Program.cs`, `X/w/P1/probe/probe.csproj`, `X/w/P1/probe.log`, `X/w/P1/perf.py`, `X/w/P1/perf-default.json` and `X/w/P1/perf-pgo0.json`; acceptance QA performance parts 2 and 3, API part 1, caching part 3 and concurrency part 4, as identified below. The remediation hosts used `BASE` and the delivered snapshot (E2), with fresh SQL Server installations and sample data.

**Remediation run: isolated probe.** Elapsed µs per operation, 2,000 iterations after 200 warm-ups per operation, three rounds. The compile-only case also reads JIT time from `JitInfo`.

| Operation | Baseline 9.0.23 | Target 10.0.16 | Target, TieredPGO off | Target, tiered compilation off | Target, W^X off |
| --- | ---: | ---: | ---: | ---: | ---: |
| Compile `u => u.Host` | 21.0–21.6 | 516.7–554.7 (JIT: 508–562 µs/op) | 23.7–24.6 | 23.0–24.3 | 520.3–526.7 |
| `AsQueryable`, two `Where` filters, `ToList` on 100 items | 703–718 | 1,236–1,260 | 713–762 | 767–798 | 1,249–1,262 |

**Remediation run: paired hosts.** Three interleaved rounds, 60 sequential requests per page after five warm-ups, with process CPU sampled from `/proc`. Deltas below compare target with baseline in steady rounds 2 and 3. Median response time for the main HTML pages rose about 10–20 ms by default and mostly no more than 5 ms with TieredPGO off.

| Page | Default CPU per request | CPU per request with target `DOTNET_TieredPGO=0` |
| --- | ---: | ---: |
| Home | +22%, +24% | +5%, +7% |
| Category | +20%, +20% | +8%, +11% |
| Product | +21%, +21% | +11%, +11% |
| Search | +15%, +14% | +4%, +9% |
| Cart | +31%, +22% | +2%, +4% |
| Not found | +16%, +14% | +8%, +10% |
| States JSON | 0%, −11% | −5%, −2% |

**Acceptance QA.** Paired values are baseline → target. The checkpoint flagged latency gaps consistently over both 20% and 10 ms; the affected workloads and controls differ by part.

| Part | Measurement | Observed result |
| --- | --- | --- |
| Performance part 2 | Sustained mixed load, 15 requests/s, three 900 s rounds | CPU per request 68.1–71.6 → 85.0–88.6 ms (+23–26%) |
| Performance part 2 | JIT counters and thread-time trace | JIT time per 30 s: 13.2–14.2 → 22.5–23.4 s; about 88,000 methods on either runtime. Busy time under `Expression.Compile`: 12.8 → 33.4 s per 60 s. |
| API part 1 | 20 workers, 600 s per host | Throughput 20–28% lower; p50 28–44% higher. SQL work per request matched. |
| API part 1 | Checkout step latency | `OpcSaveShippingMethod` +25–33%, `OpcSavePaymentInfo` +25–28%, `OpcSaveBilling` +22–36% at 50 concurrent with the grown dataset. |
| API part 1 | JIT share and method count | JIT share of request CPU 49–56% → 60–70%; compiled discount lambdas 6,393 → 6,394 over 200 requests. |
| API part 1 | JIT time per method | About 50–65% higher: shipping 0.55 → 0.90 ms, payment 0.49 → 0.75 ms, category update 0.35 → 0.53 ms. |
| Performance part 3 | Desktop Lighthouse TTFB | Home 50.8 → 64.6 ms; `/notebooks` 78.7 → 103.0 ms; `/cart` 91.3 → 120.0 ms. |
| Performance part 3 | Mobile Lighthouse TTFB | `/notebooks` 171.1 → 218.3 ms (+28%); `/cart` 94.6 → 120.8 ms (+28%). |
| Performance part 3 | Direct HTTP | Cart 83.5 → 102.5 ms; notebooks 71.4 → 86.6 ms. |
| Performance part 3 | Checkout POST medians, two HTTP batches | `OpcSaveShippingMethod`: 46.2/42.8 → 60.8/58.2 ms (+32%/+36%); `OpcSavePaymentInfo`: 49.1/48.3 → 68.0/63.0 ms (+39%/+30%). |
| Performance part 3 | Checkout-attribute change POST, two HTTP batches | 43.9/45.0 → 54.5/55.5 ms (+24%/+23%). |
| Performance part 3 | Server total over all HTTP purchase steps, two batches | 770.7/750.6 → 907.2/875.7 ms (+17.7%/+16.7%). |
| Performance part 3 | Sequential cart thread-time profile | `Expression.Compile` 18.25 → 36.93 ms per request, mainly through the `EnumerableQuery` fallback; see `trace-cart-net{9,10}.nettrace` in that part's evidence. |
| Caching part 3 | Search p50 | At 18 per page, 166–182 → 210–227 ms in the first two runs (flagged 3/3 each); a fresh restart was not flagged. At 9 per page after the soak, +20 ms (1.20×, flagged 3/3). |
| Caching part 3 | Paging scale and soak | About 2–2.5 ms extra per rendered product: +2.5–7 ms at 3, +11–18 at 6, +16–17 at 9, +36–46 at 18; beyond-last −1.7 ms. 420 s soak: 2,407 → 1,994 requests (−17%). |
| Caching part 3 | Search controls and profile | Identical response bytes and SQL. `Expression.Compile` 24 → 53 ms per request (`trace9.speedscope.json`, `trace10.speedscope.json` in that part's evidence). W^X off narrowed the ratio only to 1.18×. |
| Concurrency part 4 | Serial CPU per request | Home 80.5–82.7 → 97.3–100.5 ms; `/notebooks` 98.5–99.2 → 118.5–125.5 ms; `UpdateCart` 166.0–176.5 → 207.8–223.0 ms. |
| Concurrency part 4 | Latency under concurrency | `UpdateCart` p50 +24–32% at 20 concurrent; `/notebooks` p50 +25–29% and home p95 +25–50% at 50 concurrent. |
| Concurrency part 4 | Controls | Static, states JSON and admin grid requests cost the same or less; SQL statement counts and logical reads were identical. |

**Source: final acceptance QA, UI and performance part 3.** `bench.json`, `purchase.json` and `jit.log` in that part's evidence.

| Measurement | Observed result |
| --- | --- |
| Serial cart p50, three interleaved rounds | 107.56 → 131.52, 94.39 → 123.09, 94.96 → 138.06 ms (+22.3%, +30.4%, +45.4%; +23.96, +28.70, +43.10 ms). All 150 responses valid. |
| Serial cart process CPU | 282.8 → 332.4, 260.0 → 328.4, 251.2 → 344.4 ms/request (+17.5%, +26.3%, +37.1%). |
| Warm checkout p50 | Shipping 38.68 → 59.65 ms; payment info 42.48 → 58.87 ms. |
| Isolated expression compilation | 21.81–22.49 → 536.74–570.62 µs/op; 25.60–27.04 µs/op with TieredPGO off (diagnostic only). |
| Mixed workload CPU and JIT | 76.54 → 90.17 ms/request; JIT time 144.5 → 217.8 s at similar compiled-method counts. |

**Root cause.** With TieredPGO on by default in 10.0.16, JIT compilation of the dynamic methods produced by `Expression.Compile` dominates the ≈25× slowdown of the isolated compile-only operation. Turning TieredPGO off largely removes the gap without changing application code. Profiles and similar compiled-method counts tie the request-level increase to the higher cost of repeated compilation, not more SQL work. The trigger sites are unchanged from `BASE`:

| Trigger | Source |
| --- | --- |
| `GetInformation` creates a new MaxMind `DatabaseReader` on each geo lookup (about 12 per request in performance part 2); MaxMind builds activators with compiled expressions. | `src/Libraries/Nop.Services/Directory/GeoLookupService.cs:44–60` (construction at 53) |
| `GetLocalizedAsync` compiles `keySelector` when it falls back to the default value; product listing calls it for each product's display fields. | `src/Libraries/Nop.Services/Localization/LocalizationService.cs:601–605`; `src/Presentation/Nop.Web/Factories/ProductModelFactory.cs:1361–1376` |
| `GetAllDiscountsAsync` wraps a cached list in `AsQueryable` before filtering; materializing the query falls back to `EnumerableQuery`, which compiles its expressions per call. | `src/Libraries/Nop.Services/Discounts/DiscountService.cs:203–250` |
| The cached-list branch of `GetEntityLocalizedPropertiesAsync` also uses `AsQueryable` and reaches the same `EnumerableQuery` compilation path. The database branch is separate. | `src/Libraries/Nop.Services/Localization/LocalizedEntityService.cs:137–156` |

| Option | What was tried and why it does not settle the halt |
| --- | --- |
| TieredPGO off: `<TieredPGO>false</TieredPGO>` in `Nop.Web.csproj`, `System.Runtime.TieredPGO=false` in runtimeconfig, or `DOTNET_TieredPGO=0` | Tested the environment switch only: near parity in the remediation run. In acceptance QA performance part 2, CPU was 63.4 → 65.0 ms/request (+2.5%) and p50 was 69 → 68 ms. All forms are outside the allow-list. |
| `TieredCompilation=0` | Restored near-baseline compile cost in the probe; turning off tiered compilation is also outside the allow-list. |
| W^X off | Did not restore parity in the probe or performance QA; only narrowed the caching QA gap as above. |
| `OSR_HitLimit=0`, `TC_QuickJitForLoops=0`, `ReadyToRun=0` | Tried in acceptance QA performance part 2; none improved the compile cost. |
| Stop compiling expressions on each request | Not applied or tested as a code change: the affected source edits are outside the allow-list. |
| Wait for a servicing release | No release that restores expression compilation cost was identified or confirmed in this pass. |

Source for the project and environment switch forms: Microsoft's [runtime compilation settings](https://learn.microsoft.com/en-us/dotnet/core/runtime-config/compilation#profile-guided-optimization) (`curl -sI -L`: HTTP 200).

Change that would be needed: disable TieredPGO for the storefront host, or change the code to reuse one geo reader, cache compiled selectors and filter cached lists with LINQ to Objects instead of `EnumerableQuery`. Repeat the paired CPU and latency runs for either remedy before claiming parity.

Invariant unmet: preserve performance characteristics (Rule 1 MUST 1; K1 and the preserved-behaviour requirement in AAP §0.3.2). The measured mixed workload shows storefront capacity per server down by about a fifth. The existing SC1–SC7 verdicts stand; the halt is not an accepted exception.

Decision (AAP §0.10.2): authorise the TieredPGO switch, authorise the code changes, wait for a .NET 10 servicing release that restores expression compilation cost and re-verify with the probe in `X/w/P1/probe/`, accept the extra CPU with the invariant still unmet, or keep stores on the baseline (E30). Neither remedy was applied to the delivered snapshot.

### E33 Async helpers no longer detect a list changed during enumeration (halt)

Claim: on runtime 10.0.16, the `Nop.Data` async helpers that start from an in-memory sequence convert it with the framework's `ToAsyncEnumerable`, which reads a `List<T>` without the list enumerator's version check. In the observed case, an item appended to the list during enumeration is yielded without an exception, where the baseline fails with `InvalidOperationException`. Other changes, including changes made by concurrently running code, were not tested. No allow-listed or refine-permitted change restores the check. Source: refine run; conversions in `src/Libraries/Nop.Data/Extensions/AsyncIEnumerableExtensions.cs` (table below); test at `src/Tests/Nop.Tests/Nop.Data.Tests/AsyncIEnumerableExtensionsTests.cs:125-137`; probes `Y/probe-list9/`, `Y/probe-list/` and `Y/probe-bind/`.

Case and failing test: `AsyncIEnumerableExtensionsTests.SelectAwaitThrowsInvalidOperationExceptionWhenSourceListChangesDuringEnumeration` projects `{ 1, 2, 3 }` with `SelectAwait`, adds `4` to the list while projecting `1`, and expects `InvalidOperationException`. It failed in all three target runs with "Expected: <System.InvalidOperationException> But was: null" and passed in all three `BASE` runs (the E13 paired-run record).

| Check | `BASE` 9.0.23 | Target 10.0.16 |
| --- | --- | --- |
| `ToAsyncEnumerable` member reference in the built `Nop.Data.dll` | `System.Linq.AsyncEnumerable` in System.Linq.Async 6.0.0.0 (`Y/bind-nopdata9.log`) | `System.Linq.AsyncEnumerable` in the framework's System.Linq.AsyncEnumerable 10.0.0.0 (`Y/bind-nopdata10.log`) |
| Probe: `await foreach` over `ToAsyncEnumerable()` of `{ 1, 2, 3 }`, adding `4` after reading `1` | `InvalidOperationException` "Collection was modified" from `List<T>.Enumerator.MoveNext` inside Ix.NET's `AsyncIListEnumerableAdapter`, after yielding `1` (SDK 9.0.321, System.Linq.Async 6.0.3; `Y/probe-list9.log`) | No exception; yields `1,2,3,4` (SDK 10.0.405; `Y/probe-list10.log`) |

Root cause: the forced async LINQ move (E7, E10) rebinds every `source.ToAsyncEnumerable()` call in the helpers to the framework converter. Ix.NET reads a list through its own enumerator, whose version check rejects the change; the framework's [converted source](https://github.com/dotnet/runtime/blob/v10.0.16/src/libraries/System.Linq.AsyncEnumerable/src/System/Linq/ToAsyncEnumerable.cs#L23-L68) has a separate list path (`FromList` in the 10.0.16 assembly) that reads by index against the list's current count, without that check, as the probe shows for an append.

Every `ToAsyncEnumerable` conversion in the file, 17 sites, binds to the framework converter (`Y/bind-nopdata10.log`). Only the `SelectAwait` conversion is verified by the failing test; the list-change outcome at the other sites is not tested.

| Helper | Conversion line |
| --- | --- |
| `SelectAwait` (verified by the failing test) | 24 |
| `FirstOrDefaultAwaitAsync` | 43 |
| `AllAwaitAsync` | 60 |
| `SelectManyAwait`, both overloads: source | 85, 110 |
| `SelectManyAwait`, both overloads: each projected result | 82, 107 |
| `WhereAwait` | 127 |
| `AnyAwaitAsync` | 144 |
| `SingleOrDefaultAwaitAsync` | 165 |
| `ToListAsync` | 180 |
| `OrderByDescendingAwait` | 199 |
| `GroupByAwait`, both overloads | 220, 276 |
| `AggregateAwaitAsync` | 238 |
| `ToDictionaryAwaitAsync` | 259 |
| `SumAwaitAsync` | 291 |

The observed difference is the sequential case: a callback appends to the source list while the helper enumerates it. The baseline fails fast; the target yields the appended item without an exception. Removals, other edits and changes from code running at the same time were not tested. This run did not trace production callers for such changes.

Options tried: none. The refine permits test changes only, and the plan's allow-list excludes helper changes (AAP §0.10.1); the test stays unchanged and failing (E3).

Change that would be needed: convert the source in the helpers through an async iterator that enumerates it with `foreach`, keeping the list enumerator's change check, then rerun this test and both wrapper fixtures on both runtimes.

Invariant unmet: observable behaviour does not change (K1). The recorded SC1 outcomes do not change, and the case is not an accepted exception.

Decision (AAP §0.10.2): authorise the helper change; wait for a servicing release that changes the framework converter and re-verify; or keep affected deployments on the baseline (E30).

## Glossary

| Term | Meaning |
| --- | --- |
| SDK | The .NET software development kit that builds the solution; a repository-root pin selects its version (E4) |
| TFM (target framework) | The framework a project compiles for, here net9.0 before and net10.0 after |
| Runtime, shared framework | The installed .NET and ASP.NET Core libraries a running application loads, here 9.0.23 and 10.0.16 |
| JIT | Just-in-time compilation: translating code into machine instructions while the application runs |
| TieredPGO | Tiered profile-guided optimisation: the runtime uses measured usage to guide later JIT optimisation |
| `EnumerableQuery` | An in-memory query provider that can compile expression trees when enumerated |
| LINQ to Objects | Filtering and transforming in-memory data using delegates rather than a query provider |
| TTFB | Time to first byte: time from requesting a page to receiving the first response byte |
| p50 and p95 | Median and 95th-percentile response times; 50% and 95% of measured requests finish at or below those times |
| AJAX | Browser requests that update part of a page without reloading it |
| W^X | Write xor execute: a memory protection policy that prevents code pages from being writable and executable at the same time |
| OSR | On-stack replacement: switching to optimised code while a method is still running |
| QuickJitForLoops | Runtime option to allow faster initial compilation for methods with loops |
| ReadyToRun | Precompiled machine code the runtime can use instead of compiling a method at first use |
| Patch line | One 10.0.x release shared by the seven Microsoft and System package references that were on 9.0.9, here 10.0.16 |
| NU1605, NU1510, NU1201 | NuGet codes: a package downgrade that fails restore; a reference to a package the framework already supplies; a project referencing a project with an incompatible target |
| ASPDEPR codes | ASP.NET Core 10 obsolescence warnings for APIs that still work |
| CS0433 | Compiler error: the same type is defined in two referenced assemblies |
| linq2db | The data-access library that translates queries to SQL |
| FluentMigrator | The schema-migration library run at installation |
| R0–R7 | Run steps: version check, baseline, characterisation baseline, pre-fix target, broken target, fixed target, verification, final run |
| SC1–SC7 | The prompt's seven success criteria |
| B1–B6, K1–K6, A1–A5 | The preserved behaviours, constraints and assumptions in the coverage matrix (E1) |
| F1–F3 | The three .NET 10 failure classes: async sorting binding, query translation, SQLite literals |
| `BASE` | The commit measured as the untouched baseline |
| Evidence directory `E` | Location outside the repository holding original run logs and outputs |
| Remediation run | Measurement made after R7 on the same code as the delivered tree, with evidence in directory `X` outside the repository |
| Fresh closing verification | Measurement from closing checks on fresh builds and installations of the delivered code, labelled separately from R7 and the remediation run |
| Characterisation test | A test added to pin existing behaviour so a difference becomes visible |
| Edge-case test | A test of empty, single, duplicate, boundary, invalid, cultural, cancelled or concurrent input, added at a human review's request |
| Refine run | Measurement after the edge-case tests were added, on commit `8fe5820a3d`, with evidence in directory `Y` outside the repository |
| Paired-run record | Test runs made at commit `bca1773140`: three on 10.0.16, three on `BASE` with the same tests on 9.0.23, one of the tree before the edge-case tests; values in E13, raw output in directory `Z` outside the repository |
| Halt | A case left unfixed because no permitted change resolves it, recorded for a user decision |
| Copy-local plugin | A plugin that ships its own third-party package assemblies in its folder |
