using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tilevault.Game.Services;

namespace Tilevault.Tests
{
    // One ad unit per placement, so AdMob reports each rewarded placement's earnings on its own.
    public class AdSettingsTests
    {
        static Func<string, string> Env(Dictionary<string, string> vars) =>
            name => vars.TryGetValue(name, out string value) ? value : null;

        static readonly AdIds[] Platforms = { AdIds.Android, AdIds.Ios };

        static Dictionary<string, string> AllLive(AdIds ids) => new Dictionary<string, string>
        {
            [ids.AppIdVar] = "app",
            [ids.BannerIdVar] = "banner",
            [ids.RewardedExtraChargesIdVar] = "charges",
            [ids.RewardedContinueIdVar] = "continue",
            [ids.RewardedUnlockThemeIdVar] = "theme",
        };

        [TestCaseSource(nameof(Platforms))]
        public void EachPlacementGetsItsOwnUnit(AdIds ids)
        {
            AdSettings settings = AdSettings.FromEnvironment(Env(AllLive(ids)), ids);

            Assert.AreEqual("banner", settings.Banner);
            Assert.AreEqual("charges", settings.RewardedId(RewardedPlacement.ExtraCharges));
            Assert.AreEqual("continue", settings.RewardedId(RewardedPlacement.ContinueAfterGameOver));
            Assert.AreEqual("theme", settings.RewardedId(RewardedPlacement.UnlockTheme));
        }

        [Test]
        public void EveryPlacementHasAnId()
        {
            var settings = new AdSettings();
            foreach (RewardedPlacement placement in Enum.GetValues(typeof(RewardedPlacement)))
                Assert.IsNotEmpty(settings.RewardedId(placement), $"{placement} has no ad unit.");
        }

        [TestCaseSource(nameof(Platforms))]
        public void UnsetOrBlankVarsFallBackToTestIds(AdIds ids)
        {
            var vars = new Dictionary<string, string> { [ids.RewardedContinueIdVar] = "  " };
            AdSettings settings = AdSettings.FromEnvironment(Env(vars), ids);

            Assert.AreEqual(ids.TestBannerId, settings.Banner);
            foreach (RewardedPlacement placement in Enum.GetValues(typeof(RewardedPlacement)))
                Assert.AreEqual(ids.TestRewardedId, settings.RewardedId(placement));
            Assert.AreEqual(ids.TestAppId, AdSettings.AppIdFrom(Env(vars), ids));
        }

        [TestCaseSource(nameof(Platforms))]
        public void ValuesAreTrimmed(AdIds ids)
        {
            Dictionary<string, string> vars = AllLive(ids);
            vars[ids.RewardedUnlockThemeIdVar] = " theme\n";
            vars[ids.AppIdVar] = " app ";

            Assert.AreEqual("theme", AdSettings.FromEnvironment(Env(vars), ids).RewardedId(RewardedPlacement.UnlockTheme));
            Assert.AreEqual("app", AdSettings.AppIdFrom(Env(vars), ids));
        }

        [TestCaseSource(nameof(Platforms))]
        public void LiveIdsNeedAllFiveVars(AdIds ids)
        {
            Assert.IsTrue(AdSettings.HasLiveIds(Env(AllLive(ids)), ids));

            foreach (string name in ids.RequiredVars)
            {
                Dictionary<string, string> vars = AllLive(ids);
                vars.Remove(name);
                Assert.IsFalse(AdSettings.HasLiveIds(Env(vars), ids), $"Missing {name} still counted as live.");
            }
            Assert.AreEqual(5, ids.RequiredVars.Count);
        }

        [Test]
        public void PlatformsShareNoIdAndNoVariable()
        {
            CollectionAssert.IsEmpty(AdIds.Android.RequiredVars.Intersect(AdIds.Ios.RequiredVars));
            Assert.AreNotEqual(AdIds.Android.TestAppId, AdIds.Ios.TestAppId);
            Assert.AreNotEqual(AdIds.Android.TestBannerId, AdIds.Ios.TestBannerId);
            Assert.AreNotEqual(AdIds.Android.TestRewardedId, AdIds.Ios.TestRewardedId);
        }

        [Test]
        public void AndroidLiveIdsDoNotCountForIos()
        {
            Assert.IsFalse(AdSettings.HasLiveIds(Env(AllLive(AdIds.Android)), AdIds.Ios));
        }

        // CI secrets and .env already carry these names, so renaming one silently ships test ads.
        [Test]
        public void VariableNamesMatchTheSecrets()
        {
            Assert.AreEqual("TILEVAULT_ADMOB_APP_ID", AdIds.Android.AppIdVar);
            Assert.AreEqual("TILEVAULT_ADMOB_REWARDED_CONTINUE_ID", AdIds.Android.RewardedContinueIdVar);
            Assert.AreEqual("TILEVAULT_ADMOB_IOS_APP_ID", AdIds.Ios.AppIdVar);
        }

        [Test]
        public void TheOldSharedRewardedVarIsGone()
        {
            CollectionAssert.DoesNotContain(AdIds.Android.RequiredVars, "TILEVAULT_ADMOB_REWARDED_ID");
        }
    }
}
