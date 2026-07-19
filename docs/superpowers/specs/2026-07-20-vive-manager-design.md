# ViVe Manager Design

Date: 2026-07-20  
Status: Approved for autonomous implementation  
License: GNU AGPL-3.0-only for original ViVe Manager code; retained GNU GPL-3.0-or-later notices for incorporated ViVe code

## 1. Product summary

ViVe Manager is an offline WinUI 3 desktop application for inspecting and changing Windows Feature Store configurations through the ViVe APIs. It replaces command-line entry with a searchable table, a basic/advanced mode switch, structured error reporting, and an append-only operation history that can restore the configuration that existed before a successful change.

The application targets Windows 10 version 2004 (build 19041) and later. It ships native x64 and ARM64 binaries. “ARM support” means a native ARM64 build; 32-bit x86 and ARM32 are outside the supported product matrix.

The product has two distribution channels from one source tree:

- A self-contained, packaged MSIX Bundle for Microsoft Store submission containing x64 and ARM64 packages.
- Self-contained, architecture-specific GitHub release artifacts for direct distribution and troubleshooting.

Store certification cannot be guaranteed by code alone. The package requires restricted elevation capability review because mutations need an elevated helper. Partner Center identity, publisher information, signing, age rating, privacy URL, and Microsoft approval remain publication prerequisites supplied by the publisher.

## 2. Goals

- Scan the local Runtime and Boot Feature Stores without a remote catalog.
- Display each discovered configuration as a structured entry, centered on its numeric feature ID.
- Support query, enable, disable, and reset-to-default operations.
- Offer a simple basic mode and a separate advanced mode selected by a visible UI button.
- Record attempts and outcomes locally; capture enough pre-change state to undo successful mutations.
- Run the main WinUI process at normal integrity and elevate only a short-lived broker for privileged work.
- Work without a backend, telemetry, online metadata, feature descriptions, or application-managed updates.
- Build and package cleanly for x64 and ARM64.
- Meet Store packaging, accessibility, privacy, licensing, and capability-declaration requirements.

## 3. Non-goals

- No descriptions of what feature IDs do.
- No claim that a discovered or accepted ID produces a visible effect on a given Windows build.
- No PDB/symbol download or binary-wide feature discovery. Such scans are multi-gigabyte, slow, and unsuitable for an offline, low-maintenance Store utility.
- No GitHub catalog sync, FeatureDictionary update service, custom ID database, or generated description.
- No ViVe usage-subscription, notification, LKG repair, priority repair, import, full reset, or experimental maintenance commands in the first release.
- No persistent Windows service, scheduled task, driver, shell extension, or startup task.
- No cloud account, analytics, crash upload, advertising, or background network access.

## 4. Technical baseline

- Language/runtime: C# and .NET 10.
- UI: WinUI 3 on the stable Windows App SDK 2.2 line.
- Minimum OS TFM: `net10.0-windows10.0.19041.0`.
- Runtime identifiers: `win-x64` and `win-arm64`.
- Store deployment: self-contained packaged application with the matching .NET and Windows App SDK runtime, avoiding a separate runtime prerequisite.
- Direct deployment: self-contained per-architecture builds.
- Source structure: SDK-style projects with nullable reference types and warnings-as-errors for owned code.

Windows App SDK 2.2 supports Windows 10 build 17763 and later, so the product's stricter build 19041 minimum is compatible with the framework. The release build publishes architecture-specific self-contained runtimes so x64 and ARM64 Store packages can be reproduced without a machine-wide runtime prerequisite.

## 5. Process and component architecture

### 5.1 `ViVeManager.App`

The normal-integrity WinUI 3 process owns windows, navigation, view models, localization, read-only scan orchestration, history presentation, and settings. It never writes Feature Store state directly.

It first attempts read-only Runtime and Boot queries without elevation. If a store denies access, the UI offers an administrator scan and sends the read request through the broker. A canceled UAC prompt leaves the current results intact and marks the affected store as not scanned.

### 5.2 `ViVeManager.Core`

A UI-independent domain library defines feature entries, stores, priorities, variants, scan results, mutation requests, broker responses, history records, and undo planning. Services depend on interfaces rather than concrete native or file-system implementations so behavior can be tested without changing Windows.

### 5.3 `ViVeManager.ViVeInterop`

This project ports the required ViVe source into modern SDK-style C# while retaining upstream copyright and GPL notices. It wraps native calls behind a narrow `IFeatureStore` interface and exposes only query, enable, disable, and reset operations needed by the product.

Interop structures use fixed-width integer fields and `IntPtr` only where the Windows ABI requires pointer width. Automated layout tests validate sizes and offsets on both x64 and ARM64. No UI project references native structs directly.

### 5.4 `ViVeManager.Broker`

The broker is an architecture-matched, windowless executable started with `runas`. It performs one bounded scan or mutation batch, returns a structured response, and exits. It does not install itself, persist, listen globally, or accept arbitrary commands.

Communication uses a randomly named local named pipe. Its ACL allows only the initiating Windows user and Administrators. The broker validates the connecting process and accepts a single schema-versioned request containing an allow-listed operation. It rejects unknown fields, excessive batch sizes, unsupported stores, immutable priorities, malformed variants, and requests from a different session.

### 5.5 `ViVeManager.Infrastructure`

Infrastructure supplies atomic settings persistence, append-only history persistence, OS/build detection, package-aware data paths, JSON import/export for history, and localization pack validation.

History uses versioned JSON Lines rather than an embedded database, avoiding another native dependency across both supported architectures. Each record is complete on one line and flushed after append. A malformed final line caused by an interrupted write is quarantined on the next load; earlier records remain usable.

## 6. User experience

The shell uses a WinUI `NavigationView` with these destinations:

- **Features**: local scan, filtering, selection, details, and actions.
- **History**: attempts, results, before/after state, errors, export, and undo.
- **Settings**: theme, language, confirmation preferences, and diagnostics.
- **About**: AGPL/GPL notices, source-code link, privacy statement, version, OS build, and architecture.

The title area contains a persistent **Basic / Advanced** segmented button.

### 6.1 Basic mode

- Scan/refresh local stores.
- Search by numeric ID.
- Enter an ID manually when it is not in scan results.
- Enable, disable, or reset one or more selected IDs.
- Use the User priority and both stores by default, with the exact target summarized before approval.
- Show clear UAC, restart, and experimental-feature warnings.

### 6.2 Advanced mode

- Choose Runtime, Boot, or both stores.
- Choose a mutable priority.
- Set variant, payload kind, and payload after validation.
- Inspect raw state/type/options and translated NTSTATUS/Win32 error details.
- Submit bounded batch operations.

### 6.3 Feature table

The virtualized table contains Feature ID, Store, Enabled State, Priority, Type, Variant, Payload, and scan status. It does not display or imply a functional description. Duplicate IDs across stores or priorities are grouped visually but retain separate configuration rows.

The UI states explicitly that local Feature Store enumeration is not an exhaustive scan of every feature compiled into Windows.

### 6.4 Localization

Simplified Chinese and English are built in, with English as the fallback. A user may import a local JSON language pack. Packs contain strings only, are schema/size validated, cannot contain XAML or executable content, and fall back per key. Language changes apply without restarting where WinUI binding permits it.

## 7. Scan and mutation data flow

### 7.1 Scan

1. Detect OS version, build, process architecture, package identity, and elevation state.
2. Reject builds below 19041 with an informational compatibility page.
3. Query Runtime and Boot stores independently so failure of one does not hide the other.
4. If access is denied, offer one administrator rescan through the broker.
5. Normalize native configurations into domain entries, group duplicates, and publish one immutable scan snapshot to the UI.

### 7.2 Mutation

1. Validate the request in the UI/domain layer.
2. Query and retain the exact pre-change configurations for every target.
3. Display the target IDs, stores, requested state, and restart implications.
4. Start the architecture-matched broker and request UAC approval.
5. Broker repeats all validation and applies the bounded operation.
6. Rescan affected IDs/stores.
7. Append one history record containing timestamp, Windows build, app version, architecture, request, pre-state, post-state, per-item result, error codes, and whether undo is available.
8. Refresh the feature table and show a non-blocking result summary.

### 7.3 Undo

Undo never deletes or rewrites history. It creates a new mutation derived from the selected record's pre-state:

- If an override existed, restore all captured writable properties.
- If no override existed, reset the new override to default.
- For a partially successful batch, include only items that changed successfully.

The normal validation, UAC, broker, rescan, and logging pipeline applies to undo itself.

## 8. Error handling and safety

- Treat UAC cancellation as a canceled attempt, not an application error.
- Keep Runtime and Boot results independent and label incomplete scans.
- Translate native status values when possible while preserving the raw numeric code.
- Reject immutable system/service priorities rather than attempting to override them.
- Validate numeric ranges for ID, variant, payload kind, and payload before elevation.
- Put an upper bound on batch size and pipe message size.
- Never run full reset implicitly or expose it in the first release.
- Never restart Windows automatically; display when a restart may be required.
- After a failed mutation, rescan rather than assuming nothing changed.
- Detect unsupported future native responses and fail closed with a diagnostic export.
- Store no secrets or personal data. History is local and may be cleared or exported by the user.

## 9. Distribution and Store readiness

The release pipeline builds Release binaries for x64 and ARM64, runs architecture-independent tests, cross-builds both packages, and produces one multi-architecture MSIX Bundle. Package assets, display names, Store listing copy, privacy text, license notices, and restricted-capability justifications are included in source-controlled templates.

The packaged application declares only capabilities required for the desktop process and elevated broker. `runFullTrust` and `allowElevation` use must be explained during Store submission. Microsoft documents `allowElevation` as a restricted capability subject to strict approval; the publisher should contact Microsoft before submission. If approval is denied, the same code remains distributable through the direct channel, but a full-featured MSIX Store release is blocked by external policy rather than an implementation defect.

No certificate or Partner Center identity is committed to source. CI and local release builds accept publisher identity and signing material through protected inputs. Unsigned sideload packages are development artifacts only.

## 10. Test strategy

- Domain unit tests for validation, normalization, grouping, mutation planning, and undo planning.
- History tests for append, reload, schema migration, interrupted final writes, export, and clear.
- Localization tests for fallback, invalid packs, oversize packs, and live language switching.
- Broker contract tests for allow-listed operations, ACL/session validation helpers, malformed messages, timeouts, and batch limits.
- Native structure layout tests compiled for x64 and ARM64.
- Non-destructive Windows integration tests for OS detection and local query behavior.
- Mutation integration tests are opt-in and run only in disposable Windows VMs with explicit feature IDs.
- WinUI view-model tests use fake scanners/brokers; UI automation covers keyboard navigation, screen-reader labels, high contrast, scaling, and Basic/Advanced switching.
- Packaging verification builds x64/ARM64 packages and the bundle, validates the manifest, and runs the Windows App Certification Kit when available.

## 11. Success criteria

- The solution builds from a clean checkout for x64 and ARM64.
- A supported Windows device can scan each accessible local store and see structured ID entries.
- Enable, disable, reset, batch, and undo requests pass through the broker and are recorded with before/after state.
- The main UI remains non-elevated outside the broker request.
- The application performs no unsolicited network request and functions offline.
- Chinese, English, and a valid imported language pack work with English fallback.
- Store packaging artifacts and submission documentation are generated without embedding publisher secrets.
- All automated tests pass; destructive mutation tests remain explicitly opt-in.

## 12. References

- [ViVe source and GPL license](https://github.com/thebookisclosed/ViVe)
- [ViVe explanation of build-specific, decentralized feature IDs](https://github.com/thebookisclosed/ViVe/wiki/Which-features-can-ViVeTool-toggle%3F)
- [Windows App SDK and OS version overview](https://learn.microsoft.com/en-us/windows/apps/get-started/versioning-overview)
- [Microsoft Store packaging overview](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/packaging/)
- [Windows application capability declarations](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/app-capability-declarations)
- [GNU GPLv3 and AGPLv3 compatibility](https://www.gnu.org/licenses/gpl-faq.en.html#AGPLGPL)
