# RiseOn.AppUpdate

Asks players to update the game. The package checks Google Play and the App Store for a newer version, shows a prompt at startup or when the game asks, and holds back versions below a minimum you set.

Package `com.riseon.appupdate`, namespace `RiseOn.AppUpdate`.

## Contents

- [Requirements](#requirements)
- [Installation](#installation)
- [Overview](#overview)
- [Quick start](#quick-start)
- [Components](#components)
- [Change log](#change-log)
- [License](#license)

## Requirements

| Dependency | Installation | Purpose |
|---|---|---|
| Unity 6000.7.0f1 or newer | Unity Hub | Editor and builds |
| [Odin Inspector](https://odininspector.com) 4.1 | By hand from the Asset Store, before this package | Editor controls; every RiseOn package requires it |
| `com.riseon.bootstrap` | Automatic, RiseOn registry | Boot step |
| `com.riseon.core` | Automatic, RiseOn registry | Results, settings page and CLI actions |
| `com.riseon.platform` | Automatic, RiseOn registry | The prompt, as the device's own dialog, and the store page |
| `com.cysharp.unitask` | Automatic, OpenUPM registry | Async API |
| `com.google.external-dependency-manager` | Automatic, OpenUPM registry | Adds Google Play's in-app update library to Android builds |
| `com.unity.nuget.newtonsoft-json` | Automatic, Unity registry | CLI action input |
| `com.unity.modules.androidjni`, `jsonserialize`, `unitywebrequest` | Automatic, built into Unity | Android bridge and App Store lookup |
| `com.riseon.remoteconfig` 6 | Optional; the settings page has an Install button | Sets the minimum version without a new build |

The `ODIN_INSPECTOR_4_1` scripting symbol must be defined.

## Installation

Install Odin Inspector first. Then add this to `Packages/manifest.json`. Keep the registries and packages the project already has.

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    { "name": "RiseOn", "url": "https://upm.riseongamestudio.com", "scopes": ["com.riseon"] },
    { "name": "OpenUPM", "url": "https://package.openupm.com", "scopes": ["com.google", "com.cysharp", "com.annulusgames"] }
  ],
  "dependencies": {
    "com.riseon.appupdate": "2.1.3"
  }
}
```
<!-- /riseon:self-install -->

Git: in Package Manager, choose **Add package from git URL** and enter `https://github.com/riseongamestudio/AppUpdate.git`. Keep the registries above: the dependencies come from them.

Local: set the dependency to a `file:` path, `"com.riseon.appupdate": "file:D:/path/to/AppUpdate"`. Keep the registries above: the dependencies come from them.

## Overview

| | Android | iOS |
|---|---|---|
| Where the check asks | Google Play, through its in-app update library | The App Store's public lookup, in the player's region first |
| What **Update** does | Google Play updates over the game and restarts it; if it cannot, the game's store page opens | The game's App Store page opens over the game |
| Store version number | Not told by Google Play | `AppUpdateInfo.StoreVersion` |
| How soon a release is seen | When Google Play offers it to that player, so a staged rollout is respected | Usually within a day; Apple's lookup lags behind the store |

`AppUpdateInfo.Status` is one of:

- `Latest`: nothing newer for this device.
- `Available`: a newer version exists; the player may stay on this one.
- `Required`: this version is below the minimum version, so the prompt only offers **Update**.

Raise the minimum version only after the new version reached every player in both stores. If Google Play offers a player no update yet, the package logs a warning and reports `Latest` with `IsSupported` false rather than locking that player out.

### Startup

The App Update boot step runs with RiseOn Bootstrap in every game that has the package. It checks, and prompts as **Prompt at boot** says. By default nothing about the check keeps a player out of the game; the project changes that in the step's own settings on the Bootstrap page.

| What happens | By default | To change it |
|---|---|---|
| No newer version | The game starts | |
| A newer version exists | The prompt with **Update**, **Later** and **Skip this version**. After Later it does not come back for 3 days, after Skip not before the store has a newer version | **Prompt at boot**, **Remind after days** |
| Below the minimum version | The prompt with **Update** only, again each time the player returns without updating | **Prompt at boot** set to Off, then read `AppUpdateSdk.Info`; or a custom view that returns `Later` or `Skip` |
| Offline, or the store does not answer in 10 seconds | The game starts | The step's **On failure** and **Time limit** |
| Below the minimum version while the store does not answer | The prompt with **Update** only | As above |
| The store cannot open after **Update** | The game starts | The step's **On failure** |
| The build does not come from the store, or the game is not on sale yet | The game starts | |
| The custom view throws | The error is logged and the device's dialog is shown | |

With a Remote Config key the step waits for the Remote Config step first. If Remote Config does not load, the settings page's minimum version is used.

## Quick start

Install the package, and the game asks for updates at startup. To change the prompt or set a minimum version, open **Project Settings > RiseOn > App Update** and choose **Create settings**.

A version label and an update button in a settings screen:

```csharp
using Cysharp.Threading.Tasks;
using RiseOn.AppUpdate;
using UnityEngine;
using UnityEngine.UI;

public sealed class VersionRow : MonoBehaviour {
    [SerializeField] private Text label;
    [SerializeField] private Button button;

    private void Awake() {
        label.text = AppUpdateSdk.CurrentVersion;
        button.onClick.AddListener(() => CheckAsync().Forget());
    }

    private async UniTaskVoid CheckAsync() {
        var check = await AppUpdateSdk.CheckAsync(destroyCancellationToken);
        if (!check.IsSuccess) {
            label.text = "Could not check for updates";
            Debug.LogWarning(check.Error);
        } else if (check.Value.Status is AppUpdateStatus.Latest) {
            label.text = AppUpdateSdk.CurrentVersion + " (latest version)";
        } else {
            await AppUpdateSdk.PromptAsync(check.Value, destroyCancellationToken);
        }
    }
}
```

In the Editor, **Editor simulation** on the settings page picks what the store answers, and **Update** shows what the build target's store does: Google Play's update screen, after which Play mode ends as the game would restart, or the App Store page. On Android, test with a build that Google Play installed, for example from an internal testing track: for other builds Google Play reports no update, or an error.

## Components

| Component | Purpose |
|---|---|
| `AppUpdateSdk.CheckAsync` | Asks the store and compares with the minimum version. The result is also kept in `AppUpdateSdk.Info`. |
| `AppUpdateSdk.PromptAsync` | Shows the prompt for a check and starts the update when the player agrees. |
| `AppUpdateSdk.ShouldPrompt` | False after the player chose Later or Skip this version. For a game that prompts on its own, with **Prompt at boot** set to Off. |
| `AppUpdateSdk.UpdateAsync` | Starts the update without a prompt. |
| `AppUpdateSdk.Texts` | The prompt's words, for a game in another language. |
| `AppUpdateSdk.Boot` | The boot step, for `await AppUpdateSdk.Boot.WhenReady(token)` or an order between steps. |
| `AppUpdateView` | Base class of a game's own prompt, in uGUI or UI Toolkit. Put it on a prefab's root and assign the prefab to **Custom View**. |

A custom prompt:

```csharp
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.AppUpdate;
using UnityEngine;
using UnityEngine.UI;

public sealed class MyUpdateView : AppUpdateView {
    [SerializeField] private Text title, message;
    [SerializeField] private Button update, later, skip;

    public override async UniTask<AppUpdateChoice> ShowAsync(AppUpdatePrompt prompt, CancellationToken token) {
        title.text   = prompt.Title;
        message.text = prompt.Message;
        later.gameObject.SetActive(!prompt.IsRequired);
        skip.gameObject.SetActive(!prompt.IsRequired);
        int pressed = await UniTask.WhenAny(update.OnClickAsync(token), later.OnClickAsync(token), skip.OnClickAsync(token));
        return pressed switch { 0 => AppUpdateChoice.Update, 1 => AppUpdateChoice.Later, _ => AppUpdateChoice.Skip };
    }
}
```

The package creates the prefab when it has to ask and destroys it when the method returns.

For the RiseOn CLI, `appupdate.settings.create` creates the settings, `core.settings.set` changes any field, `appupdate.settings.validate` checks them as a build does, and `appupdate.simulation.set` picks the Editor simulation.

## Change log

See [CHANGELOG.md](CHANGELOG.md).

## License

MIT; see [LICENSE.md](LICENSE.md).

The Editor update layout follows [Google's immediate-update example](https://developer.android.com/guide/playcore/in-app-updates). Its installation animation changes only the simulated result.
