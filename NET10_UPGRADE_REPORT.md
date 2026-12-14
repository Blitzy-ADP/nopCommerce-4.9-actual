# nopCommerce 4.90 on .NET 10: Upgrade Report

## At a Glance

1. **The migration is not complete.** The store builds, passes its tests and runs on .NET 10, but plugins already compiled for .NET 9 that call one public data-layer sorting helper fail until recompiled; no permitted change keeps that binary contract, so the case awaits your decision (see Plugin-binary compatibility).
2. **Store behaviour is unchanged where measured.** All 1,060 baseline tests keep their outcomes in three runs, and fresh installations on SQL Server, MySQL and PostgreSQL give the same schema, plugins, pages, prices and search results on both runtimes (see Test equivalence, Database providers).
3. **The platform moved as specified.** Every project and plugin targets .NET 10; the SDK pin, both container images and the plugin-pruning helper moved; the seven Microsoft and System packages share patch 10.0.16 (see Platform and SDK, Packages).
4. **Three .NET 10 changes forced small fixes.** A compiler change, the framework's own async query library and a stricter SQLite engine required one build setting, three sorting calls and two test-only queries; one sorting edge case now fails later and differently (see Forced code changes).
5. **Plugins publish, install and load correctly.** All 27 plugins publish for .NET 10 with pruning intact, install, render their views at runtime and raise no load warning (see Publish and plugins, Startup).
6. **The container image works on the .NET 10 Alpine base.** It builds, its native libraries resolve, and the installed store serves pages with full globalization (see Container).
7. **Two success criteria are not met as worded.** The build has zero errors but five new warning categories, kept visible by design, and Npgsql stays on a 9.0 release because nothing forces a move (see Build warnings, Packages).

Scope covered: platform identifiers, forced package and code changes, one characterisation test, and verification of tests, build, publish, startup, three databases, the container and plugin-binary compatibility.

Scope excluded: the nopCommerce version, schema, migrations, upgrade scripts, plugin metadata, hosting files, new language or framework features, the package-audit suppression and FluentAssertions 8.

Open gaps: two halts awaiting decision, two criteria not met and the unverified areas, all listed in Open Items.

24 of 24 items covered [E1].

5 of 7 success criteria met [E1].

## Scope and Approach

This is a platform-only move: nopCommerce stays 4.90 with the same schema, plugin API and supported-version metadata. An untouched .NET 9 baseline of the base commit was measured first; the migrated checkout was then measured on the same machine with the same commands, and every result compares the two. The version set used is patch 10.0.16 for the seven Microsoft and System packages, SDK 10.0.405 with runtime 10.0.16 for validation, Azure.Identity 1.17.1 and Microsoft.Data.SqlClient 6.1.7; a fresh registry query before the run found no newer patch [E2]. Procedure deviations from the plan and the plan's conflict decisions are recorded with their reasons [E3].

## Findings by topic

### Platform and SDK

Thirty framework declarations (the shared build properties, 27 plugins and both helper build files) now name .NET 10 and none names .NET 9; the 24 plugin-authoring templates show the same target, so plugins created from them can reference the host. The SDK pin moved to the .NET 10 line with its roll-forward rules unchanged, and both container base images moved to the 10.0 Alpine line [E4]. The plugin-pruning helper was rebuilt for .NET 10 from unchanged source and runs in every build [E5]. Every edit is byte-exact outside its changed tokens, with line endings, byte-order marks and final newlines preserved, so no change is whitespace-only or a rename [E6]. Each changed file carries its scope reason in the change ledger [E24].

### Packages

Ten package references changed version and none was added or removed [E7]. Seven Microsoft and System packages moved together to 10.0.16. Three more moved because .NET 10 forced them: Azure.Identity and Microsoft.Data.SqlClient to the minimum the new SQL Server cache package requires, and System.Linq.Async to 7.0.0, the first release that compiles beside the framework's built-in async queries. Four packages needed a decision and kept their versions: Npgsql 9.0.3 and linq2db 5.4.1 work unchanged, System.Net.NameResolution 4.3.0 is now redundant but harmless, and FluentAssertions stays below its relicensed version 8 [E8]. Beneath the direct references, the resolved package graph gained 3 packages, re-versioned 27 and dropped 123, mostly framework-supplied packages the .NET 10 SDK now prunes [E9].

### Forced code changes

Three .NET 10 behaviour changes reached the code, each pinned by tests that fail without the fix [E10]:

| Cause | Effect without the fix | Fix |
| --- | --- | --- |
| C# 14 binds list-membership checks inside database queries differently | 18 tests fail: linq2db 5.4.1 cannot translate localization, product and vendor queries | One build setting keeps C# 13 for every project |
| The framework now ships async LINQ, and System.Linq.Async's sorting methods no longer bind at runtime | 14 tests fail: country and state lists, address forms and checkout steps crash | Three sorting calls use the framework's equivalent |
| Microsoft.Data.Sqlite 10 ships a stricter SQLite engine | 2 tests fail in the test-only data provider | Two test queries quote table names correctly |

A new characterisation test covers the one sorting call no existing test reached: it passes on .NET 9, fails on .NET 10 before the fix and passes after it [E11]. That fix changes one edge case: when a caller passes no sort-key function, the error now appears during enumeration and as a different exception type, and an empty list raises none [E12]. No caller in the repository does this.

### Test equivalence

Three baseline runs agreed on all 1,060 test cases: 1,052 passed and 8 were skipped for documented reasons. Three target runs held exactly those cases plus the new test; every case kept its outcome and skip reason, the new test passed, and no discrepancy needed diagnosis. The VAT-number cases reached the live tax services and passed on both sides, while 75 database-provider cases pass without touching a database on either side [E13].

### Build warnings

The solution builds with zero errors on both SDKs. Distinct warnings rose from 3 to 53, and five categories are new: obsolete ASP.NET Core forwarded-header and action-context APIs, obsolete System.Linq.Async methods, an async-stream analyzer advisory and the redundant-package notice [E14]. They are counted and left visible, neither suppressed nor fixed, because fixing them would change public constructors or exceed the forced minimum. None falls on an edited line.

### Publish and plugins

The published application targets .NET 10 and keeps workstation, non-concurrent garbage collection. All 27 plugin folders publish with .NET 10 assemblies; pruning ran for the host and every plugin and left no duplicate of a host assembly, and each folder holds the same assembly list as on .NET 9. One cryptography assembly used by the five plugins that ship their own packages now comes from the ASP.NET Core 10 runtime instead of the application folder [E15].

### Plugin-binary compatibility

Comparing every public and protected type and member of the five core assemblies across both builds found exactly one difference: the data-layer sorting helper's result type is now defined by the framework instead of System.Linq.Async [E16]. A plugin binary compiled for .NET 9 against 4.90 fails on .NET 10 when it calls that helper, while its other helper calls and its own direct System.Linq.Async calls still work. No change within this plan restores the old contract, and keeping the old package breaks the build. This is a halt awaiting your decision between three options: accept recompilation of affected third-party plugins, authorise a compatibility change outside this plan, or keep those deployments on .NET 9. Until then the plugin-compatibility invariant is unmet. The comparison does not clear custom attributes (including obsolete markers), constants and default values, generic constraints, property and event declarations beyond their accessors, or assembly-level metadata.

### Database providers

For each of SQL Server, MySQL and PostgreSQL, a fresh installation with sample data on each runtime gave identical column shapes (146 tables, 1,292 columns), plugin sets, page checks and notebook-category and search results with prices. Row counts matched in every table except product reviews, which the sample-data installer creates at random on any runtime [E17].

### Startup

On SQL Server the .NET 10 publish installed through the web installer, restarted and installed all 27 plugins. The administrator reached the dashboard; the system warnings page reported no assembly collision, missing assembly or incompatible plugin; and the home page, a category page, the anonymous admin redirect to sign-in and a plugin's settings page all rendered, with plugin views compiled at runtime. The event log held no errors [E18].

### Container

The image builds on the 10.0 Alpine base images. Inside it every native package installed and every shared library of the two edge packages resolves, matching an earlier probe of the same base. The installed, restarted container served the store with all 27 plugins on runtime 10.0.16, loaded ICU and formatted prices in US dollars, which shows full globalization [E19].

## Open Items

| Gap | Resolution or next step |
| --- | --- |
| Halt: .NET 9-compiled third-party plugins that call the data-layer sorting helper fail on .NET 10 [E16] | Decide: accept recompilation, authorise a compatibility change outside this plan, or keep those deployments on .NET 9 |
| Halt: the sorting helper called without a sort-key function fails later, with another exception type [E12] | Decide: accept the difference, or authorise an argument check beyond the permitted changes |
| Criterion 2 not met: five new warning categories [E14] | Separate clean-up task; clearing the action-context notice changes public constructors |
| Criterion 3 not met: Npgsql 9.0.3 kept; Npgsql 10 untested [E8] | Separate evaluation of Npgsql 10 against PostgreSQL |
| Unverified: effects on third-party source code beyond what the bundled plugins use, and the metadata areas not compared [E16] | Build representative third-party plugins; extend the comparison |
| Unverified: upgrades of databases created by older versions; indexes, constraints and defaults; queries beyond the exercised pages [E17] | Upgrade test from a 4.80 database; full schema comparison |
| Unverified: Avalara tax, Azure Blob storage, Brevo, Google Authenticator and Facebook login load but need external accounts [E18] | Sandbox-account tests |
| Not exercised: 75 provider test cases skip their database work [E13] | Supply test connection strings |
| Helper rebuild not reproducible byte-for-byte; original build output not kept [E5] | Accept, or recommit a recorded rebuild |
| Obsolete but working: Razor runtime compilation, forwarded-header network settings, action-context accessor [E20] | Plan their migration with the warning clean-up |
| Opportunity: linq2db 6.6 or later would allow removing the C# 13 setting [E8] | Separate upgrade |
| 5 pre-existing container defects, including the root user and edge packages installed without signature checks [E21] | Separate hardening task |
| 6 pre-existing package defects, including two advisories and the hidden transitive audit [E21] | Separate dependency task |
| 7 pre-existing build, test and formatting smells [E21] | Recorded only, as the scope rule requires |
| Amendments and reverted changes: none occurred [E24] | None needed |
| Product description still says the product runs on .NET 9 [E22] | Separate documentation change |
| Hosts need SDK 10.0.100 or later (builds, Kudu) or the ASP.NET Core 10 Hosting Bundle (IIS); images need Docker with BuildKit; .NET 9 SDK only reproduces the baseline; no pipeline definition exists [E23] | Update external build and hosting environments |

## Evidence Appendix

Raw evidence (logs, TRX files, publish and install directories, response bodies, probe projects) was written to an evidence directory `E` outside the repository; each entry below holds the claim, the decisive values and the source location. Generated passwords, connection strings and cookies are redacted throughout. `BASE` is commit `641e9ab7a5cd85f715e3cb6c29ddb44c0b473c88`; the delivered tree is `BASE` plus the commits of this migration and this report.

### E1 Coverage matrix and verdicts

Claim: all 24 coverage items carry a verdict with evidence; 5 of the 7 success criteria are met as the prompt words them. Source: the entries cited per row, all from the final run (R7).

| Item | Verdict | Evidence |
| --- | --- | --- |
| SC1 Test equivalence | Met | E13 |
| SC2 Build: 2a zero errors; 2b no new warning categories | Not met: 2a met, 2b not met (five new categories) | E14 |
| SC3 Leftover references: 3a every match justified; 3b no 9.0.x framework or package reference | Not met: 3a met, 3b not met (Npgsql 9.0.3) | E22, E8 |
| SC4 Publish | Met; one shared dependency now comes from the ASP.NET Core 10 shared framework, as explained | E15 |
| SC5 End-to-end startup | Met; title check applied to the store's configured titles (E3) | E18 |
| SC6 Container | Met | E19 |
| SC7 Package report equals the diff | Met | E7 |
| B1 Plugin API, routes, controller actions, view-model contracts | Not met at binary level: source contracts kept, one compiled signature changed (halt) | E16 |
| B2 Database behaviour on SQL Server, MySQL, PostgreSQL | Met within the exercised scope; remaining areas unverified | E17 |
| B3 Configuration files and their meaning (appsettings, web.config, InProcess hosting, GC settings) | Met | E15, E24 |
| B4 Razor runtime compilation | Met | E18 |
| B5 Plugin output layout, pruning, discovery and loading | Met | E15, E18 |
| B6 Docker image behaviour | Met | E19 |
| K1 Observable behaviour unchanged | Not met: one error-handling edge case changed (halt); all measured behaviour unchanged | E12, E13, E17 |
| K2 No public signature, namespace or view-model change | Not met at binary level: one return type's defining assembly changed; C# declarations unchanged | E16 |
| K3 No new endpoints, functions or contracts | Met | E24 |
| K4 No new dependency, re-versioning only, one shared 10.0.x patch | Met | E7 |
| K5 Minimum forced source changes; no refactoring, formatting-only edits or new language features | Met | E6, E24 |
| K6 Upgrade scripts, migrations, localization and data files untouched; identity and plugin metadata unchanged | Met | E24 |
| A1 All 27 plugins and the helper declare net9.0 explicitly | True | E4 |
| A2 No project uses an API removed in .NET 10 | True as posed; three binding or behaviour changes and one binary change still reach the code | E10, E16 |
| A3 Npgsql 10.x available and compatible; other third-party packages unchanged | Partly false: Npgsql 10.x is listed but untested; three packages had to move | E8 |
| A4 Helper output rebuildable from source | True; byte identity with the originally copied build output not re-provable | E5 |
| A5 Plugins with supported version 4.90 keep loading | Partly false: bundled plugins load; .NET 9-compiled plugins calling the sorting helper fail | E16, E18 |

Constraint rows of the plan mapped to K items: observable behaviour → K1; public signatures and namespaces → K2; no new endpoints or contracts → K3; no new dependency and the one-patch check → K4; minimum forced changes and the files-changed rule → K5; untouched scripts, migrations, data, settings meaning, application identity and plugin metadata → K6.

### E2 Version set and toolchain

Claim: the version set re-derived before the run equals the planning values, and each step ran on the intended SDK and runtime. Source: `E/r0-versionset.txt`, `E/r1-sdk.txt`, `E/r7-steps.txt`, `E/diag-*.host*.txt`, `E/cmp/*/result.json`, `E/sc6/run/result.json`.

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
| R3 pre-fix target, R4 broken target | Scratch trees derived from HEAD | 10.0.405 | Testhost 10.0.16 |
| R7 final run (tests, build, publish) | Delivered checkout | 10.0.405 | Testhost 10.0.16 |
| Web hosts | Copies of each publish | — | Baseline Microsoft.NETCore.App and Microsoft.AspNetCore.App 9.0.23; target 10.0.16 (process memory maps) |
| Container | Built image | SDK image `sdk:10.0-alpine` | Microsoft.NETCore.App and Microsoft.AspNetCore.App 10.0.16 |

### E3 Procedure deviations and plan decisions

Claim: these departures from the plan's run procedure and these plan-level conflict decisions shape the results. Source: run records under `E`.

| Item | Decision and reason |
| --- | --- |
| Baseline tree | R1 and R2 ran in an export of `BASE` (`git archive`), because the checkout already held the migration commits when this report was produced; the export is byte-identical to `BASE` |
| R3, R4, R5 | R3 and R4 ran in scratch trees built from HEAD by reverting the listed fixes; the R5 state equals the delivered checkout, measured in R7 |
| R6 and R7 | Merged into one final run: no file changed after it except this report, so every verdict comes from that run and no result is reused |
| Provider comparison | Measured in R7 for all three providers; the SQL Server target installation is also the SC5 installation |
| Home-page title check | The store name ("Your store name") appears in neither runtime's home-page title; the title equals the store's default title plus home-page title on both, and the name appears in the page header, so those were checked |
| Warning counting | MSBuild node prefixes and project-context suffixes were stripped before de-duplication, so one NU1510 emitted at solution and project level counts once |
| Warnings versus SC2b (plan decision D1) | Warnings kept visible; SC2b reported literally as not met |
| Npgsql versus SC3b | Npgsql 9.0.3 kept under the third-party rule; SC3b reported literally as not met |
| Plugin project references | The prompt says all 27 plugins reference the web project; the repository has 13 referencing it, 13 the web framework and 1 the services library; the repository governs and no reference changed |
| Scope rule versus AAP | Where the AAP fixes exact bytes of the sorting-helper line, the AAP governs over the scope rule's error-handling preservation; the resulting difference is recorded as a halt (E12) |

### E4 Platform edits

Claim: every platform identifier moved, with no .NET 9 framework declaration left. Source: `git diff BASE`; selector `git grep -l -E "<TargetFramework>net9\.0</TargetFramework>" -- '*.csproj' '*.props' '*.proj' '*.targets'`.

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

Claim: the committed helper is the .NET 10 Debug build of the unchanged source and runs in every build. Source: metadata reader run outside the repository on the committed and original files; `E/helper-sha.txt`, `E/helper-cmp.txt`; detailed build logs `E/build-detailed-r1.log`, `E/build-detailed-r7.log`.

| Property | Original (`BASE`) | Committed |
| --- | --- | --- |
| Target framework attribute | .NETCoreApp,Version=v9.0 | .NETCoreApp,Version=v10.0 |
| CodeView PDB path | Absolute Windows path ending `obj\Debug\net9.0\ClearPluginAssemblies.pdb` | `./obj/Debug/net10.0/ClearPluginAssemblies.pdb` (relative) |
| Module version ID | `e1fbc2d5-f725-4b51-83b8-201fbc147485` | `d73f698b-4b84-42e0-b2aa-60015e8e6f7a` (differs) |
| Referenced runtime assemblies | System.Runtime, System.Collections, System.Linq 9.0.0.0 | Same names at 10.0.0.0 |
| Size; SHA-256 | 8,704 bytes; `a73bd126…cb09a` | 8,192 bytes; `443072aa…13bcd` |

The build output originally copied was deleted with the helper's build folders, so SHA-256 equality with it cannot be re-proven. A fresh rebuild with the plan's command (Debug, PathMap to `.`, SDK 10.0.405, 0 warnings) produced the same size and differs in 148 bytes, all inside the deterministic identity fields: PE timestamp (offsets 137–140), module version ID (4481–4496) and the debug-directory GUID and PDB checksum (about 5291–5354). Every R1 and R7 solution build ran target NopClear 28 times (host plus 27 plugins), each `Exec` finished, with no MSB3073 and exit code 0.

### E6 Byte fidelity

Claim: every edited text file equals its `BASE` bytes with only the allow-listed entries applied. Source: `E/d4-pre.txt`, `E/d4-post.txt`, `E/eol-check.txt`; script applying each manifest entry to a pristine export of `BASE` and comparing with `cmp` semantics.

| Check | Result |
| --- | --- |
| Edited text files compared byte for byte | 65 of 65 identical to `BASE` plus manifest; 0 mismatched; 0 changed files outside the manifest |
| Line-ending class (index and working tree), byte-order mark, final newline | Unchanged in all 66 changed files, including the binary helper |
| `git ls-files --eol` | 31 files `i/lf w/crlf attr/text eol=crlf`, 8 `i/crlf w/crlf`, 26 `i/lf w/lf`, 1 binary; each file's classes equal its classes at `BASE` |
| Whitespace-only or rename-only diffs | None: every hunk changes a token or inserts an allow-listed line |

### E7 Package changes (SC7)

Claim: exactly ten `PackageReference` versions changed, each pairing a removed and an added line for the same package in the same project; none was added or removed. Source: `git diff --cached BASE -U0 -- '*.csproj'`, paired per file by `Include` (`E/sc7-pre.txt`, `E/sc7-post.txt`).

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
| Npgsql | 9.0.3 | Kept: its net8.0 assets resolve for net10.0; build, suite and the PostgreSQL comparison pass. 10.0.x releases are listed on nuget.org but were not restored or tested. Causes SC3b not met |
| linq2db | 5.4.1 | Kept: with C# 13 it restores, builds and passes. Opportunity: 6.6.0 adds translation of the C# 14 binding, which would allow removing the C# 13 setting (not done) |
| System.Net.NameResolution | 4.3.0 | Kept: the framework supplies it, so restore warns NU1510; not a failure |
| FluentAssertions | 7.2.0 | Kept below 8.0.0, which changed licence |
| System.IO.FileSystem.AccessControl 5.0.0, System.ServiceModel.Http 8.1.2 | Unchanged | Legacy-pinned; no restore or build failure |
| 28 other third-party and 4 other test packages | Unchanged | No failure on net10.0 |

### E9 Restore-graph comparison

Claim: beneath the direct references the resolved graph changed as listed; transitive versions get no edit. Source: `libraries` of `obj/project.assets.json` for Nop.Web and the 27 plugins, R1 copies versus R7 copies (`E/assets-r1/`, `E/assets-r7/`, `E/assets-compare.txt`).

| Change | Count | Packages (projects affected) |
| --- | --- | --- |
| Added | 3 | Microsoft.Identity.Client.Broker 4.84.2, Microsoft.Identity.Client.NativeInterop 0.20.6 (with Microsoft.Data.SqlClient 6.1.7); System.Interactive.Async 7.0.0 (with System.Linq.Async 7.0.0); all 28 |
| Re-versioned | 27 | Including the 10.0.16 line and its Microsoft.Extensions dependencies; Azure.Core 1.47.3→1.50.0; Microsoft.Identity.Client 4.76.0→4.84.2; Microsoft.IdentityModel.Abstractions 7.7.1→8.14.0; System.Security.Cryptography.Pkcs 9.0.4→9.0.21; Microsoft.NETCore.Platforms 5.0.0→3.1.0 |
| Removed | 123 | 80 in all 28 projects (framework-supplied System and runtime packages pruned by the .NET 10 SDK, e.g. System.Text.Json 9.0.5, Microsoft.CSharp 4.7.0); 19 only in Nop.Web (17 Microsoft.Extensions packages, System.Diagnostics.EventLog, System.Security.Cryptography.Xml); 23 only in the Brevo plugin; 1 only in Avalara |

### E10 Forced code changes and pinned tests

Claim: each fix answers one .NET 10 failure class, shown by tests passing in R1 and failing in R3. Source: `E/tests/r1-*.trx`, `E/tests/r3.trx`, `E/r3-failed.txt`; fixes at `src/Directory.Build.props:7-8`, `src/Libraries/Nop.Data/Extensions/AsyncIEnumerableExtensions.cs:198-199`, `src/Libraries/Nop.Services/Directory/CountryService.cs:92-93`, `src/Libraries/Nop.Services/Directory/StateProvinceService.cs:125-126`, `src/Tests/Nop.Tests/SqLiteNopDataProvider.cs:220-221,311-312`.

R3 (target framework, SDK and packages without the fixes): 1,061 cases, 1,018 passed, 35 failed, 8 not executed. Every failing case except the new test passed in all three R1 runs.

| Class | Tests | Failing cases (R1 passed, R3 failed) |
| --- | --- | --- |
| F1 | 14 | AddressTests.CanValidateAddressAsync; AddressModelFactoryTests.PrepareAddressModelShouldFillAvailableCountriesAndAvailableStates; CheckoutModelFactoryTests.CanPrepareBillingAddressModel; CheckoutModelFactoryTests.CanPrepareOnePageCheckoutModel; CheckoutModelFactoryTests.CanPrepareShippingAddressModel; CountryModelFactoryTests.CanGetStatesByCountryIdWithSelectState; CountryModelFactoryTests.CanGetStatesByCountryIdWithoutSelectState; CountryModelFactoryTests.CanGetStatesByInvalidCountryIdWithSelectState; CountryModelFactoryTests.CanGetStatesByInvalidCountryIdWithoutSelectState; CountryModelFactoryTests.CanGetStatesByValidCountryId; CustomerModelFactoryTests.CanPrepareCustomerInfoModel; CustomerModelFactoryTests.CanPrepareRegisterModel; ShoppingCartModelFactoryTests.CanPrepareEstimateShippingModel; AddressValidatorTests.ShouldHaveErrorWhenStateIdIsNullOrZeroAnd |
| F2 | 18 | AddressServiceTests.CanFormatAddressAsync; ExportManagerTests.CanExportCustomersToXlsx; LocalizationServiceTests.AddOrUpdateLocaleResourceShouldApdateAllResorcesIfLangIdIsNull; LocalizationServiceTests.AddOrUpdateLocaleResourceShouldIgnoreKeyCase; LocalizationServiceTests.AddOrUpdateLocaleResourceShouldNotIgnoreValueCase; LocalizationServiceTests.AddOrUpdateLocaleResourceShouldSkipAlreadyExistsResources; LocalizationServiceTests.CanAddOrUpdateLocaleResource; LocalizationServiceTests.CanDeleteLocaleResources; LocalizationServiceTests.DeleteLocaleResourcesShuoldIgnoreCase; OrderTotalCalculationServiceTests.CanGetShoppingCartSubtotalDiscountExcludingAndIncludingTax; OrderTotalCalculationServiceTests.CanGetShoppingCartSubtotalDiscountExcludingTax; OrderTotalCalculationServiceTests.CanGetShoppingCartSubtotalDiscountIncludingTax; OrderTotalCalculationServiceTests.CanGetShoppingCartTotalDiscount; OrderTotalCalculationServiceTests.CanGetShoppingCartTotalWithShippingRequired; OrderTotalCalculationServiceTests.CanGetShoppingCartTotalWithoutShippingRequired; CheckoutModelFactoryTests.CanPreparePaymentMethodModel; CheckoutModelFactoryTests.PreparePaymentMethodModelShouldDependOnSettings; ShoppingCartModelFactoryTests.CanPrepareOrderTotalsModel |
| F3 | 2 | NopDataProviderTests.CanGetTableIdentAsync(Unknown); NopDataProviderTests.CanSetTableIdent(Unknown) |

F1: `MissingMethodException` (13) or an `AggregateException` wrapping it (1) for `System.Linq.AsyncEnumerableDeprecated.ThenByAwait`; fixed in the two directory services. F2: linq2db "`op_Implicit(...).Contains(...)` cannot be converted to SQL" in `LocalizationService`, `ProductService` and `VendorService` queries; fixed by `<LangVersion>13.0</LangVersion>`. F3: `no such column: "GdprConsent" - should this be a string literal in single-quotes?`; fixed in the test-only provider. The 35th failure is the new characterisation test (E11).

### E11 Characterisation test

Claim: `CanOrderByDescendingAwait` in `src/Tests/Nop.Tests/Nop.Data.Tests/EntityRepositoryTests.cs:305-315` distinguishes the broken and fixed wrapper. Source: `E/tests/r2.trx`, `r3.trx`, `r4.trx`, `r7-*.trx`.

| Step | State | Outcome |
| --- | --- | --- |
| R2 | .NET 9 SDK, `BASE` plus the test | Passed (fixture 37 of 37) |
| R3 | Target without any fix | Failed: `MissingMethodException` for `AsyncEnumerableDeprecated.OrderByDescendingAwait` |
| R4 | Target with every fix except the wrapper line | Failed with the same exception; all 1,060 R1 cases kept their R1 outcomes |
| R5, R7 | Delivered checkout | Passed in all three R7 runs |

### E12 Sorting-helper edge case (halt)

Claim: the fixed wrapper changes behaviour when `keySelector` is null. Source: probe console application built for net9.0 against the R1 `Nop.Data` and System.Linq.Async 6.0.3, and for net10.0 against the R7 `Nop.Data` and 7.0.0 (`E/probe/nullkey.txt`); line `src/Libraries/Nop.Data/Extensions/AsyncIEnumerableExtensions.cs:199`.

| Input | .NET 9.0.23 | .NET 10.0.16 |
| --- | --- | --- |
| Three items, null key selector | `ArgumentNullException` at the call | No exception at the call; `NullReferenceException` on enumeration |
| Empty list, null key selector | `ArgumentNullException` at the call | No exception at the call or on enumeration |

All repository callers (`ProductModelFactory`, `ShoppingCartController`, the new test) pass non-null lambdas. The AAP fixes this line's bytes and closes the allow-list, so the difference is recorded as a breaking-change halt, not fixed. Change that would be needed: an argument-null check in the wrapper body.

### E13 Test equivalence (SC1)

Claim: the three final target runs reproduce the baseline outcome of every case and add only the passing new test. Source: `E/tests/r1-{1,2,3}.trx`, `E/tests/r7-{1,2,3}.trx`; key = `TestMethod/@className` plus `UnitTestResult/@testName` (arguments included).

| Check | Result |
| --- | --- |
| Key integrity | 1,060 unique keys per R1 run and 1,061 per R7 run; no result without a definition; parameterized cases keep their arguments |
| Baseline stability | The three R1 runs agree on keys, outcomes and skip reasons: 1,052 passed, 8 not executed, 0 failed |
| Target runs | Each R7 run: 1,061 keys = R1 keys plus `EntityRepositoryTests::CanOrderByDescendingAwait`; 0 outcome or skip-reason differences; 1,053 passed, 8 not executed, 0 failed |
| Skip reasons | 4 "OneTimeSetUp: Expensive concurrency test, enable manually." and 4 "OneTimeSetUp: Not a test, used for profiling." (`ConcurrentTrieTests`), identical on both sides |
| Discrepancies | None in R1 or R7; the intermittent `CheckoutModelFactoryTests` failures seen in planning did not occur, so no paired diagnosis ran |
| Network-dependent cases | `TaxServiceTests.CanCheckVatNumber`, 4 cases, passed in every R1 and R7 run |
| Early-returning provider rows | 75 (`NopDataProviderTests` 48, `EntityRepositoryTests` 27, SQL Server, MySQL and PostgreSQL arguments) pass on both sides without a database |
| Test-source integrity against `BASE` | Removed lines: the two SQLite literals and the Microsoft.Data.Sqlite version only; no removed test attribute; no added `[Ignore]`, `[Explicit]`, `Assert.Ignore` or `Assert.Inconclusive`; no assertion line changed |

### E14 Build warnings (SC2)

Claim: both Release solution builds exit 0 with 0 errors; five warning categories are new. Source: `dotnet build src/NopCommerce.sln -c Release --no-incremental` with `-flp1:"WarningsOnly;NoSummary;LogFile=…"` (`E/warnings-r1.log`, `E/warnings-r7.log`, `E/warnings-compare.txt`). Identical diagnostics are counted once after stripping MSBuild node prefixes and project-context suffixes (MSBuild's own summary: 3 and 54 warnings).

| Code | Baseline | Target | Origin |
| --- | --- | --- | --- |
| ASPDEPR005 forwarded-header `KnownNetworks`/`IPNetwork` obsolete | 0 | 4 | SDK (ASP.NET Core 10) |
| ASPDEPR006 `IActionContextAccessor` obsolete | 0 | 23 | SDK (ASP.NET Core 10) |
| CA2024 `EndOfStream` in async method | 0 | 5 | SDK analyzers |
| CS0108 member hides inherited member | 1 | 1 | Unchanged |
| CS0618 obsolete System.Linq.Async methods | 0 | 19 | Package (System.Linq.Async 7.0.0) |
| CS1998 async method without await | 2 | 0 | SDK (no longer reported) |
| NU1510 framework-supplied package reference | 0 | 1 | SDK (System.Net.NameResolution) |
| ASPDEPR003 Razor runtime compilation obsolete | 0 | 0 | Not emitted: the host calls the extension method, not the obsolete type |

| Code | Project: baseline → target |
| --- | --- |
| ASPDEPR005 | Nop.Web.Framework 0→4 |
| ASPDEPR006 | Nop.Core 0→2; Nop.Services 0→8; Nop.Tests 0→1; Nop.Web.Framework 0→8; Nop.Web 0→4 |
| CA2024 | Nop.Services 0→5 |
| CS0108 | Nop.Services 1→1 |
| CS0618 | Nop.Data 0→13; Nop.Plugin.Tax.Avalara 0→2; Nop.Services 0→2; Nop.Web 0→2 |
| CS1998 | Nop.Plugin.Misc.RFQ 1→0; Nop.Tests 1→0 |
| NU1510 | Nop.Data 0→1 |

SC2a: met (exit 0, 0 errors on both). SC2b: not met (new categories ASPDEPR005, ASPDEPR006, CA2024, CS0618, NU1510). Diagnostic check of target warnings against `git diff BASE -U0` hunks: none on a changed line; NU1510 is reported on `Nop.Data.csproj`, a changed file, but concerns its unchanged `System.Net.NameResolution` line.

### E15 Publish and plugin inventory (SC4)

Claim: the Release publish holds a .NET 10 host and 27 correctly pruned .NET 10 plugin folders with their dependencies. Source: `dotnet publish src/Presentation/Nop.Web/Nop.Web.csproj -c Release -o E/publish10` straight after the R7 build (exit 0); `E/publish9` from R1; `E/sc4.txt`; `E/hostdlls-r1.txt` (439 names), `E/hostdlls-r7.txt` (447 names).

| Check | Result |
| --- | --- |
| `Nop.Web.runtimeconfig.json` | `tfm` net10.0; Microsoft.NETCore.App and Microsoft.AspNetCore.App 10.0.0; `System.GC.Server` false; `System.GC.Concurrent` false |
| Plugin folders | 27 plugin folders plus `Uploaded` (placeholder only); each main `Nop.Plugin.*.dll` targets .NETCoreApp,Version=v10.0 |
| NopClear | 28 `Exec` runs (host and 27 plugins) against `bin/Release/net10.0/`, all finished, no MSB3073 |
| Pruning | No plugin DLL shares a name with a host build-output DLL |
| Required dependencies | Plugin-only runtime assemblies present in the five copy-local plugins (Facebook 1, AzureBlob 3, Brevo 4, GoogleAuthenticator 2, Avalara 1); the other 22 folders hold their main assembly |
| Difference from `E/publish9` | Per-plugin relative DLL paths identical |
| Explained difference | System.Security.Cryptography.Pkcs (package 9.0.21) is no longer shipped by host or plugins: the ASP.NET Core 10.0.16 shared framework carries version 10.0.0.0 and wins conflict resolution; the .NET 9 host shipped package 9.0.4 |
| Hosting settings | `Nop.Web.csproj` unchanged: InProcess hosting (line 16), `RazorCompileOnPublish` false (line 18), server and concurrent GC false (lines 99, 112) |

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

### E17 Provider comparison (R7 measurement)

Claim: on each provider, baseline and target installations are identical in every compared respect except a randomised row count. Source: six fresh installations (`E/cmp/<label>/result.json`, `columns.txt`, `rowcounts.txt`, saved pages), all measured in R7; baseline from `E/publish9` on 9.0.23, target from `E/publish10` on 10.0.16; one fresh database each on the shared servers SQL Server 2019 CU32 (image digest `e3c2c8911e8f…`), MySQL 26.10.0 (`93c94e990e63…`) and PostgreSQL 19.0 (`4ea94de574c1…`), same digest on both sides.

| Compared | SQL Server | MySQL | PostgreSQL |
| --- | --- | --- | --- |
| Column shape (`information_schema.columns`: table, column, position, type, length, nullability) | Identical, 146 tables, 1,292 columns | Identical | Identical |
| Row counts (143 tables; `Log`, `ActivityLog`, `QueuedEmail` excluded) | Identical except ProductReview 31 / 37 | Identical except ProductReview 35 / 30 | Identical except ProductReview 34 / 31 |
| Installed plugins | 27 = 27 on both | Same | Same |
| Page identity checks (E18 list) | Identical | Identical | Identical |
| /notebooks names and prices | Identical, 6 products | Identical, 6 products | Identical, 6 products |
| /search/?q=apple names and prices | Identical, 3 products | Identical, 3 products | Identical, 3 products |
| Error-level log rows | 0 / 0 | 0 / 0 | 0 / 0 |

ProductReview diagnosis: the sample-data installer gives three of four simple products a review chosen by a cryptographic random generator (`src/Libraries/Nop.Services/Installation/InstallSampleData.Products.cs:407-418`); the three baseline installations alone already differ (31, 35, 34), so the difference is by design, not a .NET 10 effect. Target values on SQL Server: /notebooks Apple MacBook Pro $1,800.00, Asus Laptop $1,500.00, HP Envy 15.6-Inch Sleekbook $1,460.00, HP Spectre XT Pro UltraBook $1,350.00, Lenovo Thinkpad Carbon Laptop $1,360.00, Samsung Premium Ultrabook $1,590.00; search Apple MacBook Pro $1,800.00, Apple iCam $1,300.00, Apple iPhone 16 128GB $799.00. Unverified: upgrade migrations from databases of older versions, indexes, constraints and defaults, and query results beyond the exercised requests.

### E18 End-to-end startup (SC5)

Claim: the target publish installs, restarts, loads all plugins and serves storefront and admin on SQL Server. Source: `E/cmp/sc5_mssql10/` (result, host logs, saved bodies); host started from a copy of `E/publish10` with `ASPNETCORE_URLS=http://127.0.0.1:20400` and `InstallationConfig__DisabledPlugins=None`.

| Check | Result |
| --- | --- |
| Runtime | Process maps `Microsoft.AspNetCore.App/10.0.16`, `Microsoft.NETCore.App/10.0.16`; `libicuuc` and `libSkiaSharp.so` mapped |
| Installation | `POST /install` 200 in 47.7 s with the restart script and no validation or setup error; `App_Data/appsettings.json` holds provider `sqlserver` and a connection string; 27 plugins queued |
| Restart | SIGTERM, restart in the same directory; `GET /` 200; `PluginNamesToInstall` empty |
| Plugin state | 27 `InstalledPlugins` system names equal the 27 `plugin.json` system names |
| Admin sign-in | `POST /login` 302 to `/admin`; `GET /admin` 200, title "Dashboard / nopCommerce administration", heading equals resource `Admin.Dashboard` ("Dashboard") |
| Warnings page | `/Admin/Common/Warnings` 200 with heading "Warnings"; no assembly-collision, missing-main-assembly or incompatible-version text; the only advisory lists unused plugins, identical on .NET 9 |
| Home page | 200; title "Your store. Home page title" (store default title plus home-page title); store name in the header; `swiper nop-slider` markup from the Swiper plugin's view |
| Category page | `/computers` 200, heading "Computers" |
| Anonymous admin | `/admin` 302 to `/login` with `returnUrl` decoding to `/admin`; that page 200 with `Email` and `Password` fields |
| Plugin admin view | `/Admin/WidgetSwiper/Configure` 200 with the form posting to `WidgetSwiper/Configure` and the `ShowNavigation` field |
| Runtime view compilation | The Swiper publish folder ships five `.cshtml` views and no precompiled views assembly |
| Logs | 0 rows with `LogLevelId` 40 or more; no unhandled exception in the process log |
| Unverified | Avalara tax calls, Azure Blob storage, Brevo, Google Authenticator and Facebook login: plugins load but their features need external accounts |

### E19 Container (SC6)

Claim: the image builds, its libraries resolve, and the installed container serves the store on .NET 10 with ICU globalization. Source: `docker build --platform linux/amd64 --progress=plain --iidfile E/sc6/iid .` (`E/sc6/build.log`, exit 0), `E/sc6/early-probe-2.txt`, `E/sc6/built-libcheck.txt`, `E/sc6/run/result.json`, `E/sc6/run/container.log`.

| Check | Result |
| --- | --- |
| Build | Exit 0; image `sha256:690efbf5b077b62074eab791c80df96bb1ebe71d406f9ab141a5010065420d68`; in-image solution build 0 errors |
| Base images | `sdk:10.0-alpine` `sha256:044eb0d119adb0b9f8a2a9ad039742d61aa70ff17a8e9d67648464250da0193e`; `aspnet:10.0-alpine` `sha256:9dd98219c969bce690111b002347724bbcb903c4604ec3bd09b452ed640b816a`. The plain log does not print digests for locally held images, so they come from the local image store; the built image's first six layers equal the aspnet image's layers |
| Built-image library check | Alpine 3.24.4; musl 1.2.6-r3; icu-libs and icu-data-full 78.1-r0; tiff 4.7.2-r0; libgdiplus 6.2-r1; libc-dev provided by musl-dev 1.2.6-r3; tzdata 2026f-r0; gcompat 1.1.0-r4; `ldd` on 4 shared objects of tiff and libgdiplus, 0 failures |
| Early probe (same aspnet digest) | Four `apk add` commands exit 0; identical versions and `ldd` results, so it carries over as supporting evidence |
| Image behaviour | Entrypoint `dotnet Nop.Web.dll`, `ASPNETCORE_URLS=http://+:80`, port 80, `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false`, no `USER` (root), as before |
| Installed container | Install on SQL Server through the container network, `docker restart`, `GET /` 200, 27 plugins installed, queue empty |
| Runtime and globalization | `/proc/1/maps`: Microsoft.AspNetCore.App and Microsoft.NETCore.App 10.0.16, `libicuuc.so.78.1`; home-page prices `$1,200.00`, `$1,800.00`, `$245.00`, `$25.00` |
| Page | Title "Your store. Home page title", `swiper nop-slider` markup |
| Log | No unhandled exception, no `fail:` line, no Fontconfig line; 0 error-level log rows |

### E20 Obsolete APIs left in place

Claim: these APIs are obsolete in .NET 10 but still work, and were left unchanged as non-blocking (plan decision D1). Source: E14 warning logs; code locations below.

| API | Location | Status |
| --- | --- | --- |
| Razor runtime compilation (ASPDEPR003) | `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/ServiceCollectionExtensions.cs:310` | Obsolete type in the 10.0.16 package; no warning emitted for the extension call; runtime compilation works (E18) |
| Forwarded headers `KnownNetworks` and `IPNetwork` (ASPDEPR005) | `src/Presentation/Nop.Web.Framework/Infrastructure/Extensions/ApplicationBuilderExtensions.cs:504,524,529` | Obsolete, functional; 4 warnings |
| `IActionContextAccessor` (ASPDEPR006) | Public `WebHelper` constructor `src/Libraries/Nop.Core/WebHelper.cs:33` and 11 further files | Obsolete, functional; 23 warnings; clearing it changes public constructors |
| System.Linq.Async 7.0.0 methods superseded by the framework (CS0618) | 19 call sites, 13 of them in `src/Libraries/Nop.Data/Extensions/AsyncIEnumerableExtensions.cs` | Obsolete, functional; only the ordering methods fail and were changed (E10) |

### E21 Pre-existing defects and smells (recorded, not fixed)

Claim: these defects predate the migration and are recorded under the scope rule instead of being fixed. Source: locations listed; observations from this run and from the per-file work of the migration.

| Area | Item | Location |
| --- | --- | --- |
| Container (1 of 5) | `.dockerignore` excludes the browscap crawler-only file but not a generated `App_Data/appsettings.json` | `.dockerignore:168` |
| Container (2 of 5) | `.dockerignore` excludes all plugin output, so the image lacks the `Plugins/Uploaded` folder until runtime creates it | `.dockerignore:176` |
| Container (3 of 5) | The image runs as root | `Dockerfile` (no `USER`) |
| Container (4 of 5) | The image listens on port 80 | `Dockerfile:51-52` |
| Container (5 of 5) | tiff and libgdiplus come from Alpine edge over plain HTTP with `--allow-untrusted` | `Dockerfile:43-44` |
| Packages (1 of 6) | Unused `Nito.AsyncEx.Coordination` 5.1.2 reference (no source use) | `src/Libraries/Nop.Core/Nop.Core.csproj:24` |
| Packages (2 of 6) | Deprecated `FluentValidation.AspNetCore` 11.3.0 | `src/Presentation/Nop.Web.Framework/Nop.Web.Framework.csproj:16` |
| Packages (3 of 6) | Advisory on `MySqlConnector` 2.4.0 | `src/Libraries/Nop.Data/Nop.Data.csproj:19` |
| Packages (4 of 6) | Advisory on `AutoMapper` 14.0.0 | `src/Libraries/Nop.Core/Nop.Core.csproj:16` |
| Packages (5 of 6) | The NU1901–NU1904 suppression also hides the transitive NuGet audit that .NET 10 performs | `src/Directory.Build.props:13` |
| Packages (6 of 6) | Redundant `System.Net.NameResolution` 4.3.0 reference (NU1510) | `src/Libraries/Nop.Data/Nop.Data.csproj:22` |
| Build and test (1 of 7) | Dangling `Connections.resx` embedded-resource item; the file does not exist | `src/Tests/Nop.Tests/Nop.Tests.csproj:31-34` |
| Build and test (2 of 7) | Helper project has empty `ApplicationIcon` and `StartupObject` and repeats `ImplicitUsings` from the shared properties | `src/Build/src/ClearPluginAssemblies/ClearPluginAssemblies.csproj:6-8` |
| Build and test (3 of 7) | The helper prunes only plugin top-level folders and their immediate subfolders, so host DLL names can remain under plugins' `runtimes/` trees (excluded from publish) | `src/Build/src/ClearPluginAssemblies/Program.cs` |
| Build and test (4 of 7) | Plugins referencing the web project also receive its apphost and JSON files, which the DLL-only pruning leaves | Plugin build output |
| Build and test (5 of 7) | Deprecated `PackageLicenseUrl` metadata in 33 project files | e.g. `src/Build/ClearPluginAssemblies.proj:8` |
| Build and test (6 of 7) | Trailing whitespace and whitespace-only lines in the helper build file; a tab and trailing spaces in the CheckMoneyOrder template | `src/Build/ClearPluginAssemblies.proj:8-10,14,17,20,22-23`; `src/Plugins/Nop.Plugin.Payments.CheckMoneyOrder/Notes.txt:10,13-14,20,31` |
| Build and test (7 of 7) | Formatter findings on query-expression indentation in the country and state services | `src/Libraries/Nop.Services/Directory/CountryService.cs`, `StateProvinceService.cs` |

### E22 Leftover references (SC3)

Claim: every remaining match outside this report is intentional, and this report's own matches are records of old values. Source: `git grep --untracked -n -I` on the staged snapshot, before and after this report existed (`E/search/pre-*.txt`, `E/search/post-*.txt`).

| Search | Matches outside this report (same before and after) | Justification |
| --- | --- | --- |
| Exact tokens `net9\.0\|9\.0\.9` | None (before this report: exit code 1; after: matches only inside this report) | — |
| Framework and package audit `net9\|9\.0\.[0-9]+\|9\.0-alpine` over project, props, targets, `global.json`, `Dockerfile` and runtimeconfig files | `src/Libraries/Nop.Data/Nop.Data.csproj:20` Npgsql 9.0.3 | Kept under the third-party rule (E8) |
| Documentation pattern for the old product name | `README.md:13`, product line "runs on .NET 9" | Out of scope by plan; listed in Open Items |

Matches inside this report, as matching lines per section: exact-token search, Evidence Appendix 41 and Glossary 1 (42 lines); documentation pattern, At a Glance 1, Scope and Approach 1, Findings by topic 4, Open Items 3 and Evidence Appendix 11 (20 lines). Each records an old value, a search pattern or the previous platform.

SC3a: met; every match outside this report is listed with its justification, and the sets found before and after this report existed are identical. SC3b: not met (one 9.0.x package reference, Npgsql). Helper binary: target framework v10.0 (E5).

### E23 Host and pipeline prerequisites

Claim: external environments need these tools; the repository holds no pipeline to update. Source: repository root listing (no `.github/workflows`, Azure Pipelines, GitLab, Jenkins, AppVeyor, Travis or Bitbucket file); `Dockerfile:2` (`--platform=$BUILDPLATFORM`); `src/deploy.cmd`; `src/Presentation/Nop.Web/web.config`.

| Environment | Requirement |
| --- | --- |
| Build machines and Kudu deployments | .NET SDK 10.0.100 or later |
| IIS hosts | ASP.NET Core 10 Hosting Bundle (`AspNetCoreModuleV2`, in-process hosting unchanged) |
| Image builds | Docker with BuildKit |
| Baseline reproduction only | .NET 9 SDK |

### E24 Change ledger and changed-set checks

Claim: the delivered snapshot changes exactly the allow-listed files, each with a scope category and reason; the constraint checks hold. Source: `git diff --cached --name-status BASE` after staging (`E/changed-set.txt`); `git diff --cached BASE -U0`.

Categories: (a) code using an API whose behaviour changed in .NET 10; (b) build, dependency or environment configuration needed on .NET 10; (c) a dependent or test that stopped running because of (a) or (b).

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
| 11 | src/Libraries/Nop.Services/Directory/CountryService.cs | (a) | System.Linq.Async ordering method fails to bind at runtime on net10.0; the framework overload is used instead. |
| 12 | src/Libraries/Nop.Services/Directory/StateProvinceService.cs | (a) | System.Linq.Async ordering method fails to bind at runtime on net10.0; the framework overload is used instead. |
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
| 64 | src/Tests/Nop.Tests/Nop.Data.Tests/EntityRepositoryTests.cs | Added test | Characterisation test the AAP specifies under the prompt's testing exception; no existing test changed. |
| 65 | src/Tests/Nop.Tests/Nop.Tests.csproj | (b) | Microsoft.Data.Sqlite joined patch 10.0.16. |
| 66 | src/Tests/Nop.Tests/SqLiteNopDataProvider.cs | (c) | Test-only provider stopped running because the SQLite engine shipped with the (b) package change rejects its double-quoted literals. |
| 67 | NET10_UPGRADE_REPORT.md | Project guide | Final report and the project guide the scope rule requires (new file). |

| Check | Result |
| --- | --- |
| Changed set | 67 files: 66 modified and 1 added (this report); no deletion, rename or other file; equal to the ledger above and to the applied manifest |
| Files outside the plan, amendments, reverted changes | None |
| Production code (`src/Libraries`, `src/Presentation`, plugin sources) | Only the three ordering lines and their comments; no added type, member, controller action, route registration or view; no `.cshtml` file changed (K3) |
| Project references | No `ProjectReference` line changed |
| Protected areas | Nothing under `upgradescripts/`, migrations or `App_Data/`; no `appsettings*.json`, localization resource, `NopVersion.cs` or `plugin.json` changed; `web.config`, `src/deploy.cmd`, `Nop.Web.csproj`, `.dockerignore`, `README.md` and the three compose files unchanged (B3, K6) |
| Snapshot | Working tree staged; `git diff --quiet` exit 0; no untracked entry apart from a screenshots directory outside the delivery; every diff read against `BASE` |

## Glossary

| Term | Meaning |
| --- | --- |
| SDK | The .NET software development kit that builds the solution; `global.json` selects its version |
| TFM (target framework) | The framework a project compiles for, here net9.0 before and net10.0 after |
| Runtime, shared framework | The installed .NET and ASP.NET Core libraries a running application loads, here 9.0.23 and 10.0.16 |
| Patch line | One 10.0.x release shared by all Microsoft and System packages, here 10.0.16 |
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
| Evidence directory `E` | Location outside the repository holding raw logs and outputs |
| Characterisation test | A test added to pin existing behaviour so a difference becomes visible |
| Halt | A case left unfixed because no permitted change resolves it, recorded for a user decision |
| Copy-local plugin | A plugin that ships its own third-party package assemblies in its folder |
