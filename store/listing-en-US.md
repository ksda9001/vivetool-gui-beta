# ViVe Manager

Manage locally configured Windows Feature Store entries with a focused WinUI 3
interface powered by ViVe.

ViVe Manager scans this PC only. It lists numeric IDs and their current local
state without downloading a remote catalog or feature descriptions. Basic mode
offers common enable, disable, and reset actions with safe defaults. Advanced
mode adds store, priority, variant, payload, and batch controls.

Every write requests administrator approval through a short-lived helper and is
recorded locally with its before/after state. Supported records can be undone by
creating a new reverse operation. The main application itself does not run as
administrator.

Highlights:

- Local Runtime and Boot Feature Store scan
- Basic and Advanced modes
- Numeric ID entry and batch selection
- Enable, disable, reset, history, and undo
- English and Simplified Chinese
- No telemetry, backend, remote catalog, or automatic updater
- Native x64 and ARM64 packages

This is an unofficial advanced system utility and is not affiliated with
Microsoft. Experimental feature changes can make Windows unstable and may
require a restart. ViVe Manager never restarts Windows automatically.

Open source: AGPL-3.0-only for ViVe Manager, with GPL-3.0-or-later ViVe
components. Corresponding source is supplied with each release and through the
publisher's Store-linked source repository.
