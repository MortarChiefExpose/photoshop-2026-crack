# Changelog

All notable changes to the repack. Version numbers track the Photoshop build, the
suffix tracks the repack revision.

## [2026.0.1-r2] — 2026-11-30

### Fixed
- `AdobeGCClient.exe` boot stub survived on the 2026.0.1 hotfix and re-armed the
  trial after ~40 minutes of idle
- Setup aborted on locales using a comma decimal separator (MSI property table was
  culture-dependent, now pre-baked)

### Changed
- Repack archive switched to `-m5` solid compression; store mode was pointless for
  a single payload
- Hash is published on the landing page only, not in commit messages, so the
  verification path stays in one place

### Removed
- Bundled "read me first" text file — the landing page does the job better

## [2026.0.1-r1] — 2026-11-23

### Added
- First public repack of 2026.0.1
- `docs/INSTALL.md`, `docs/FAQ.md`
- `ps-patch revert` for clean uninstall of the byte patch

### Fixed
- `amtlib.dll` guard was patched with a jump into unaligned padding on some
  revisions; now a fixed five-byte NOP sled
