using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.AppUpdate {
    /// <summary>Shows the project's own view, or the pack's UI Toolkit dialog, which needs no EventSystem.</summary>
    internal sealed class AppUpdateDialog : MonoBehaviour {
        internal const string UpdateName = "appupdate-update", LaterName = "appupdate-later", SkipName = "appupdate-skip";

        private readonly UniTaskCompletionSource<AppUpdateChoice> choice = new();
        private PanelSettings panel;

        internal static async UniTask<AppUpdateChoice> AskAsync(AppUpdatePrompt prompt, CancellationToken token) {
            var custom = AppUpdateSettings.Current.customView;
            if (custom != null) {
                AppUpdateView view = null;
                try {
                    view = Instantiate(custom);
                    DontDestroyOnLoad(view.gameObject);
                    return await view.ShowAsync(prompt, token);
                } catch (Exception error) when (error is not OperationCanceledException || !token.IsCancellationRequested) {
                    // The player still has to be able to answer.
                    Debug.LogException(error);
                    Debug.LogError($"{nameof(AppUpdateSdk)}: the custom update view failed, so the pack's dialog is shown.");
                } finally {
                    if (view != null) Destroy(view.gameObject);
                }
            }

            var dialog = new GameObject("RiseOn App Update", typeof(UIDocument)).AddComponent<AppUpdateDialog>();
            try {
                DontDestroyOnLoad(dialog.gameObject);
                dialog.Build(prompt);
                return await dialog.choice.Task.AttachExternalCancellation(token);
            } finally {
                if (dialog != null) Destroy(dialog.gameObject);
            }
        }

        private void Build(AppUpdatePrompt prompt) {
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet     = Load<ThemeStyleSheet>("RiseOnAppUpdateTheme");
            panel.sortingOrder        = prompt.SortingOrder;
            panel.scaleMode           = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(960, 600);
            panel.screenMatchMode     = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match               = 0.5f;

            var document = GetComponent<UIDocument>();
            document.panelSettings = panel;
            var root = document.rootVisualElement;
            root.EnableInClassList("riseon-appupdate-dark", AppUpdatePlatform.Installed.IsDark);
            root.styleSheets.Add(Load<StyleSheet>("RiseOnAppUpdate"));

            var overlay = Element("riseon-appupdate-overlay");
            var card    = Element("riseon-appupdate-card");
            var buttons = Element("riseon-appupdate-buttons");
            var scroll  = new ScrollView();
            scroll.Add(new Label(prompt.Message) { name = "appupdate-message" });
            card.Add(new Label(prompt.Title) { name = "appupdate-title" });
            card.Add(scroll);
            AddButton(buttons, LaterName, prompt.Later, AppUpdateChoice.Later);
            AddButton(buttons, UpdateName, prompt.Update, AppUpdateChoice.Update);
            card.Add(buttons);
            AddButton(card, SkipName, prompt.Skip, AppUpdateChoice.Skip);
            overlay.Add(card);
            root.Add(overlay);

            void AddButton(VisualElement parent, string id, string text, AppUpdateChoice answer) {
                if (text != null) parent.Add(new Button(() => choice.TrySetResult(answer)) { name = id, text = text });
            }

            static T Load<T>(string name) where T : UnityEngine.Object {
                var asset = Resources.Load<T>(name);
                return asset ? asset : throw new InvalidOperationException($"{name} is missing from the App Update package. Reinstall it.");
            }

            static VisualElement Element(string style) {
                var element = new VisualElement();
                element.AddToClassList(style);
                return element;
            }
        }

        private void OnDestroy() {
            // A game that destroys the dialog, for example with every object of a scene, has not answered for the player.
            choice.TrySetCanceled();
            if (panel != null) Destroy(panel);
        }
    }
}