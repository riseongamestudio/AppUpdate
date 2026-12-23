using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace RiseOn.AppUpdate {
    public enum AppUpdateChoice { Update, Later, Skip }

    /// <summary>What an update prompt shows. <c>{0}</c> in the texts is already the product name.</summary>
    public readonly struct AppUpdatePrompt {
        public readonly AppUpdateInfo Info;
        public readonly string Title, Message, Update;
        /// <summary>The Later and Skip this version buttons; null when the update is required.</summary>
        public readonly string Later, Skip;
        /// <summary>The settings page's sorting order; use it on the view's Canvas or panel.</summary>
        public readonly int SortingOrder;

        public bool IsRequired => Info.Status is AppUpdateStatus.Required;

        private AppUpdatePrompt(AppUpdateInfo info, string title, string message, string update, string later, string skip, int sortingOrder) {
            Info = info; Title = title; Message = message; Update = update; Later = later; Skip = skip; SortingOrder = sortingOrder;
        }

        internal static AppUpdatePrompt For(AppUpdateInfo info, AppUpdateTexts texts, int sortingOrder) {
            var required = info.Status is AppUpdateStatus.Required;
            return new(info, Fill(required ? texts.requiredTitle : texts.title), Fill(required ? texts.requiredMessage : texts.message), Fill(texts.update), required ? null : Fill(texts.later), required ? null : Fill(texts.skip), sortingOrder);

            static string Fill(string text) => (text ?? "").Replace("{0}", Application.productName);
        }
    }

    /// <summary>
    /// Base class of a game's own update prompt, in uGUI or UI Toolkit. Put it on a prefab's root and select the prefab in Project Settings > RiseOn > App Update.<br/>
    /// The pack creates the prefab when it has to ask and destroys it when the method returns.
    /// </summary>
    public abstract class AppUpdateView : MonoBehaviour {
        /// <summary>Update starts the update. Later and Skip close the prompt; for a required update they let the player in anyway.</summary>
        public abstract UniTask<AppUpdateChoice> ShowAsync(AppUpdatePrompt prompt, CancellationToken token);
    }
}