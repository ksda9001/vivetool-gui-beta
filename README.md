# ViVe Manager

English | [简体中文](README.zh-CN.md)

ViVe Manager is an offline WinUI 3 desktop interface for the Windows Feature
Store APIs implemented by [ViVe](https://github.com/thebookisclosed/ViVe).
It scans entries already present on the local PC, supports numeric feature IDs,
and records enable, disable, reset, and undo attempts in an append-only local
history.


## First use — inspect without changing Windows

1. Use a matching x64 or ARM64 build on a supported Windows version; check the package origin and signing. If building locally, follow the Build section; an unsigned package is not a Store release.
2. Open the Features page in Basic mode and select **Scan**. Review the returned feature IDs, Runtime/Boot store and configuration state. Search or filter the list by a known ID relevant to your exact Windows build. A missing ID does not imply that a feature is disabled.
3. Use History to check recorded operations. Leave Enable/Disable/Reset untouched for the initial inspection; these are writes, not queries.
4. For a deliberate change, use an authorized disposable VM or tested backup, confirm the chosen ID/state/priority, and check the resulting local state. Windows may require a restart and the app does not restart it for you.

**Troubleshooting:** a failed or empty scan may reflect permissions, build support or the local store, not absence of every Windows feature. Do not use random feature IDs found online as a test case.

## At a glance

- **Audience:** Windows users and maintainers evaluating local Feature Store configuration.
- **Platform:** native Windows desktop application; x64 and ARM64 only.
- **Read/write separation:** review current local settings first; changing flags may destabilize Windows. Use a disposable VM and backup when possible.
- **Build:** the pinned SDK and package tooling are described below. Unsigned test packages are not proof of Store availability.

## Product scope

- Windows 10 version 2004, build 19041, or later.
- Native x64 and ARM64 releases only. There is no 32-bit x86 or ARM32 build.
- Basic and Advanced modes are switched by visible buttons in the top bar.
- Runtime and Boot Feature Store scanning is local and offline.
- Basic mode uses User priority and safe zero variant/payload defaults.
- Advanced mode exposes store, priority, variant, payload, and batch controls.
- Writes run through a one-request elevated broker; the WinUI process remains
  at normal integrity.
- English and Simplified Chinese are built in. Additional local JSON language
  packs can be imported after validation.

The local scan is not a dictionary of every feature compiled into Windows. It
lists configurations exposed by the current machine's Runtime and Boot Feature
Stores. IDs are build-specific, and this project intentionally has no remote
catalog or feature descriptions.

## Safety

Changing experimental Windows features can cause instability or prevent normal
startup. Use a tested backup and a disposable VM when possible. Some changes
require a Windows restart. The application never restarts Windows automatically.

## Build

Requirements are Windows, .NET SDK 10.0.301, and a Windows 10/11 SDK containing
`makeappx.exe`.

```powershell
dotnet restore ViVeManager.slnx
dotnet test ViVeManager.slnx
dotnet build src/ViVeManager.App -c Release -p:Platform=x64 -r win-x64
dotnet build src/ViVeManager.App -c Release -p:Platform=ARM64 -r win-arm64
pwsh -NoProfile -File eng/Build-Packages.ps1 -Unsigned
```

Generated artifacts are placed under `artifacts/`:

- `direct/x64` and `direct/arm64`: self-contained direct distributions.
- `store/*.msix`: unsigned architecture packages.
- `store/*x64_arm64.msixbundle`: unsigned Microsoft Store bundle.

Use `eng/Verify.ps1` for the complete reproducible verification. From an
elevated PowerShell session, add `-RequireWack` to require a Windows App
Certification Kit report; `-WackPackagePath` can target the final signed or
Store-associated bundle.

## Microsoft Store

The manifest declares `runFullTrust` for the WinUI desktop application and
`allowElevation` only for the short-lived broker. `allowElevation` is a
restricted capability and requires separate Microsoft approval. Partner Center
identity, publisher name, privacy URL, capability approval, certification, and
submission are publisher-owned external steps described in
`store/submission-checklist.md`.

## Privacy and maintenance

ViVe Manager has no telemetry, backend, remote catalog, automatic updater, or
unsolicited network requests. History, settings, and imported language packs
stay in local application data. Because feature data comes from the installed
Windows Feature Stores, no server-side ID list needs ongoing maintenance.

## License

Original ViVe Manager code is licensed under AGPL-3.0-only. Integrated ViVe
source retains its GPL-3.0-or-later notices. See `LICENSE` and
`THIRD_PARTY_NOTICES.md`.
