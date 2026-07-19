# ViVe Manager Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build an offline WinUI 3 ViVe management application with local Feature Store scanning, basic/advanced controls, an elevated one-shot broker, reversible history, and Microsoft Store-ready x64/ARM64 packaging.

**Architecture:** A normal-integrity WinUI process owns presentation and local persistence. A UI-independent core defines scan, mutation, validation, and undo semantics; a ViVe adapter wraps the native APIs; privileged reads and all writes run through a short-lived elevated named-pipe broker. The same source produces a framework-dependent Store MSIX Bundle and self-contained x64/ARM64 direct artifacts.

**Tech Stack:** C# 14, .NET 10.0.301, WinUI 3, Microsoft.WindowsAppSDK 2.2.0, MSTest 4.3.2, Microsoft.NET.Test.Sdk 18.8.1, System.Text.Json, Windows named pipes, MSIX.

## Global Constraints

- Minimum OS: Windows 10 version 2004, build 19041.
- Supported architectures: x64 and ARM64 only; 32-bit x86 and ARM32 are unsupported.
- Original ViVe Manager code is AGPL-3.0-only; copied ViVe files retain their GPL-3.0-or-later notices.
- No backend, telemetry, online catalog, feature descriptions, PDB download, application-managed updater, persistent service, driver, or scheduled task.
- Main UI stays at normal integrity; every mutation is performed by a one-shot elevated broker.
- Feature scope is query, enable, disable, reset, batch execution, history, and undo.
- All native mutations are opt-in during tests and must run only in disposable Windows VMs.
- Store code contains no signing key or real Partner Center publisher identity.

---

## Planned file structure

```text
ViVeManager.slnx                       Solution entry point
Directory.Build.props                  Shared compiler and analyzer policy
Directory.Packages.props               Central package versions
global.json                            Pins .NET SDK 10.0.301
LICENSE                                AGPL-3.0 text
THIRD_PARTY_NOTICES.md                 ViVe attribution and source offer
src/
  ViVeManager.Core/                    Domain types and pure services
    Features/                          Feature configuration models and scan logic
    Mutations/                         Validation, mutation, and undo planning
    History/                           History contracts
    Localization/                      Language-pack contracts
  ViVeManager.Interop/                 ViVe upstream code and native adapter
    Upstream/                          Copied GPL-covered ViVe source
    NativeFeatureStore.cs              Domain-facing adapter
  ViVeManager.Broker.Contracts/        Versioned request/response protocol
  ViVeManager.Broker/                  Elevated one-shot process and pipe host
  ViVeManager.Infrastructure/          JSONL history, settings, localization, OS info
  ViVeManager.App/                     WinUI 3 application, views, and view models
tests/
  ViVeManager.Core.Tests/              Pure domain tests
  ViVeManager.Interop.Tests/           ABI/layout and adapter tests
  ViVeManager.Broker.Tests/            Protocol/processor tests
  ViVeManager.Infrastructure.Tests/    Persistence/localization tests
eng/
  GenerateAssets.ps1                   Deterministic Store PNG asset generator
  Build-Packages.ps1                   x64/ARM64 release build and bundle entry point
  Verify.ps1                           Complete local verification entry point
store/
  listing-en-US.md                     English Store copy
  listing-zh-CN.md                     Chinese Store copy
  privacy.md                           Offline/no-data privacy statement
  capability-justification.md          runFullTrust/allowElevation submission text
.github/workflows/build.yml            Restore, test, build, and package matrix
```

### Task 1: Repository and solution scaffold

**Files:**
- Create: `global.json`
- Create: `Directory.Build.props`
- Create: `Directory.Packages.props`
- Create: `ViVeManager.slnx`
- Create: `LICENSE`
- Create: `THIRD_PARTY_NOTICES.md`
- Create: all `src/*/*.csproj` and `tests/*/*.csproj` files listed above
- Test: `tests/ViVeManager.Core.Tests/ArchitectureSmokeTests.cs`

**Interfaces:**
- Produces: a restorable solution whose owned libraries use nullable reference types, implicit usings, deterministic builds, and warnings as errors.
- Produces: central versions `Microsoft.WindowsAppSDK=2.2.0`, `MSTest.TestFramework=4.3.2`, `MSTest.TestAdapter=4.3.2`, `Microsoft.NET.Test.Sdk=18.8.1`.

- [ ] **Step 1: Write the failing architecture smoke test**

```csharp
using ViVeManager.Core;

namespace ViVeManager.Core.Tests;

[TestClass]
public sealed class ArchitectureSmokeTests
{
    [TestMethod]
    public void CoreAssembly_HasExpectedName()
    {
        Assert.AreEqual("ViVeManager.Core", typeof(CoreAssemblyMarker).Assembly.GetName().Name);
    }
}
```

- [ ] **Step 2: Run the test before the solution exists**

Run: `dotnet test tests/ViVeManager.Core.Tests/ViVeManager.Core.Tests.csproj`

Expected: FAIL because the project and `CoreAssemblyMarker` do not exist.

- [ ] **Step 3: Create the shared build files and project graph**

Use this root policy:

```xml
<!-- Directory.Build.props -->
<Project>
  <PropertyGroup>
    <LangVersion>14.0</LangVersion>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <Deterministic>true</Deterministic>
    <ContinuousIntegrationBuild Condition="'$(CI)' == 'true'">true</ContinuousIntegrationBuild>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  </PropertyGroup>
</Project>
```

Use central package management:

```xml
<!-- Directory.Packages.props -->
<Project>
  <PropertyGroup><ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally></PropertyGroup>
  <ItemGroup>
    <PackageVersion Include="Microsoft.WindowsAppSDK" Version="2.2.0" />
    <PackageVersion Include="Microsoft.NET.Test.Sdk" Version="18.8.1" />
    <PackageVersion Include="MSTest.TestAdapter" Version="4.3.2" />
    <PackageVersion Include="MSTest.TestFramework" Version="4.3.2" />
  </ItemGroup>
</Project>
```

Every pure library targets `net10.0`. Interop, broker, infrastructure, and app target `net10.0-windows10.0.19041.0`. Broker and app declare `<Platforms>x64;ARM64</Platforms>` and `<RuntimeIdentifiers>win-x64;win-arm64</RuntimeIdentifiers>`.

- [ ] **Step 4: Add the minimal core marker**

```csharp
namespace ViVeManager.Core;

public sealed class CoreAssemblyMarker;
```

- [ ] **Step 5: Restore and run the smoke test**

Run: `dotnet restore ViVeManager.slnx && dotnet test tests/ViVeManager.Core.Tests/ViVeManager.Core.Tests.csproj --no-restore`

Expected: PASS, 1 test, 0 failures.

- [ ] **Step 6: Commit the scaffold**

```powershell
git add global.json Directory.Build.props Directory.Packages.props ViVeManager.slnx LICENSE THIRD_PARTY_NOTICES.md src tests
git commit -m "build: scaffold ViVe Manager solution"
```

### Task 2: Feature domain model and mutation validation

**Files:**
- Create: `src/ViVeManager.Core/Features/FeatureEnums.cs`
- Create: `src/ViVeManager.Core/Features/FeatureConfiguration.cs`
- Create: `src/ViVeManager.Core/Mutations/MutationRequest.cs`
- Create: `src/ViVeManager.Core/Mutations/MutationValidator.cs`
- Test: `tests/ViVeManager.Core.Tests/MutationValidatorTests.cs`

**Interfaces:**
- Produces: `FeatureStoreKind`, `FeatureEnabledState`, `FeaturePriority`, `FeaturePayloadKind`, and `FeatureOperation`.
- Produces: `FeatureConfiguration(uint FeatureId, FeatureStoreKind Store, FeaturePriority Priority, FeatureEnabledState EnabledState, bool IsExperiment, bool HasSubscriptions, uint Variant, FeaturePayloadKind PayloadKind, uint Payload)`.
- Produces: `MutationRequest(IReadOnlyList<uint> FeatureIds, FeatureOperation Operation, FeatureStoreSelection Stores, FeaturePriority Priority, uint Variant, FeaturePayloadKind PayloadKind, uint Payload)`.
- Produces: `MutationValidator.Validate(MutationRequest request) -> ValidationResult`.

- [ ] **Step 1: Write failing validation tests**

```csharp
[TestMethod]
public void Validate_RejectsEmptyIdsAndImmutablePriority()
{
    var empty = MutationValidator.Validate(new([], FeatureOperation.Enable,
        FeatureStoreSelection.Runtime, FeaturePriority.User, 0, FeaturePayloadKind.None, 0));
    Assert.IsFalse(empty.IsValid);
    CollectionAssert.Contains(empty.Errors.ToArray(), "At least one feature ID is required.");

    var immutable = MutationValidator.Validate(new([42], FeatureOperation.Enable,
        FeatureStoreSelection.Runtime, FeaturePriority.ImageDefault, 0, FeaturePayloadKind.None, 0));
    Assert.IsFalse(immutable.IsValid);
    CollectionAssert.Contains(immutable.Errors.ToArray(), "Priority ImageDefault is immutable.");
}

[TestMethod]
public void Validate_RejectsVariantOver63AndAcceptsBoundedRequest()
{
    Assert.IsFalse(MutationValidator.Validate(new([42], FeatureOperation.Enable,
        FeatureStoreSelection.Both, FeaturePriority.User, 64, FeaturePayloadKind.Resident, 1)).IsValid);
    Assert.IsTrue(MutationValidator.Validate(new([42], FeatureOperation.Disable,
        FeatureStoreSelection.Both, FeaturePriority.User, 63, FeaturePayloadKind.External, uint.MaxValue)).IsValid);
}
```

- [ ] **Step 2: Run the focused tests**

Run: `dotnet test tests/ViVeManager.Core.Tests --filter MutationValidatorTests`

Expected: FAIL because the domain types do not exist.

- [ ] **Step 3: Implement exact enum values and immutable records**

```csharp
public enum FeatureStoreKind : uint { Boot = 0, Runtime = 1 }
public enum FeatureEnabledState : uint { Default = 0, Disabled = 1, Enabled = 2 }
public enum FeaturePriority : uint
{
    ImageDefault = 0, EKB = 1, Safeguard = 2, ImageDefaultEditionOverride = 3,
    Service = 4, Dynamic = 6, User = 8, Security = 9, UserPolicy = 10,
    Test = 12, ImageOverride = 15
}
[Flags] public enum FeaturePayloadKind : uint { None = 0, Resident = 1, External = 2 }
public enum FeatureOperation { Enable, Disable, Reset }
[Flags] public enum FeatureStoreSelection { None = 0, Runtime = 1, Boot = 2, Both = Runtime | Boot }
```

`MutationValidator` must enforce: 1–256 distinct nonzero IDs, at least one store, variant 0–63, payload kind 0–3, immutable priorities `{ImageDefault,EKB,ImageDefaultEditionOverride,Security,ImageOverride}`, and UserPolicy requests with zero variant/payload fields.

- [ ] **Step 4: Run all core tests**

Run: `dotnet test tests/ViVeManager.Core.Tests`

Expected: PASS, 3 tests, 0 failures.

- [ ] **Step 5: Commit the domain model**

```powershell
git add src/ViVeManager.Core tests/ViVeManager.Core.Tests
git commit -m "feat: add feature mutation domain model"
```

### Task 3: Local scan normalization

**Files:**
- Create: `src/ViVeManager.Core/Features/IFeatureStore.cs`
- Create: `src/ViVeManager.Core/Features/FeatureStoreException.cs`
- Create: `src/ViVeManager.Core/Features/FeatureScanResult.cs`
- Create: `src/ViVeManager.Core/Features/FeatureScanner.cs`
- Test: `tests/ViVeManager.Core.Tests/FeatureScannerTests.cs`
- Test support: `tests/ViVeManager.Core.Tests/TestSupport/FakeFeatureStore.cs`

**Interfaces:**
- Consumes: `FeatureConfiguration` and `FeatureStoreKind` from Task 2.
- Produces: `IFeatureStore.QueryAllAsync(FeatureStoreKind, CancellationToken)` and `IFeatureStore.QueryAsync(uint, FeatureStoreKind, CancellationToken)`.
- Produces: `FeatureScanResult(IReadOnlyList<FeatureConfiguration> Entries, IReadOnlyList<StoreScanFailure> Failures, DateTimeOffset ScannedAt)`.
- Produces: `FeatureScanner.ScanAsync(IFeatureStore, CancellationToken)`.

- [ ] **Step 1: Write a failing partial-scan test**

```csharp
[TestMethod]
public async Task ScanAsync_PreservesRuntimeWhenBootFails()
{
    var store = new FakeFeatureStore
    {
        Runtime = [new(42, FeatureStoreKind.Runtime, FeaturePriority.User,
            FeatureEnabledState.Enabled, false, false, 0, FeaturePayloadKind.None, 0)],
        BootError = new FeatureStoreException(FeatureStoreKind.Boot, unchecked((int)0xC0000022), "Access denied")
    };

    var result = await new FeatureScanner(store).ScanAsync(CancellationToken.None);

    Assert.AreEqual(1, result.Entries.Count);
    Assert.AreEqual(FeatureStoreKind.Runtime, result.Entries[0].Store);
    Assert.AreEqual(1, result.Failures.Count);
    Assert.AreEqual(FeatureStoreKind.Boot, result.Failures[0].Store);
}
```

- [ ] **Step 2: Run the focused scan test**

Run: `dotnet test tests/ViVeManager.Core.Tests --filter FeatureScannerTests`

Expected: FAIL because `IFeatureStore` and `FeatureScanner` do not exist.

- [ ] **Step 3: Implement independent Runtime and Boot queries**

```csharp
public async Task<FeatureScanResult> ScanAsync(CancellationToken cancellationToken)
{
    var entries = new List<FeatureConfiguration>();
    var failures = new List<StoreScanFailure>();
    foreach (var store in new[] { FeatureStoreKind.Runtime, FeatureStoreKind.Boot })
    {
        try { entries.AddRange(await featureStore.QueryAllAsync(store, cancellationToken)); }
        catch (FeatureStoreException ex) { failures.Add(new(ex.Store, ex.StatusCode, ex.Message)); }
    }

    var ordered = entries.OrderBy(x => x.FeatureId).ThenBy(x => x.Store).ThenBy(x => x.Priority).ToArray();
    return new(ordered, failures, DateTimeOffset.UtcNow);
}
```

`FakeFeatureStore` implements both `IFeatureStore` methods, returns configurable Runtime/Boot arrays, throws configurable Runtime/Boot exceptions, and records `(FeatureId, Store)` single-query calls. It contains no native or file-system access.

- [ ] **Step 4: Verify scan behavior**

Run: `dotnet test tests/ViVeManager.Core.Tests --filter FeatureScannerTests`

Expected: PASS, including empty-store, cancellation, ordering, and partial-failure cases.

- [ ] **Step 5: Commit scan normalization**

```powershell
git add src/ViVeManager.Core/Features tests/ViVeManager.Core.Tests
git commit -m "feat: add local feature scan service"
```

### Task 4: Mutation and undo planning

**Files:**
- Create: `src/ViVeManager.Core/Mutations/FeatureMutation.cs`
- Create: `src/ViVeManager.Core/Mutations/MutationPlanner.cs`
- Create: `src/ViVeManager.Core/Mutations/UndoPlanner.cs`
- Create: `src/ViVeManager.Core/History/OperationHistoryRecord.cs`
- Test: `tests/ViVeManager.Core.Tests/MutationPlannerTests.cs`
- Test: `tests/ViVeManager.Core.Tests/UndoPlannerTests.cs`
- Test support: `tests/ViVeManager.Core.Tests/TestSupport/OperationHistoryRecordFactory.cs`

**Interfaces:**
- Consumes: Task 2 request/configuration types.
- Produces: `FeatureMutation(uint FeatureId, FeatureStoreKind Store, FeaturePriority Priority, FeatureOperation Operation, FeatureEnabledState State, uint Variant, FeaturePayloadKind PayloadKind, uint Payload)`.
- Produces: `MutationPlanner.Create(MutationRequest) -> IReadOnlyList<FeatureMutation>`.
- Produces: `UndoPlanner.Create(OperationHistoryRecord) -> IReadOnlyList<FeatureMutation>`.

- [ ] **Step 1: Write failing planner tests**

```csharp
[TestMethod]
public void Create_ExpandsBothStoresAndMapsEnableState()
{
    var request = new MutationRequest([7], FeatureOperation.Enable, FeatureStoreSelection.Both,
        FeaturePriority.User, 3, FeaturePayloadKind.Resident, 99);
    var result = MutationPlanner.Create(request);
    Assert.AreEqual(2, result.Count);
    Assert.IsTrue(result.All(x => x.State == FeatureEnabledState.Enabled));
    CollectionAssert.AreEquivalent(new[] { FeatureStoreKind.Runtime, FeatureStoreKind.Boot }, result.Select(x => x.Store).ToArray());
}

[TestMethod]
public void CreateUndo_ResetsWhenNoPreviousOverrideExisted()
{
    var record = OperationHistoryRecordFactory.SuccessWithMissingBefore(featureId: 7, FeatureStoreKind.Runtime);
    var undo = UndoPlanner.Create(record);
    Assert.AreEqual(FeatureOperation.Reset, undo.Single().Operation);
}
```

- [ ] **Step 2: Run both planner test classes**

Run: `dotnet test tests/ViVeManager.Core.Tests --filter "MutationPlannerTests|UndoPlannerTests"`

Expected: FAIL because planners and history records do not exist.

- [ ] **Step 3: Implement deterministic request expansion and undo rules**

`MutationPlanner` must de-duplicate/sort IDs and expand stores in Runtime-then-Boot order. `UndoPlanner` must include successful result items only; restore captured writable properties when `Before` is present and emit Reset when `Before` is absent.

```csharp
var state = request.Operation switch
{
    FeatureOperation.Enable => FeatureEnabledState.Enabled,
    FeatureOperation.Disable => FeatureEnabledState.Disabled,
    FeatureOperation.Reset => FeatureEnabledState.Default,
    _ => throw new ArgumentOutOfRangeException(nameof(request))
};
```

`OperationHistoryRecordFactory` provides `SuccessWithMissingBefore`, `SuccessWithExistingBefore`, and `PartialSuccess` methods that construct schema-version-1 records with fixed UTC timestamps and no environment dependencies.

- [ ] **Step 4: Run core tests**

Run: `dotnet test tests/ViVeManager.Core.Tests`

Expected: PASS with deterministic ordering, both-store expansion, partial-success undo, restore-existing, and reset-missing coverage.

- [ ] **Step 5: Commit mutation planning**

```powershell
git add src/ViVeManager.Core tests/ViVeManager.Core.Tests
git commit -m "feat: add mutation and undo planning"
```

### Task 5: Append-only history persistence

**Files:**
- Create: `src/ViVeManager.Infrastructure/History/JsonLinesHistoryStore.cs`
- Create: `src/ViVeManager.Infrastructure/History/HistoryJsonContext.cs`
- Create: `src/ViVeManager.Infrastructure/History/HistoryCorruptException.cs`
- Create: `src/ViVeManager.Infrastructure/Storage/AppDataPaths.cs`
- Create: `src/ViVeManager.Core/History/IHistoryStore.cs`
- Test: `tests/ViVeManager.Infrastructure.Tests/JsonLinesHistoryStoreTests.cs`
- Test support: `tests/ViVeManager.Infrastructure.Tests/TestSupport/TemporaryDirectory.cs`
- Test support: `tests/ViVeManager.Infrastructure.Tests/TestSupport/HistoryTestData.cs`

**Interfaces:**
- Consumes: `OperationHistoryRecord` from Task 4.
- Produces: `IHistoryStore.AppendAsync`, `ReadAllAsync`, `ExportAsync`, and `ClearAsync`.
- Produces: package-aware `%LocalAppData%/Packages/<identity>/LocalState` use through `ApplicationData.Current.LocalFolder`, with `%LocalAppData%/ViVeManager` fallback for unpackaged builds.

- [ ] **Step 1: Write failing persistence tests using a temporary directory**

```csharp
[TestMethod]
public async Task AppendAndReadAll_RoundTripsInAppendOrder()
{
    using var temp = new TemporaryDirectory();
    var store = new JsonLinesHistoryStore(Path.Combine(temp.Path, "history-v1.jsonl"));
    var first = HistoryTestData.Success(Guid.NewGuid(), 1);
    var second = HistoryTestData.Success(Guid.NewGuid(), 2);
    await store.AppendAsync(first, CancellationToken.None);
    await store.AppendAsync(second, CancellationToken.None);
    CollectionAssert.AreEqual(new[] { first.Id, second.Id },
        (await store.ReadAllAsync(CancellationToken.None)).Select(x => x.Id).ToArray());
}

[TestMethod]
public async Task ReadAll_QuarantinesMalformedFinalLine()
{
    using var temp = new TemporaryDirectory();
    var path = Path.Combine(temp.Path, "history-v1.jsonl");
    var validRecordJson = HistoryTestData.Serialize(HistoryTestData.Success(Guid.NewGuid(), 1));
    await File.WriteAllTextAsync(path, validRecordJson + Environment.NewLine + "{interrupted");
    var records = await new JsonLinesHistoryStore(path).ReadAllAsync(CancellationToken.None);
    Assert.AreEqual(1, records.Count);
    Assert.IsTrue(File.Exists(path + ".recovered"));
}
```

- [ ] **Step 2: Run infrastructure tests**

Run: `dotnet test tests/ViVeManager.Infrastructure.Tests --filter JsonLinesHistoryStoreTests`

Expected: FAIL because the store does not exist.

- [ ] **Step 3: Implement serialized append with flush-to-disk**

Use a `SemaphoreSlim` around file operations. Serialize one compact record per line with source-generated `System.Text.Json`; append UTF-8 without BOM; call `FlushAsync` followed by `Flush(flushToDisk: true)`. On load, only a malformed last nonempty line is quarantined; malformed earlier lines throw `HistoryCorruptException`.

`TemporaryDirectory` creates a unique directory under `Path.GetTempPath()` and recursively removes only that verified directory on dispose. `HistoryTestData` constructs schema-version-1 records and serializes them with the same source-generated JSON options as production.

- [ ] **Step 4: Run history tests**

Run: `dotnet test tests/ViVeManager.Infrastructure.Tests --filter JsonLinesHistoryStoreTests`

Expected: PASS for append, ordering, concurrent append, empty file, malformed tail, malformed middle, export, and clear.

- [ ] **Step 5: Commit history persistence**

```powershell
git add src/ViVeManager.Infrastructure tests/ViVeManager.Infrastructure.Tests
git commit -m "feat: persist reversible operation history"
```

### Task 6: ViVe source port and native adapter

**Files:**
- Create: `src/ViVeManager.Interop/Upstream/NativeEnums.cs`
- Create: `src/ViVeManager.Interop/Upstream/NativeStructs.cs`
- Create: `src/ViVeManager.Interop/Upstream/NativeMethods.Ntdll.cs`
- Create: `src/ViVeManager.Interop/Upstream/FeatureManager.cs`
- Create: `src/ViVeManager.Interop/Upstream/ObfuscationHelpers.cs`
- Create: `src/ViVeManager.Interop/Upstream/FeaturePropertyOverflowException.cs`
- Create: `src/ViVeManager.Interop/INativeFeatureStore.cs`
- Create: `src/ViVeManager.Interop/NativeFeatureStore.cs`
- Create: `src/ViVeManager.Interop/NativeStatus.cs`
- Test: `tests/ViVeManager.Interop.Tests/NativeLayoutTests.cs`
- Test: `tests/ViVeManager.Interop.Tests/NativeFeatureStoreMappingTests.cs`

**Interfaces:**
- Consumes: `IFeatureStore` and core feature/mutation types.
- Produces: `INativeFeatureStore : IFeatureStore` with `ApplyAsync(IReadOnlyList<FeatureMutation>, CancellationToken) -> IReadOnlyList<MutationItemResult>`.
- Produces: `NativeFeatureStore : INativeFeatureStore`.

- [ ] **Step 1: Write failing ABI and mapping tests**

```csharp
[TestMethod]
public void ConfigurationStruct_HasStableTwelveByteLayout()
{
    Assert.AreEqual(12, Marshal.SizeOf<RTL_FEATURE_CONFIGURATION>());
    Assert.AreEqual((IntPtr)0, Marshal.OffsetOf<RTL_FEATURE_CONFIGURATION>(nameof(RTL_FEATURE_CONFIGURATION.FeatureId)));
    Assert.AreEqual((IntPtr)4, Marshal.OffsetOf<RTL_FEATURE_CONFIGURATION>(nameof(RTL_FEATURE_CONFIGURATION.CompactState)));
    Assert.AreEqual((IntPtr)8, Marshal.OffsetOf<RTL_FEATURE_CONFIGURATION>(nameof(RTL_FEATURE_CONFIGURATION.VariantPayload)));
}

[TestMethod]
public void MapConfiguration_PreservesCompactProperties()
{
    var native = new RTL_FEATURE_CONFIGURATION { FeatureId = 77, CompactState = 0, VariantPayload = 9 };
    native.Priority = RTL_FEATURE_CONFIGURATION_PRIORITY.User;
    native.EnabledState = RTL_FEATURE_ENABLED_STATE.Enabled;
    native.Variant = 63;
    native.VariantPayloadKind = RTL_FEATURE_VARIANT_PAYLOAD_KIND.External;
    var mapped = NativeFeatureStore.Map(native, FeatureStoreKind.Runtime);
    Assert.AreEqual((uint)77, mapped.FeatureId);
    Assert.AreEqual(FeaturePriority.User, mapped.Priority);
    Assert.AreEqual((uint)63, mapped.Variant);
}
```

- [ ] **Step 2: Run interop tests**

Run: `dotnet test tests/ViVeManager.Interop.Tests`

Expected: FAIL because the native structs and adapter do not exist.

- [ ] **Step 3: Copy the required upstream ViVe files verbatim, then modernize project configuration only**

Copy from the reviewed `thebookisclosed/ViVe` source snapshot. Retain every GPL header. Enable unsafe blocks in `ViVeManager.Interop.csproj`; add `Microsoft.Win32.Registry` only if the .NET reference pack requires it. Do not include FeatureNaming, update checking, subscriptions, LKG repair UI, or ViVeTool console sources.

- [ ] **Step 4: Implement the narrow adapter**

```csharp
public Task<IReadOnlyList<FeatureConfiguration>> QueryAllAsync(FeatureStoreKind store, CancellationToken cancellationToken)
{
    cancellationToken.ThrowIfCancellationRequested();
    var native = FeatureManager.QueryAllFeatureConfigurations((RTL_FEATURE_CONFIGURATION_TYPE)store) ?? [];
    return Task.FromResult<IReadOnlyList<FeatureConfiguration>>(native.Select(x => Map(x, store)).ToArray());
}
```

`ApplyAsync` must group mutations by store, map Reset to `ResetState`, map Enable/Disable to `FeatureState | VariantState`, call `SetFeatureConfigurations`, and return the raw status without treating a nonzero status as success.

- [ ] **Step 5: Run tests and cross-build the interop library**

Run:

```powershell
dotnet test tests/ViVeManager.Interop.Tests
dotnet build src/ViVeManager.Interop -c Release -p:Platform=x64 -r win-x64
dotnet build src/ViVeManager.Interop -c Release -p:Platform=ARM64 -r win-arm64
```

Expected: tests PASS; both builds exit 0 without warnings.

- [ ] **Step 6: Commit the ViVe adapter**

```powershell
git add src/ViVeManager.Interop tests/ViVeManager.Interop.Tests THIRD_PARTY_NOTICES.md
git commit -m "feat: integrate ViVe native feature store adapter"
```

### Task 7: Versioned broker protocol and command processor

**Files:**
- Create: `src/ViVeManager.Broker.Contracts/BrokerProtocol.cs`
- Create: `src/ViVeManager.Broker.Contracts/BrokerJsonContext.cs`
- Create: `src/ViVeManager.Broker/BrokerCommandProcessor.cs`
- Create: `src/ViVeManager.Broker/BrokerExitCodes.cs`
- Test: `tests/ViVeManager.Broker.Tests/BrokerCommandProcessorTests.cs`
- Test support: `tests/ViVeManager.Broker.Tests/TestSupport/BrokerTestDoubles.cs`

**Interfaces:**
- Consumes: core mutation types and `NativeFeatureStore` behavior.
- Produces: `BrokerRequest(int ProtocolVersion, Guid CorrelationId, BrokerCommand Command, IReadOnlyList<FeatureMutation> Mutations)`.
- Produces: `BrokerResponse(int ProtocolVersion, Guid CorrelationId, BrokerOutcome Outcome, IReadOnlyList<MutationItemResult> Items, BrokerError? Error)`.
- Produces: `BrokerCommandProcessor.ProcessAsync(BrokerRequest, CancellationToken)`.

- [ ] **Step 1: Write failing protocol validation tests**

```csharp
[TestMethod]
public async Task ProcessAsync_RejectsUnknownVersionWithoutTouchingStore()
{
    var fake = new RecordingNativeStore();
    var processor = new BrokerCommandProcessor(fake);
    var response = await processor.ProcessAsync(new(99, Guid.NewGuid(), BrokerCommand.Mutate, []), CancellationToken.None);
    Assert.AreEqual(BrokerOutcome.Rejected, response.Outcome);
    Assert.AreEqual("protocol-version", response.Error!.Code);
    Assert.AreEqual(0, fake.ApplyCalls);
}

[TestMethod]
public async Task ProcessAsync_RejectsMoreThan256Mutations()
{
    var request = BrokerRequestFactory.Mutations(Enumerable.Range(1, 257).Select(TestMutation).ToArray());
    var response = await new BrokerCommandProcessor(new RecordingNativeStore()).ProcessAsync(request, CancellationToken.None);
    Assert.AreEqual(BrokerOutcome.Rejected, response.Outcome);
}
```

- [ ] **Step 2: Run broker tests**

Run: `dotnet test tests/ViVeManager.Broker.Tests --filter BrokerCommandProcessorTests`

Expected: FAIL because protocol and processor types do not exist.

- [ ] **Step 3: Implement the allow-listed protocol**

Allow only `Scan` and `Mutate`, protocol version `1`, one correlation ID, at most 256 mutations, and a serialized message limit of 1 MiB. Re-run `MutationValidator`-equivalent constraints inside the broker. Return structured rejection instead of throwing across the pipe.

`BrokerTestDoubles.cs` defines `RecordingNativeStore` with `ApplyCalls` and captured mutations, `BrokerRequestFactory.Scan/Mutations`, and `TestMutation(int id)` returning a valid Runtime/User/Enable mutation.

- [ ] **Step 4: Run broker tests**

Run: `dotnet test tests/ViVeManager.Broker.Tests --filter BrokerCommandProcessorTests`

Expected: PASS for version, command, count, immutable priority, malformed fields, scan, mutation success, and native failure.

- [ ] **Step 5: Commit the protocol**

```powershell
git add src/ViVeManager.Broker.Contracts src/ViVeManager.Broker tests/ViVeManager.Broker.Tests
git commit -m "feat: define elevated broker protocol"
```

### Task 8: Secure one-shot named-pipe broker

**Files:**
- Create: `src/ViVeManager.Broker/Pipe/BrokerPipeHost.cs`
- Create: `src/ViVeManager.Broker/Pipe/PipeSecurityFactory.cs`
- Create: `src/ViVeManager.Broker/Program.cs`
- Create: `src/ViVeManager.Infrastructure/Broker/BrokerClient.cs`
- Create: `src/ViVeManager.Infrastructure/Broker/BrokerLauncher.cs`
- Create: `src/ViVeManager.Infrastructure/Broker/IBrokerClient.cs`
- Test: `tests/ViVeManager.Broker.Tests/BrokerPipeIntegrationTests.cs`
- Test support: reuse `tests/ViVeManager.Broker.Tests/TestSupport/BrokerTestDoubles.cs`

**Interfaces:**
- Consumes: Task 7 request/response JSON.
- Produces: `IBrokerClient.ExecuteAsync(BrokerRequest, CancellationToken)`.
- Produces: `BrokerLauncher` that starts the architecture-matched packaged or unpackaged broker with `UseShellExecute=true`, `Verb="runas"`, a random pipe name, initiating PID, and session ID.

- [ ] **Step 1: Write a failing same-user pipe round-trip test**

```csharp
[TestMethod]
public async Task HostAndClient_RoundTripOneRequestThenHostStops()
{
    var pipeName = "ViVeManager.Tests." + Guid.NewGuid().ToString("N");
    var host = BrokerPipeHost.CreateForCurrentUser(pipeName, new EchoProcessor(), maxMessageBytes: 1_048_576);
    var hostTask = host.RunOnceAsync(CancellationToken.None);
    var response = await BrokerClient.ConnectForTests(pipeName).ExecuteAsync(BrokerRequestFactory.Scan(), CancellationToken.None);
    await hostTask;
    Assert.AreEqual(BrokerOutcome.Success, response.Outcome);
    await Assert.ThrowsExactlyAsync<TimeoutException>(() => BrokerClient.ConnectForTests(pipeName, TimeSpan.FromMilliseconds(100))
        .ExecuteAsync(BrokerRequestFactory.Scan(), CancellationToken.None));
}
```

- [ ] **Step 2: Run pipe tests**

Run: `dotnet test tests/ViVeManager.Broker.Tests --filter BrokerPipeIntegrationTests`

Expected: FAIL because pipe host/client types do not exist.

- [ ] **Step 3: Implement pipe ACL, framing, timeout, and one-request lifetime**

Use the current Windows user SID plus Builtin Administrators in `PipeSecurity`; reject remote clients; frame messages as a 4-byte little-endian length followed by UTF-8 JSON; reject lengths below 2 or above 1,048,576; use a 30-second connect timeout and 120-second operation timeout. The host closes after one response.

Add `EchoProcessor` to `BrokerTestDoubles.cs`; it returns a success response with the request correlation ID. `BrokerClient.ConnectForTests` is an internal factory exposed to the test assembly through `InternalsVisibleTo` and never launches UAC.

- [ ] **Step 4: Implement UAC launch outcomes**

Map Win32 error 1223 to `BrokerLaunchOutcome.Canceled`; map missing broker to `NotFound`; preserve other `Win32Exception.NativeErrorCode` values. Do not write a history success record when UAC is canceled.

- [ ] **Step 5: Run pipe and broker tests**

Run: `dotnet test tests/ViVeManager.Broker.Tests`

Expected: PASS for round trip, one-shot close, oversize frame, wrong protocol, connect timeout, cancellation, and processor exception conversion.

- [ ] **Step 6: Commit broker transport**

```powershell
git add src/ViVeManager.Broker src/ViVeManager.Infrastructure tests/ViVeManager.Broker.Tests
git commit -m "feat: add secure one-shot elevated broker"
```

### Task 9: Application orchestration and reversible execution

**Files:**
- Create: `src/ViVeManager.Infrastructure/Operations/FeatureOperationService.cs`
- Create: `src/ViVeManager.Infrastructure/Operations/OperationEnvironment.cs`
- Create: `src/ViVeManager.Infrastructure/Diagnostics/WindowsEnvironmentInfo.cs`
- Test: `tests/ViVeManager.Infrastructure.Tests/FeatureOperationServiceTests.cs`
- Test support: `tests/ViVeManager.Infrastructure.Tests/TestSupport/OperationHarness.cs`

**Interfaces:**
- Consumes: scanner, planner, broker client, and history store.
- Produces: `ScanAsync(bool allowElevation, CancellationToken)`.
- Produces: `ExecuteAsync(MutationRequest, CancellationToken)`.
- Produces: `UndoAsync(Guid historyId, CancellationToken)`.

- [ ] **Step 1: Write a failing successful-operation test**

```csharp
[TestMethod]
public async Task ExecuteAsync_CapturesBeforeRunsBrokerRescansAndAppendsHistory()
{
    var harness = OperationHarness.ForExistingFeature(42, FeatureEnabledState.Disabled);
    var result = await harness.Service.ExecuteAsync(TestRequests.Enable(42), CancellationToken.None);
    Assert.AreEqual(OperationOutcome.Success, result.Outcome);
    Assert.AreEqual(1, harness.Broker.Requests.Count);
    Assert.AreEqual(FeatureEnabledState.Disabled, harness.History.Single().Items.Single().Before!.EnabledState);
    Assert.AreEqual(FeatureEnabledState.Enabled, harness.History.Single().Items.Single().After!.EnabledState);
}
```

- [ ] **Step 2: Run operation-service tests**

Run: `dotnet test tests/ViVeManager.Infrastructure.Tests --filter FeatureOperationServiceTests`

Expected: FAIL because the service does not exist.

- [ ] **Step 3: Implement the ordered operation pipeline**

The exact order is validate → capture pre-state → launch broker → rescan affected IDs/stores → append history → return result. Append records for success, partial failure, native failure, and UAC cancellation; set `CanUndo=true` only when at least one item changed successfully and its pre-state was captured.

`OperationHarness` wires in-memory `IFeatureStore`, `IBrokerClient`, clock, environment info, and history doubles; exposes captured broker requests and history records; `TestRequests.Enable(uint)` returns a valid Runtime/User request.

- [ ] **Step 4: Implement undo through the same pipeline**

Load the selected history record, call `UndoPlanner.Create`, reject records with `CanUndo=false`, execute the derived batch, and set `UndoesRecordId` on the new append-only history record.

- [ ] **Step 5: Run infrastructure tests**

Run: `dotnet test tests/ViVeManager.Infrastructure.Tests`

Expected: PASS for success, partial result, native error, UAC canceled, missing pre-state, post-scan failure, and undo.

- [ ] **Step 6: Commit orchestration**

```powershell
git add src/ViVeManager.Infrastructure tests/ViVeManager.Infrastructure.Tests
git commit -m "feat: orchestrate scans mutations and undo"
```

### Task 10: Offline localization and settings

**Files:**
- Create: `src/ViVeManager.Core/Localization/ILocalizationService.cs`
- Create: `src/ViVeManager.Infrastructure/Localization/JsonLocalizationService.cs`
- Create: `src/ViVeManager.Infrastructure/Localization/LanguagePack.cs`
- Create: `src/ViVeManager.Infrastructure/Settings/AppSettingsStore.cs`
- Create: `src/ViVeManager.App/Localization/en-US.json`
- Create: `src/ViVeManager.App/Localization/zh-CN.json`
- Test: `tests/ViVeManager.Infrastructure.Tests/LocalizationTests.cs`
- Test support: `tests/ViVeManager.Infrastructure.Tests/TestSupport/LocalizationHarness.cs`

**Interfaces:**
- Produces: `ILocalizationService.Get(string key)`, `SetLanguageAsync`, `ImportAsync`, `CurrentLanguage`, and `LanguageChanged`.
- Produces: version-1 language pack schema `{ schemaVersion, languageTag, displayName, strings }` with strings only.

- [ ] **Step 1: Write failing fallback and validation tests**

```csharp
[TestMethod]
public async Task MissingChineseKey_FallsBackToEnglish()
{
    var service = LocalizationHarness.Create(en: new() { ["Action.Enable"] = "Enable" }, zh: new());
    await service.SetLanguageAsync("zh-CN", CancellationToken.None);
    Assert.AreEqual("Enable", service.Get("Action.Enable"));
}

[TestMethod]
public async Task Import_RejectsXamlAndOversizeValues()
{
    var service = LocalizationHarness.CreateDefault();
    await Assert.ThrowsExactlyAsync<LanguagePackValidationException>(() => service.ImportAsync(
        """{"schemaVersion":1,"languageTag":"xx","displayName":"X","strings":{"A":"<ResourceDictionary/>"}}""",
        CancellationToken.None));
}
```

- [ ] **Step 2: Run localization tests**

Run: `dotnet test tests/ViVeManager.Infrastructure.Tests --filter LocalizationTests`

Expected: FAIL because localization types do not exist.

- [ ] **Step 3: Implement local language packs and atomic settings**

Limit imports to 512 KiB, 2,048 keys, key length 128, value length 4,096, and reject `<`, `>`, NUL, duplicate keys, invalid BCP-47-like tags, and unsupported schema versions. Persist imported packs beneath `Languages/` and settings by write-temp-then-`File.Move(overwrite:true)`.

`LocalizationHarness.Create` writes supplied English and Chinese dictionaries into a temporary directory and returns a service configured with that directory. `CreateDefault` supplies one complete built-in key set for validation tests.

- [ ] **Step 4: Add complete built-in English and Simplified Chinese keys**

Cover navigation, scan states, Basic/Advanced, table headers, actions, confirmations, UAC, history, settings, About, license, errors, accessibility names, and Store warnings. A test must compare key sets and fail when either built-in pack is missing a key.

- [ ] **Step 5: Run localization and settings tests**

Run: `dotnet test tests/ViVeManager.Infrastructure.Tests`

Expected: PASS with identical built-in key sets and import limits enforced.

- [ ] **Step 6: Commit localization**

```powershell
git add src/ViVeManager.Core src/ViVeManager.Infrastructure src/ViVeManager.App/Localization tests/ViVeManager.Infrastructure.Tests
git commit -m "feat: add offline extensible localization"
```

### Task 11: WinUI shell, feature table, modes, history, and settings

**Files:**
- Create: `src/ViVeManager.App/App.xaml` and `App.xaml.cs`
- Create: `src/ViVeManager.App/MainWindow.xaml` and `MainWindow.xaml.cs`
- Create: `src/ViVeManager.App/ViewModels/ViewModelBase.cs`
- Create: `src/ViVeManager.App/ViewModels/AsyncCommand.cs`
- Create: `src/ViVeManager.App/ViewModels/MainViewModel.cs`
- Create: `src/ViVeManager.App/ViewModels/FeaturesViewModel.cs`
- Create: `src/ViVeManager.App/ViewModels/HistoryViewModel.cs`
- Create: `src/ViVeManager.App/ViewModels/SettingsViewModel.cs`
- Create: `src/ViVeManager.App/Views/FeaturesPage.xaml` and `.xaml.cs`
- Create: `src/ViVeManager.App/Views/HistoryPage.xaml` and `.xaml.cs`
- Create: `src/ViVeManager.App/Views/SettingsPage.xaml` and `.xaml.cs`
- Create: `src/ViVeManager.App/Views/AboutPage.xaml` and `.xaml.cs`
- Create: `src/ViVeManager.App/AppServices.cs`
- Create: `src/ViVeManager.Core/Features/FeatureListState.cs`
- Create: `src/ViVeManager.App/app.manifest`
- Test: `tests/ViVeManager.Core.Tests/FeatureFilteringTests.cs`
- Test support: `tests/ViVeManager.Core.Tests/TestSupport/TestFeatures.cs`

**Interfaces:**
- Consumes: all services from Tasks 3–10 through constructor injection in `AppServices`.
- Produces: NavigationView destinations Features, History, Settings, About.
- Produces: a visible Basic/Advanced toggle and keyboard-accessible commands.

- [ ] **Step 1: Write failing feature filtering/mode tests against a UI-independent view model helper**

```csharp
[TestMethod]
public void Filter_MatchesNumericIdAndBasicModeHidesAdvancedFields()
{
    var state = FeatureListState.Create([TestFeatures.Id(12345678), TestFeatures.Id(88)]);
    state.SearchText = "3456";
    CollectionAssert.AreEqual(new uint[] { 12345678 }, state.VisibleEntries.Select(x => x.FeatureId).ToArray());
    state.Mode = UserMode.Basic;
    Assert.IsFalse(state.ShowAdvancedFields);
    state.Mode = UserMode.Advanced;
    Assert.IsTrue(state.ShowAdvancedFields);
}
```

- [ ] **Step 2: Run the filtering tests**

Run: `dotnet test tests/ViVeManager.Core.Tests --filter FeatureFilteringTests`

Expected: FAIL because `FeatureListState` and `UserMode` do not exist.

- [ ] **Step 3: Implement the UI-independent list state and view models**

Expose observable properties for scan state, entries, search, selection, mode, advanced fields, store selection, priority, variant, payload, and operation busy state. Commands must disable while another operation is running and honor cancellation.

`TestFeatures.Id(uint)` creates a Runtime/User/Default configuration with zero variant and payload. Keep `FeatureListState` in Core so its filtering and mode behavior remains WinUI-independent.

- [ ] **Step 4: Implement the NavigationView shell and Features page**

Use a top title bar containing the Basic/Advanced segmented control. Use a virtualizing `ListView`/`ItemsRepeater` row template with columns Feature ID, Store, State, Priority, Type, Variant, Payload. Basic mode shows ID/Store/State and Enable/Disable/Reset; Advanced mode reveals priority/variant/payload and raw status details. Add manual numeric ID entry and multi-selection.

- [ ] **Step 5: Implement History, Settings, and About pages**

History shows timestamp, operation, IDs, outcome, build, architecture, and Undo when `CanUndo`. Settings contains language, import pack, theme, and confirmation toggles. About displays app/upstream licenses, source link, no-telemetry privacy text, current build, process architecture, and package version.

- [ ] **Step 6: Add accessibility and supported-OS behavior**

Set `AutomationProperties.Name` for icon-only controls, preserve keyboard focus, support high contrast, avoid color-only state, and show a noninteractive compatibility page below build 19041. Never auto-restart Windows.

Use an explicit non-elevated application manifest:

```xml
<requestedExecutionLevel level="asInvoker" uiAccess="false" />
```

- [ ] **Step 7: Build the WinUI app for x64**

Run: `dotnet build src/ViVeManager.App -c Debug -p:Platform=x64 -r win-x64`

Expected: exit 0 with 0 warnings and generated XAML sources.

- [ ] **Step 8: Run all non-destructive tests and commit UI**

Run: `dotnet test ViVeManager.slnx -p:Platform=x64`

Expected: all tests PASS.

```powershell
git add src/ViVeManager.App src/ViVeManager.Core tests
git commit -m "feat: build WinUI feature management experience"
```

### Task 12: Assets, MSIX packaging, and x64/ARM64 release builds

**Files:**
- Create: `eng/GenerateAssets.ps1`
- Create: `eng/Build-Packages.ps1`
- Create: `src/ViVeManager.App/Package.appxmanifest`
- Create: `src/ViVeManager.App/Properties/PublishProfiles/win-x64.pubxml`
- Create: `src/ViVeManager.App/Properties/PublishProfiles/win-arm64.pubxml`
- Create: generated `src/ViVeManager.App/Assets/*.png`
- Modify: `src/ViVeManager.App/ViVeManager.App.csproj`
- Modify: `src/ViVeManager.Broker/ViVeManager.Broker.csproj`

**Interfaces:**
- Produces: packaged framework-dependent x64 and ARM64 applications plus one MSIX Bundle.
- Produces: self-contained unpackaged x64 and ARM64 publish directories.

- [ ] **Step 1: Add a deterministic asset-generation script**

The script uses `System.Drawing` on Windows to generate StoreLogo 50×50, Square44x44Logo, Square150x150Logo, Wide310x150Logo, and SplashScreen 620×300 PNGs. Use background `#0F6CBD`, a centered white `V`, and no external font or image download. Fail when a generated file has unexpected dimensions.

- [ ] **Step 2: Run asset generation**

Run: `pwsh -NoProfile -File eng/GenerateAssets.ps1`

Expected: all required PNG files exist beneath `src/ViVeManager.App/Assets` and the script exits 0.

- [ ] **Step 3: Add the development package manifest**

Use identity `ViVeManager.Dev`, publisher `CN=ViVeManagerDevelopment`, minimum version `10.0.19041.0`, `uap10:RuntimeBehavior="packagedClassicApp"`, `uap10:TrustLevel="mediumIL"`, and restricted capabilities:

```xml
<Capabilities>
  <rescap:Capability Name="runFullTrust" />
  <rescap:Capability Name="allowElevation" />
</Capabilities>
```

Include the broker executable as package content. Keep release identity overridable through `StoreIdentityName` and `StorePublisher` MSBuild properties.

- [ ] **Step 4: Add exact release profiles and build script**

`Build-Packages.ps1` runs restore once, builds/tests x64, publishes framework-dependent packaged x64 and ARM64 applications, publishes self-contained unpackaged x64 and ARM64 applications, generates architecture packages, and invokes MSBuild bundle generation with `AppxBundlePlatforms="x64|ARM64"`. It fails if either architecture, either direct artifact, or the bundle is absent.

- [ ] **Step 5: Cross-build both architectures**

Run these direct-distribution publishes:

```powershell
dotnet publish src/ViVeManager.Broker -c Release -r win-x64 --self-contained true -p:Platform=x64
dotnet publish src/ViVeManager.Broker -c Release -r win-arm64 --self-contained true -p:Platform=ARM64
dotnet publish src/ViVeManager.App -c Release -r win-x64 --self-contained true -p:Platform=x64 -p:WindowsPackageType=None -p:WindowsAppSDKSelfContained=true -p:PublishSingleFile=true
dotnet publish src/ViVeManager.App -c Release -r win-arm64 --self-contained true -p:Platform=ARM64 -p:WindowsPackageType=None -p:WindowsAppSDKSelfContained=true -p:PublishSingleFile=true
```

Then build the framework-dependent Store packages with `WindowsPackageType=MSIX`, `WindowsAppSDKSelfContained=false`, and `AppxPackageSigningEnabled=false` for each platform. Expected: all commands exit 0; PE architecture inspection reports AMD64 for x64 and ARM64 for arm64 outputs; the direct directories contain the app and matching broker.

- [ ] **Step 6: Build the unsigned development MSIX Bundle**

Run: `pwsh -NoProfile -File eng/Build-Packages.ps1 -Unsigned`

Expected: an `.msixbundle` containing x64 and ARM64 application packages and no x86 package.

- [ ] **Step 7: Commit packaging**

```powershell
git add eng src/ViVeManager.App src/ViVeManager.Broker
git commit -m "build: package x64 and ARM64 releases"
```

### Task 13: Store documentation, CI, and final verification

**Files:**
- Create: `store/listing-en-US.md`
- Create: `store/listing-zh-CN.md`
- Create: `store/privacy.md`
- Create: `store/capability-justification.md`
- Create: `store/submission-checklist.md`
- Create: `.github/workflows/build.yml`
- Create: `eng/Verify.ps1`
- Create: `README.md`
- Modify: `docs/superpowers/specs/2026-07-20-vive-manager-design.md` only if implementation evidence requires a correction

**Interfaces:**
- Produces: reproducible verification and explicit publisher prerequisites.
- Produces: CI build matrix for x64 and ARM64 without destructive Feature Store writes.

- [ ] **Step 1: Write Store and privacy copy**

State that the app is an unofficial advanced system utility, changes experimental Windows Feature Store state, may require restart, performs no telemetry or unsolicited network request, stores history locally, and is not affiliated with Microsoft. Link the AGPL source and ViVe upstream. Explain `runFullTrust` for the desktop app and `allowElevation` solely for the one-shot mutation broker.

- [ ] **Step 2: Add CI without mutation tests**

The workflow restores with .NET 10.0.301, runs all ordinary tests on `windows-latest`, builds x64, cross-builds ARM64, runs `eng/GenerateAssets.ps1`, and uploads unsigned package artifacts. It must never set the opt-in mutation-test environment variable.

- [ ] **Step 3: Add the complete verification script**

`eng/Verify.ps1` runs formatting verification, license/header checks for upstream files, a source scan rejecting `HttpClient`, `WebClient`, and analytics packages, tests, x64 build, ARM64 cross-build, asset dimension checks, manifest schema checks, bundle architecture inspection, and WACK when `appcert.exe` is installed. It prints a final count of failures and exits nonzero when any step fails.

- [ ] **Step 4: Run fresh full verification**

Run: `pwsh -NoProfile -File eng/Verify.ps1`

Expected: 0 failed verification steps. If WACK is unavailable, output exactly `WACK: SKIPPED (appcert.exe not installed)` and continue; all other checks must pass.

- [ ] **Step 5: Inspect the final repository and history**

Run:

```powershell
git status --short
git log --oneline --decorate -15
rg -n -i "TO[D]O|TB[D]|FIXM[E]" src tests eng store README.md
```

Expected: clean status before the final commit, coherent task commits, and no placeholder markers in product files.

- [ ] **Step 6: Commit release documentation**

```powershell
git add README.md store .github/workflows/build.yml eng/Verify.ps1
git commit -m "docs: prepare Store submission and release verification"
```

- [ ] **Step 7: Re-run verification after the final commit**

Run: `pwsh -NoProfile -File eng/Verify.ps1; git status --short --branch`

Expected: verification exits 0 and Git reports a clean `main` or feature branch.

## External publication prerequisites

Implementation stops short of actions that require publisher-owned external state. The publisher must reserve the Store identity in Partner Center, replace the development identity through protected build properties, supply an approved privacy-policy URL, provide signing credentials for non-Store direct installers, request `allowElevation` approval with `store/capability-justification.md`, run certification on representative Windows 10/11 x64 and Windows-on-ARM devices, and submit the resulting `.msixupload`/`.msixbundle` through Partner Center.
