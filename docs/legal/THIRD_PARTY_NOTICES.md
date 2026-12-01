# Third-party components

Nepply uses the following unmodified NuGet and SDK components. Upstream repositories contain corresponding source and license information. This inventory is taken from the resolved packages for this build.

| Component | Version | Package license / source |
|---|---|---|
| Hardcodet.NotifyIcon.Wpf | 2.0.1 | MIT — https://github.com/hardcodet/wpf-notifyicon |
| .NET runtime / Windows Desktop runtime / NativeAOT ILCompiler | 10.0.15 | MIT — https://github.com/dotnet/runtime and https://github.com/dotnet/wpf |
| Microsoft Windows SDK .NET Projections (`Microsoft.Windows.SDK.NET.Ref`) | 10.0.19041.57 | Microsoft Windows SDK license terms — https://github.com/microsoft/CsWinRT |

Hardware telemetry runs 100% in user mode through official Windows APIs (`dxcore.dll`, `pdh.dll`, `powrprof.dll`, `iphlpapi.dll`, `kernel32.dll`) and isolated `System32` graphics runtime queries (`atiadlxx.dll` / `nvml.dll`). `LibreHardwareMonitorLib` and all transitive MPL-2.0 / kernel-driver packages (`PawnIO`, `WinRing0`, `HidSharp`, `RAMSPDToolkit-NDD`, `DiskInfoToolkit`, `BlackSharp.Core`, `Mono.Posix.NETStandard`) are not used or shipped. Keep upstream notices/licenses with any redistributed build; this inventory is not a substitute for those license texts.

## Reproducible notice collection

Run `scripts/Collect-ThirdPartyNotices.ps1` after restore/publish. It selects runtime/native assets from the resolved Windows x64 target, adds the pinned Core/Desktop runtime packs, copies available package license/notice texts, and writes `licenses/inventory.json`. The inventory contains exact package versions and source commit links where supplied by the package. It does not expose local cache paths.

The inventory also retains package-declared license/project URLs and copyright, the restore graph's package SHA-512, and computed SHA-256/size for each resolved Windows runtime/native asset. The graph's package hash is recorded, not a fresh verification of the nupkg archive. Asset-level hashing does not cover the SDK runtime packs; their entries explicitly say so. Hashes identify files for review, not license permission or executable trust.

Package-declared `license type="file"` paths are also collected, including nested files, after checking that the path stays inside the package directory. Missing declared files fail collection. `NoticeEvidence` records SHA-256 and byte size of each collected notice so the packaged texts can be checked independently; it does not establish that the upstream notice is legally sufficient.

`scripts/Test-ExcludedPackages.ps1` continues to fail collection and payload verification if `Mono.Posix.NETStandard` or its native helpers ever reappear in the restore graph or payload. `-RequireComplete` rejects missing license texts. This check is technical evidence, not legal approval.
