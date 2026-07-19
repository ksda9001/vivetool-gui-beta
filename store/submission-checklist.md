# Microsoft Store submission checklist

## Publisher-owned prerequisites

- Reserve the final product identity in Partner Center.
- Associate the WinUI project with that identity and replace the development
  name and publisher in `Package.appxmanifest` during a protected release build.
- Publish `privacy.md` at a stable HTTPS URL and enter it in Partner Center.
- Publish the complete corresponding source under AGPL-3.0-only and add its URL
  to the Store listing before distribution.
- Request approval for `allowElevation` using `capability-justification.md`.
- Supply Store artwork/screenshots and age-rating answers.
- Run WACK on the final signed/Store-associated package.
- Test feature scan, UAC cancel, one write, history, and undo on representative
  Windows 10 and Windows 11 x64 devices.
- Test launch, scan, UAC cancel, and a VM-only write on Windows on ARM64.
- Upload the final x64/ARM64 bundle through Partner Center and resolve any
  certification feedback before publishing.

## Release checks

- `pwsh -NoProfile -File eng/Verify.ps1` reports zero failures.
- Bundle manifest contains x64 and arm64 packages and no x86 package.
- Package identity, publisher, version, privacy URL, and source URL match the
  Partner Center reservation.
- No signing certificate or Partner Center credential is committed to source.
