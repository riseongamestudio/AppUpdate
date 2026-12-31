# Change log

## [2.1.3] - 2026-12-31

- The Editor immediate-update offer and installation layout follow Google's published flow, including its spacing and progress screen.

## [2.1.2] - 2026-12-28

- The Editor simulation picked on the settings page belongs to this project. Before, it changed every project on the computer.

## [2.1.1] - 2026-12-25

- The pack's own Play mode tests find the prompt of `com.riseon.platform` again. Nothing changes in a game.

## [2.1.0] - 2026-12-24

- On iOS the App Store page opens over the game, so closing it returns to the game at once.
- In the Editor, **Update** shows the build target's own screens. After Google Play's stand-in installed the update, Play mode ends and the simulation answers Latest.
- The prompt comes from `com.riseon.platform`, which replaces `com.riseon.core.platformkit`.

## [2.0.1] - 2026-12-24

- On Android the store page opens in Google Play itself. Phones with a second app store, such as Xiaomi's, asked the player which app to use.

## [2.0.0] - 2026-12-23

- **Breaking:** needs RiseOn.Bootstrap 9. What happens when the step fails is now chosen in the step's own settings on the Bootstrap page. The default is to continue.
- The prompt is the device's own dialog, through RiseOn.Core.PlatformKit.
- **Breaking:** **Sorting order** and `AppUpdatePrompt.SortingOrder` are removed. A custom view sets the order on its own Canvas or panel.
- **Breaking:** the Remote Config key needs RiseOn.RemoteConfig 6.

## [1.0.0] - 2026-12-23

- Checks Google Play and the App Store for a newer version, at startup or when the game asks.
- Prompts with a light or dark dialog, or with the game's own `AppUpdateView`.
- Players can update, wait a few days or skip the version, and a skipped version is not offered again at startup.
- Updates over the game on Android and opens the App Store page on iOS.
- A minimum version, from the settings page or a Remote Config key, makes the update required.
- The project decides what a failed check does, in the boot step's settings.
