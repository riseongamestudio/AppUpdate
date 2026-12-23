# Change log

## [1.0.0] - 2026-12-23

- Checks Google Play and the App Store for a newer version, at startup or when the game asks.
- Prompts with a light or dark dialog, or with the game's own `AppUpdateView`.
- Players can update, wait a few days or skip the version, and a skipped version is not offered again at startup.
- Updates over the game on Android and opens the App Store page on iOS.
- A minimum version, from the settings page or a Remote Config key, makes the update required.
- The project decides what a failed check does, in the boot step's settings.
