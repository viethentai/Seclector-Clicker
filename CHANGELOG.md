# Changelog

## [1.2.0] - 2026-12-26

### Added
- Track audio playback in TikTok photo posts so the playback timeline can follow the post's music.
- Synchronize the application's pause state with media playback and pause automatic selector clicks, keyword-triggered clicks, and manual click actions while playback is paused.

### Fixed
- Keep the currently tracked media element selected while it is paused, preventing the progress display from switching to another media element.
- Improve selection priority for active audio media used by photo posts.

### Release packaging
- Publish both the offline Windows installer and the portable Windows x64 ZIP on GitHub Releases.
