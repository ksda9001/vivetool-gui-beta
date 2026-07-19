# Restricted capability justification

## runFullTrust

ViVe Manager is a C# WinUI 3 packaged desktop application. `runFullTrust` is
required for its desktop process model, local file persistence, named-pipe IPC,
and direct use of documented Win32 process APIs. The main UI runs at medium
integrity and does not request elevation on startup.

## allowElevation

Windows Feature Store writes require administrator rights. `allowElevation` is
used only when the user explicitly chooses Enable, Disable, Reset, Undo, or an
administrator fallback scan. The app starts an architecture-matched
`ViVeManager.Broker.exe` with the standard `runas` verb.

The broker:

- accepts only versioned Scan or Mutate commands;
- uses a random named pipe restricted to the initiating user and Administrators;
- limits messages to 1 MiB and mutations to 256 items;
- validates all IDs, stores, priorities, variants, payloads, and operation/state
  combinations again after elevation;
- verifies the initiating process and Windows session;
- processes one request and exits within two minutes;
- installs no service, driver, scheduled task, or autostart entry.

Keeping the primary UI at medium integrity and elevating a minimal one-shot
broker materially reduces the privileged attack surface.
