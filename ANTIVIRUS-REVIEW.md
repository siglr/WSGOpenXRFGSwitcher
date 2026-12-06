# v0.1.9 official preview — December 6, 2026

Microsoft Defender custom scans of the exact package directory and ZIP completed with exit 0 and no threats. Antivirus and real-time protection enabled; engine 1.1.26100.4, signatures 1.463.635.0.

ZIP SHA-256: aead6ebf6d55902ea265d868e5a73d2ea99aa2d8a143a8bd86f87d23f7dee240

Release signature, archive hash and all 18 managed files verified. No claim of Authenticode publisher signing.

# v0.1.8 official preview — December 6, 2026

Microsoft Defender custom scans of the exact signed package directory and ZIP completed with exit 0 and no threats. Antivirus and real-time protection were enabled; engine 1.1.26100.4, signatures 1.463.635.0. No security settings changed.

ZIP SHA-256: 80186a61c74ad21764ca38acc2be22e5eccef241c43732424d6c214360412eaf

Verified release signature, archive hash and all 18 managed files. Package metadata is RSA-signed; no claim of Authenticode publisher signing.

# v0.1.6 direct discovery candidate (superseding initial candidate)

Exact candidate package and ZIP passed Defender custom scans, exit 0, no threats. Engine 1.1.26100.4; signatures 1.463.622.0; AV and real-time protection enabled.

SHA256: cb3d0bb1355e0a2d474ac23bb8067f7f2a9bb93a5d8e624ab22b733e524e216f

All 18 managed files, archive hash and release signature verified. Native upstream binaries were not executed.

# v0.1.6 candidate — December 6, 2026

Microsoft Defender custom scans of the candidate package directory and exact
ZIP completed with exit 0 and no threats. Engine 1.1.26100.4; signatures
1.463.622.0. Antivirus and real-time protection remained enabled.

ZIP SHA-256:
e79cc95ca6a9ea46a7ca545a512093cacd4da8aa32639c74335bf3f46088abb0

All 18 managed files, release signature and archive hash verified. No claim
of physical headset testing or Authenticode publisher signing.

# v0.1.4 — October 27, 2026

The release folder and ZIP passed Microsoft Defender custom scans (exit 0,
no threats). Engine 1.1.26090.9; signatures 1.461.226.0. Antivirus and real-time
protection remained enabled. No security settings changed or samples uploaded.

ZIP SHA-256:
`0c010fd793e09f4e752eab600dda9871a33d168644ada451ed009f7a1e18057b`

All 18 managed files and signed package metadata verified. WSG's automatic
update channel remains enabled. djules 0.2.14.3 downloads are pinned to the
official ZIP and its complete x64/x86 inventory. Native cache verification uses
the reviewed hashes for each architecture; no upstream binary was executed.
The upstream tray, x64 layer and Vulkan DLL are publisher-signed. Its x86 DLL
is unsigned and verified by the reviewed package hash. WSG itself remains
without Authenticode publisher signing; local scans do not guarantee clearance
by other antivirus products or SmartScreen.

# v0.1.3 — October 25, 2026

The release folder and ZIP passed Microsoft Defender custom scans (exit 0,
no threats). Engine 1.1.26090.9; signatures 1.461.204.0. Antivirus and real-time
protection remained enabled. No security settings changed or samples uploaded.

ZIP SHA-256:
`b940b0438bc0a62a2e04c3c0ce5366e8e3dd43cc3ea1e716e46436e60a9090aa`

All 18 managed files and signed package metadata verified. The automatic update
channel remains enabled. The new provider uses verified upstream ZIPs, an exact
inventory and the existing graceful tray protocol. Its settings action uses the
documented settings-only mode. Upstream binaries were never executed during
validation. WSG remains without Authenticode publisher signing; a clean local
scan cannot guarantee the absence of other antivirus or SmartScreen warnings.

# v0.1.2 — October 20, 2026

The release folder and ZIP passed Microsoft Defender custom scans (exit 0,
no threats). Engine 1.1.26090.9; signatures 1.461.115.0. Antivirus and real-time
protection remained enabled. No security settings changed or samples uploaded.

ZIP SHA-256:
`5c29679e86b0cc4bb2e0ca8e2e8dd0272a662a8a190df552664b72d160fa20b0`

This build changes settings layout only. Overlay controls remain independent of
Hybrid, and the existing signed update identity and provider adapters are retained.
All 18 managed file hashes and signed package metadata verified. The packaged
app-update channel remains enabled.

# v0.1.1 — October 20, 2026

The final release folder and ZIP passed Microsoft Defender custom scans (exit 0,
no threats). Engine 1.1.26090.9; signatures 1.461.115.0. Antivirus and real-time
protection were enabled. No security settings changed or external samples uploaded.

ZIP SHA-256:
`00f121631aad8d673d8a69e1ce39bbbbbe924c57e5fd09f13332df5aa101ab6d`

All 18 managed file hashes, package signatures and the provider-catalog signature
verified. The packaged app-update flag is enabled. Independent provider updates
are signed metadata only; they cannot install providers or change registrations
by themselves. Hidden/busy deferral, offline use and invalid metadata were tested.
The new djules tray/layer binaries were inspected unchanged and have valid upstream
publisher signatures. They were not executed. WSG itself remains without
Authenticode signing; the earlier trust limitations still apply.

# Antivirus review — v0.1.0 public preview

The final release directory and ZIP passed Microsoft Defender custom scans on
October 19, 2026: exit 0, no threats. Engine 1.1.26090.9; signatures 1.461.106.0.
Antivirus and real-time protection were enabled. No security settings were changed
and no samples were uploaded to an external scanning service.

ZIP SHA-256:
`2e1de1c5ab51c6ae1663f6d6d5a8f97311394a40397a2407fb0ffcfd28bd0aa3`

The signed release metadata, archive and all 18 managed files verified. The
packaged automatic-update flag was confirmed enabled and its release metadata
accepted by the packaged verification code. Ordinary source builds disable updates.

## Code and distribution review

- Ordinary framework-dependent .NET 10 files; no packing, obfuscation, runtime
  self-extraction, downloaded scripts or WSG game-process injection.
- Official provider downloads checked against a signed catalog and exact hashes;
  safe archive extraction. VectorXR also requires the expected publisher signature.
- Explicit process paths and working directories. OFXR receives graceful close
  requests. Installation identity uses reviewed file inventories, not folder names.
- Process/module inspection protects active games from provider changes. Background
  discovery stops when minimized or in the tray; reopening refreshes state.
- The narrowly scoped elevated helper validates VectorXR registrations and signed
  libraries. It accepts no arbitrary registry paths or executable commands.
- Fixed HTTPS update URLs, signed metadata/inventories, verified package hashes,
  staged updates and recovery. Games and pending provider operations defer restart.
- No antivirus exclusions, protection disabling, services or scheduled tasks.
- Standard dialog centering uses a bounded UI-thread callback, with no hooks.

WSG binaries are not Authenticode-signed. RSA package signatures provide update
integrity, not Windows publisher reputation. Trusted publisher signing remains
future work. A clean local scan cannot guarantee that no antivirus or SmartScreen
warning will occur. This is not a multi-vendor clearance or complete behavioral
analysis. Provider binaries are separate upstream products.

[Microsoft SmartScreen guidance](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/smartscreen-reputation)
