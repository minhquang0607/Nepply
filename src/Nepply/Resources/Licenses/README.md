# Provenance

- `Windows-SDK-License.rtf` and `Windows-SDK-PROVENANCE.md`: license terms and provenance for the two `net8.0` projection DLLs supplied by `Microsoft.Windows.SDK.NET.Ref 10.0.19041.57` (verified by SHA-256 in `scripts/Collect-ThirdPartyNotices.ps1`).

These texts do not license Nepply itself. Package-specific notices remain separate. `LibreHardwareMonitorLib`, `Mono.Posix.NETStandard`, and their transitive dependencies are no longer used or shipped, so their former notice and provenance files (`MPL-2.0.txt`, `DotNet-MIT.txt`) were removed (see `docs/legal/THIRD_PARTY_NOTICES.md`). Do not edit upstream license texts or substitute the Nepply version for dependency versions.
