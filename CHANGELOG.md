# Changelog

All notable changes to this project are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

### Changed
- Runtime updated from .NET 8 to .NET 10 LTS (supported until November 2028). No behavior change; OS requirements are unchanged.

### Fixed
- Settings and About windows now size to their content, so nothing is cut off when a warning appears or Windows text size is increased. On small screens the content scrolls while the Save / View on GitHub button stays visible.
- "Open Logs Folder" wraps to the next line instead of running off the right edge at larger text sizes
- Long audio device names end in an ellipsis and show the full name in a tooltip
- Saving Settings while the configured audio device is disconnected (e.g., the TV is off) no longer erases it
- Refreshing the device list, or plugging in or removing a device, no longer triggers a false "unsaved changes" prompt

### Pending
- TODO: capture Settings window and tray menu screenshots for the README

## [1.1.0] - 2026-07-07

### Added
- Automatic update check: the app checks GitHub daily for a new release and shows a toast notification plus an "Update available" tray menu item that opens the download page. Can be disabled in Settings.

## [1.0.1] - 2026-07-06

### Fixed
- Verbose-logging 48-hour auto-disable timer no longer resets when re-saving settings
- Stale "launch on startup" registry entries pointing at a missing executable are cleaned up automatically
- Released binaries are now stamped with the git tag version
- Per-Monitor V2 DPI awareness — crisp rendering on mixed-DPI multi-monitor setups
- Settings window enlarged so the "Open Logs Folder" and "Save" buttons are no longer clipped

### Added
- CI build and test on every push and pull request
- Prompt before closing the Settings window with unsaved changes
- Launching a second instance opens the Settings window of the running instance
- The "Test" button restores the previous audio device after the dialog closes

## [1.0.0] - 2026-06

### Added
- Initial release: automatic audio device switching on Steam Big Picture Mode detection
