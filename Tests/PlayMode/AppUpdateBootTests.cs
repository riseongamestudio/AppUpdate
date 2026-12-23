using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Bootstrap;
using RiseOn.Bootstrap.Testing;
using RiseOn.Core;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace RiseOn.AppUpdate.Tests.PlayMode {
    internal sealed class AppUpdateBootTests {
        private readonly StorePlatform store = new();
        private IAppUpdatePlatform kept;
        private AppUpdateSettings settings;
        private string postponed, skipped;

        [SetUp]
        public void SetUp() {
            kept      = AppUpdatePlatform.Installed;
            postponed = PlayerPrefs.GetString(AppUpdateSdk.PostponedKey);
            skipped   = PlayerPrefs.GetString(AppUpdateSdk.SkippedKey);
            PlayerPrefs.DeleteKey(AppUpdateSdk.PostponedKey);
            PlayerPrefs.DeleteKey(AppUpdateSdk.SkippedKey);
            store.updates = 0;
            store.results = Array.Empty<Result<AppUpdateCode>>();
            AppUpdatePlatform.Install(store);
            AppUpdateSettings.Current = settings = ScriptableObject.CreateInstance<AppUpdateSettings>();
        }

        [TearDown]
        public void TearDown() {
            AppUpdatePlatform.Install(kept);
            AppUpdateSettings.Current = null;
            UnityEngine.Object.Destroy(settings);
            foreach (var view in UnityEngine.Object.FindObjectsByType<TestView>(FindObjectsInactive.Include)) UnityEngine.Object.Destroy(view.gameObject);
            Restore(AppUpdateSdk.PostponedKey, postponed);
            Restore(AppUpdateSdk.SkippedKey, skipped);

            static void Restore(string key, string value) {
                if (value.Length > 0) PlayerPrefs.SetString(key, value);
                else PlayerPrefs.DeleteKey(key);
            }
        }

        [UnityTest]
        public IEnumerator LatestShowsNothing() {
            store.answer = StoreCheck.Found(StoreState.NoUpdate);
            using var boot = Start();
            yield return Until(boot, () => Step(boot).State is BootState.Finished);
            Assert.That(Step(boot).Result.Outcome, Is.EqualTo(BootOutcome.Succeeded));
            Assert.That(AppUpdateSdk.Info.Status, Is.EqualTo(AppUpdateStatus.Latest));
        }

        [UnityTest]
        public IEnumerator LaterInTheDefaultDialogLetsThePlayerInAndIsRemembered() {
            store.answer = StoreCheck.Found(StoreState.Update, "9.0");
            using var boot = Start();
            yield return Until(boot, () => Dialog() != null);
            Press(Dialog().rootVisualElement.Q<Button>(AppUpdateDialog.LaterName));
            yield return Until(boot, () => Step(boot).State is BootState.Finished);
            Assert.That(Step(boot).Result.Outcome, Is.EqualTo(BootOutcome.Succeeded));
            Assert.That(store.updates, Is.Zero);
            Assert.That(AppUpdateSdk.IsPostponed(3, DateTime.UtcNow));
            yield return null;
            Assert.That(Dialog() == null, "the dialog is gone");
        }

        [UnityTest]
        public IEnumerator SkipLetsThePlayerInAndUpdatingForgetsIt() {
            store.answer = StoreCheck.Found(StoreState.Update, release: "42");
            using var boot = Start();
            yield return Until(boot, () => Dialog() != null);
            Press(Dialog().rootVisualElement.Q<Button>(AppUpdateDialog.SkipName));
            yield return Until(boot, () => Step(boot).State is BootState.Finished);
            Assert.That(Step(boot).Result.Outcome, Is.EqualTo(BootOutcome.Succeeded));
            Assert.That(store.updates, Is.Zero);
            Assert.That(AppUpdateSdk.IsSkipped(AppUpdateSdk.Info));
            Assert.That(AppUpdateSdk.IsPostponed(3, DateTime.UtcNow), Is.False);

            var update = AppUpdateSdk.UpdateAsync().AsTask();
            yield return Wait(() => update.IsCompleted);
            Assert.That(AppUpdateSdk.IsSkipped(AppUpdateSdk.Info), Is.False);
        }

        [UnityTest]
        public IEnumerator RequiredComesBackUntilThePlayerUpdates() {
            settings.minimumVersion = "99999.0";
            store.answer  = StoreCheck.Found(StoreState.Update, "99999.0");
            store.results = new[] { Result<AppUpdateCode>.Success(AppUpdateCode.Canceled), Failure() };
            using var boot = Start();
            yield return Until(boot, () => Dialog() != null);
            Assert.That(Dialog().rootVisualElement.Q<Button>(AppUpdateDialog.LaterName), Is.Null);
            Assert.That(Dialog().rootVisualElement.Q<Button>(AppUpdateDialog.SkipName), Is.Null);
            Press(Dialog().rootVisualElement.Q<Button>(AppUpdateDialog.UpdateName));
            yield return Until(boot, () => store.updates == 1);
            yield return null;
            yield return Until(boot, () => Dialog() != null);
            Assert.That(Step(boot).State, Is.Not.EqualTo(BootState.Finished));

            // The store cannot open: the step fails, and the settings decide what follows.
            LogAssert.Expect(LogType.Error, new Regex("no store"));
            Press(Dialog().rootVisualElement.Q<Button>(AppUpdateDialog.UpdateName));
            yield return Until(boot, () => Step(boot).Result != null);
            Assert.That(Step(boot).Result.Outcome, Is.EqualTo(BootOutcome.Degraded), "the default lets the player in");
            yield return Until(boot, () => boot.Snapshot.State is BootRunState.Completed);
        }

        [UnityTest]
        public IEnumerator CustomViewMayLetThePlayerInToARequiredUpdate() {
            settings.minimumVersion = "99999.0";
            settings.customView = TestView.Create(prompt => prompt.IsRequired ? AppUpdateChoice.Later : AppUpdateChoice.Update);
            store.answer = StoreCheck.Failed("offline");
            using var boot = Start();
            yield return Until(boot, () => Step(boot).State is BootState.Finished);
            Assert.That(Step(boot).Result.Outcome, Is.EqualTo(BootOutcome.Degraded));
        }

        [UnityTest]
        public IEnumerator BrokenCustomViewFallsBackToTheDialog() {
            settings.customView = TestView.Create(_ => throw new InvalidOperationException("broken view"));
            store.answer = StoreCheck.Found(StoreState.Update);
            LogAssert.Expect(LogType.Exception, new Regex("broken view"));
            LogAssert.Expect(LogType.Error, new Regex("custom update view failed"));
            using var boot = Start();
            yield return Until(boot, () => Dialog() != null);
            Press(Dialog().rootVisualElement.Q<Button>(AppUpdateDialog.UpdateName));
            yield return Until(boot, () => Step(boot).State is BootState.Finished);
            Assert.That(store.updates, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator OfflineLetsThePlayerInByDefault() {
            LogAssert.Expect(LogType.Error, new Regex("offline"));
            store.answer = StoreCheck.Failed("offline");
            using var boot = Start();
            yield return Until(boot, () => boot.Snapshot.State is BootRunState.Completed);
            Assert.That(Step(boot).Result.Outcome, Is.EqualTo(BootOutcome.Degraded));
        }

        [UnityTest]
        public IEnumerator OfflineAsksWhenTheProjectWantsIt() {
            LogAssert.Expect(LogType.Error, new Regex("offline"));
            store.answer = StoreCheck.Failed("offline");
            var window = new Window();
            var step   = new AppUpdateBootStep();
            var asks   = step.CreateDefaults();
            asks.OnFailure = BootFailureMode.AskPlayer;
            using var boot = new BootHarness(window, new[] { asks }, step);
            boot.Start();
            yield return Until(boot, () => window.request != null);
            Assert.That(window.request.Choices.Select(choice => choice.Action), Is.EqualTo(new[] { BootAction.Retry, BootAction.Continue }));
            Assert.That(window.request.Failure.Code, Is.EqualTo(nameof(AppUpdateCode.StoreUnavailable)));
            store.answer = StoreCheck.Found(StoreState.NoUpdate);
            window.answer.TrySetResult(BootAction.Retry);
            yield return Until(boot, () => boot.Snapshot.State is BootRunState.Completed);
            Assert.That(Step(boot).Result.Outcome, Is.EqualTo(BootOutcome.Succeeded));
        }

        [UnityTest]
        public IEnumerator PromptOffOnlyChecks() {
            settings.promptAtBoot = AppUpdateBootPrompt.Off;
            store.answer = StoreCheck.Found(StoreState.Update, "9.0");
            using var boot = Start();
            yield return Until(boot, () => Step(boot).State is BootState.Finished);
            Assert.That(AppUpdateSdk.Info.Status, Is.EqualTo(AppUpdateStatus.Available));
        }

        [UnityTest]
        public IEnumerator SecondPromptIsBusyAndCancelClosesTheFirst() {
            var info = new AppUpdateInfo(AppUpdateStatus.Available, "1.0", "2.0", null, true);
            using var cancel = new CancellationTokenSource();
            var first = AppUpdateSdk.PromptAsync(info, cancel.Token).SuppressCancellationThrow().AsTask();
            yield return Wait(() => Dialog() != null);
            var second = AppUpdateSdk.PromptAsync(info).AsTask();
            yield return Wait(() => second.IsCompleted);
            Assert.That(second.Result.Code, Is.EqualTo(AppUpdateCode.Busy));
            cancel.Cancel();
            yield return Wait(() => first.IsCompleted);
            Assert.That(first.Result.IsCanceled);
            yield return null;
            Assert.That(Dialog() == null);
        }

        private static BootHarness Start() {
            var boot = new BootHarness(new Window(), new AppUpdateBootStep());
            boot.Start();
            return boot;
        }

        private static BootStepSnapshot Step(BootHarness boot) => boot.Snapshot.Steps.Single();
        private static UIDocument Dialog() => UnityEngine.Object.FindAnyObjectByType<AppUpdateDialog>()?.GetComponent<UIDocument>();
        private static Result<AppUpdateCode> Failure() => Result<AppUpdateCode>.Failure(AppUpdateCode.StoreUnavailable, new ResultError("UpdateAsync", "no store"));

        private static void Press(Button button) {
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = button;
            button.SendEvent(submit);
        }

        private static IEnumerator Until(BootHarness boot, Func<bool> done) => Wait(() => { boot.Tick(); return done(); });

        private static IEnumerator Wait(Func<bool> done) {
            var end = Time.realtimeSinceStartup + 5;
            while (!done()) {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(end), "timed out");
                yield return null;
            }
        }

        private sealed class StorePlatform : IAppUpdatePlatform {
            internal StoreCheck answer;
            internal IReadOnlyList<Result<AppUpdateCode>> results = Array.Empty<Result<AppUpdateCode>>();
            internal int updates;

            public bool IsDark => true;
            public UniTask<StoreCheck> CheckAsync(CancellationToken token) => UniTask.FromResult(answer);
            public UniTask<Result<AppUpdateCode>> UpdateAsync() => UniTask.FromResult(updates++ < results.Count ? results[updates - 1] : Result<AppUpdateCode>.Success(AppUpdateCode.StoreOpened));
        }

        private sealed class Window : IBootDecisionWindow {
            internal readonly UniTaskCompletionSource<BootAction> answer = new();
            internal BootDecisionRequest request;

            public UniTask<BootAction> ShowAsync(BootDecisionRequest shown, CancellationToken token) {
                request = shown;
                return answer.Task.AttachExternalCancellation(token);
            }
        }
    }

    internal sealed class TestView : AppUpdateView {
        private static Func<AppUpdatePrompt, AppUpdateChoice> answer;

        internal static TestView Create(Func<AppUpdatePrompt, AppUpdateChoice> choose) {
            answer = choose;
            return new GameObject("Update view").AddComponent<TestView>();
        }

        public override UniTask<AppUpdateChoice> ShowAsync(AppUpdatePrompt prompt, CancellationToken token) => UniTask.FromResult(answer(prompt));
    }
}