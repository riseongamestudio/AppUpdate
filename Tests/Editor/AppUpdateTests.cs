using System;
using System.Linq;
using NUnit.Framework;
using RiseOn.AppUpdate.Editor;
using RiseOn.AppUpdate.Platforms.Editor;
using RiseOn.AppUpdate.Platforms.IOS;
using RiseOn.Bootstrap;
using RiseOn.Core.Editor;
using UnityEngine;

namespace RiseOn.AppUpdate.Tests.Editor {
    internal sealed class AppUpdateTests {
        [TestCase("1.4.0", "1.4", 0)]
        [TestCase("1.10", "1.9.9", 1)]
        [TestCase("1.9", "1.10", -1)]
        [TestCase(" 2.0.0-beta", "2.0.0", 0)]
        [TestCase("2.0 (45)", "2.0", 0)]
        [TestCase("dev", "9.0", 0)]
        [TestCase("1.0", null, 0)]
        public void VersionsCompareByNumber(string first, string second, int expected) {
            Assert.That(Math.Sign(AppVersion.Compare(first, second)), Is.EqualTo(expected));
        }

        // Every pair of what the store said and whether the version is still supported.
        [TestCase(StoreStateCase.Update, null, AppUpdateStatus.Available, true)]
        [TestCase(StoreStateCase.Update, "2.0", AppUpdateStatus.Required, false)]
        [TestCase(StoreStateCase.NoUpdate, null, AppUpdateStatus.Latest, true)]
        [TestCase(StoreStateCase.NoUpdate, "2.0", AppUpdateStatus.Latest, false)]
        [TestCase(StoreStateCase.NoUpdateSeen, null, AppUpdateStatus.Latest, true)]
        [TestCase(StoreStateCase.NoUpdateSeen, "2.0", AppUpdateStatus.Required, false)]
        [TestCase(StoreStateCase.Failed, "2.0", AppUpdateStatus.Required, false)]
        [TestCase(StoreStateCase.NotListed, "2.0", AppUpdateStatus.Required, false)]
        public void StoreAndMinimumDecideTheStatus(StoreStateCase state, string minimum, AppUpdateStatus status, bool supported) {
            if (state is StoreStateCase.NoUpdate && !supported) UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("below the minimum"));
            var result = AppUpdateSdk.Evaluate("1.0", minimum, Store(state));
            Assert.That(result.IsSuccess);
            Assert.That(result.Value.Status, Is.EqualTo(status));
            Assert.That(result.Value.IsSupported, Is.EqualTo(supported));
        }

        [TestCase(StoreStateCase.Failed, AppUpdateCode.StoreUnavailable)]
        [TestCase(StoreStateCase.NotListed, AppUpdateCode.NotFromStore)]
        public void SupportedVersionWithoutAStoreAnswerIsAFailure(StoreStateCase state, AppUpdateCode code) {
            var result = AppUpdateSdk.Evaluate("1.0", "1.0", Store(state));
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Code, Is.EqualTo(code));
        }

        public enum StoreStateCase { Update, NoUpdate, NoUpdateSeen, NotListed, Failed }

        private static StoreCheck Store(StoreStateCase state) => state switch {
            StoreStateCase.Failed    => StoreCheck.Failed("offline"),
            StoreStateCase.NotListed => StoreCheck.NotListed("not listed"),
            _                        => StoreCheck.Found(Enum.Parse<StoreState>(state.ToString()))
        };

        [Test]
        public void AppStoreListingIsRead() {
            const string Json = "{\"resultCount\":1,\"results\":[{\"version\":\"1.5.2\",\"minimumOsVersion\":\"15.0\",\"trackViewUrl\":\"https://apps.apple.com/app/id1\"}]}";
            var listing = AppStoreListing.Parse(Json);
            Assert.That(listing.trackViewUrl, Is.EqualTo("https://apps.apple.com/app/id1"));
            Assert.That(listing.Check("1.5.1", "17.2").State, Is.EqualTo(StoreState.Update));
            Assert.That(listing.Check("1.5.1", "14.8").State, Is.EqualTo(StoreState.NoUpdate), "the device cannot run the new version");
            Assert.That(listing.Check("1.5.2", "17.2").State, Is.EqualTo(StoreState.NoUpdateSeen));
            Assert.That(AppStoreListing.Parse("{\"resultCount\":0,\"results\":[]}"), Is.Null);
            Assert.That(AppStoreListing.Url("com.a.b", "VN", 5), Is.EqualTo("https://itunes.apple.com/lookup?bundleId=com.a.b&country=VN&stamp=5"));
        }

        [Test]
        public void PostponedLastsItsDays() {
            var now = new DateTime(2026, 12, 23, 0, 0, 0, DateTimeKind.Utc);
            var kept = PlayerPrefs.GetString(AppUpdateSdk.PostponedKey);
            try {
                PlayerPrefs.SetString(AppUpdateSdk.PostponedKey, now.Ticks.ToString());
                Assert.That(AppUpdateSdk.IsPostponed(3, now.AddDays(2.9)));
                Assert.That(AppUpdateSdk.IsPostponed(3, now.AddDays(3)), Is.False);
                Assert.That(AppUpdateSdk.IsPostponed(3, now.AddDays(-1)), Is.False, "the clock was set back");
                Assert.That(AppUpdateSdk.IsPostponed(0, now), Is.False);
                PlayerPrefs.DeleteKey(AppUpdateSdk.PostponedKey);
                Assert.That(AppUpdateSdk.IsPostponed(3, now), Is.False);
            } finally {
                if (kept.Length > 0) PlayerPrefs.SetString(AppUpdateSdk.PostponedKey, kept);
                else PlayerPrefs.DeleteKey(AppUpdateSdk.PostponedKey);
            }
        }

        [Test]
        public void SkipHoldsUntilANewerRelease() {
            var kept = PlayerPrefs.GetString(AppUpdateSdk.SkippedKey);
            try {
                PlayerPrefs.DeleteKey(AppUpdateSdk.SkippedKey);
                Assert.That(Skipped("2.0"), Is.False);
                PlayerPrefs.SetString(AppUpdateSdk.SkippedKey, "2.0");
                Assert.That(Skipped("2.0"));
                Assert.That(Skipped("1.9"), "the store's answer may be old");
                Assert.That(Skipped("2.0.1"), Is.False);
                PlayerPrefs.SetString(AppUpdateSdk.SkippedKey, "2026122301");
                Assert.That(Skipped("2026122301"), "a version code");
                Assert.That(Skipped("2026122302"), Is.False);
            } finally {
                if (kept.Length > 0) PlayerPrefs.SetString(AppUpdateSdk.SkippedKey, kept);
                else PlayerPrefs.DeleteKey(AppUpdateSdk.SkippedKey);
            }

            static bool Skipped(string release) => AppUpdateSdk.IsSkipped(new AppUpdateInfo(AppUpdateStatus.Available, "1.0", null, null, true, release));
        }

        [TestCase(AppUpdateStatus.Latest, false)]
        [TestCase(AppUpdateStatus.Available, true)]
        [TestCase(AppUpdateStatus.Required, true)]
        public void OnlyANewerVersionIsPrompted(AppUpdateStatus status, bool prompts) {
            Assert.That(AppUpdateSdk.ShouldPrompt(new AppUpdateInfo(status, "1.0", null, null, true, "2.0")), Is.EqualTo(prompts));
        }

        [Test]
        public void ChecksFindEachMistake() {
            var settings = ScriptableObject.CreateInstance<AppUpdateSettings>();
            try {
                Assert.That(Rules("1.0"), Is.Empty);
                Assert.That(Rules("dev"), Is.EqualTo(new[] { "version.format" }));
                settings.minimumVersion = "two";
                Assert.That(Rules("1.0"), Is.EqualTo(new[] { "minimum.format" }));
                settings.minimumVersion = "1.1";
                Assert.That(Rules("1.0"), Is.EqualTo(new[] { "minimum.above-build" }));
                Assert.That(Rules("1.1"), Is.Empty);
                settings.texts.update = " ";
                Assert.That(Rules("1.1"), Is.EqualTo(new[] { "texts.empty" }));
            } finally { UnityEngine.Object.DestroyImmediate(settings); }

            string[] Rules(string version) => AppUpdateChecks.Issues(settings, version).Select(issue => issue.Identity.Rule).ToArray();
        }

        [Test]
        public void RequiredPromptOnlyOffersTheUpdate() {
            var texts    = new AppUpdateTexts { Message = "New {0}", RequiredMessage = "Old {0}" };
            var optional = AppUpdatePrompt.For(new AppUpdateInfo(AppUpdateStatus.Available, "1", null, null, true), texts, 7);
            var required = AppUpdatePrompt.For(new AppUpdateInfo(AppUpdateStatus.Required, "1", null, "2", false), texts, 7);
            Assert.That(optional.Later, Is.EqualTo("Later"));
            Assert.That(optional.Message, Is.EqualTo("New " + Application.productName));
            Assert.That(optional.Skip, Is.EqualTo("Skip this version"));
            Assert.That(required.Later, Is.Null);
            Assert.That(required.Skip, Is.Null);
            Assert.That(required.IsRequired);
            Assert.That(required.Message, Is.EqualTo("Old " + Application.productName));
        }

        [Test]
        public void BootDefaultsLetThePlayerIn() {
            var defaults = AppUpdateSdk.Boot.CreateDefaults();
            Assert.That(defaults.OnFailure, Is.EqualTo(BootFailureMode.Continue));
            Assert.That(defaults.Actions, Is.EqualTo(new[] { BootAction.Retry, BootAction.Continue }));
            Assert.That(defaults.TimeLimit, Is.GreaterThan(0));
        }

        [Test]
        public void SimulationIsSetFromTheCli() {
            var kept = AppUpdatePlatformEditor.Simulation;
            try {
                AppUpdatePlatformEditor.Simulation = AppUpdateSimulation.Latest;
                var action = new AppUpdateAction(AppUpdateAction.Simulate);
                var plan   = action.Preview("{\"simulation\":\"Required\"}");
                Assert.That(action.Apply(plan, plan.revision).status, Is.EqualTo("applied"));
                Assert.That(AppUpdatePlatformEditor.Simulation, Is.EqualTo(AppUpdateSimulation.Required));
                Assert.That(action.Apply(plan, plan.revision).status, Is.EqualTo("stalePlan"));
            } finally { AppUpdatePlatformEditor.Simulation = kept; }
        }
    }
}