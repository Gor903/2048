using System;
using System.Collections.Generic;
using NUnit.Framework;
using Tilevault.Game.Services;

namespace Tilevault.Tests
{
    // One ad unit per placement, so AdMob reports each rewarded placement's earnings on its own.
    public class AdSettingsTests
    {
        static Func<string, string> Env(Dictionary<string, string> vars) =>
            name => vars.TryGetValue(name, out string value) ? value : null;

        static Dictionary<string, string> AllLive() => new Dictionary<string, string>
        {
            [AdSettings.AppIdVar] = "app",
            [AdSettings.BannerIdVar] = "banner",
            [AdSettings.RewardedExtraChargesIdVar] = "charges",
            [AdSettings.RewardedContinueIdVar] = "continue",
            [AdSettings.RewardedUnlockThemeIdVar] = "theme",
        };

        [Test]
        public void EachPlacementGetsItsOwnUnit()
        {
            AdSettings settings = AdSettings.FromEnvironment(Env(AllLive()));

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

        [Test]
        public void UnsetOrBlankVarsFallBackToTestIds()
        {
            var vars = new Dictionary<string, string> { [AdSettings.RewardedContinueIdVar] = "  " };
            AdSettings settings = AdSettings.FromEnvironment(Env(vars));

            Assert.AreEqual(AdSettings.TestBannerId, settings.Banner);
            foreach (RewardedPlacement placement in Enum.GetValues(typeof(RewardedPlacement)))
                Assert.AreEqual(AdSettings.TestRewardedId, settings.RewardedId(placement));
            Assert.AreEqual(AdSettings.TestAppId, AdSettings.AppIdFrom(Env(vars)));
        }

        [Test]
        public void ValuesAreTrimmed()
        {
            Dictionary<string, string> vars = AllLive();
            vars[AdSettings.RewardedUnlockThemeIdVar] = " theme\n";
            vars[AdSettings.AppIdVar] = " app ";

            Assert.AreEqual("theme", AdSettings.FromEnvironment(Env(vars)).RewardedId(RewardedPlacement.UnlockTheme));
            Assert.AreEqual("app", AdSettings.AppIdFrom(Env(vars)));
        }

        [Test]
        public void LiveIdsNeedAllFiveVars()
        {
            Assert.IsTrue(AdSettings.HasLiveIds(Env(AllLive())));

            foreach (string name in AdSettings.RequiredVars)
            {
                Dictionary<string, string> vars = AllLive();
                vars.Remove(name);
                Assert.IsFalse(AdSettings.HasLiveIds(Env(vars)), $"Missing {name} still counted as live.");
            }
            Assert.AreEqual(5, AdSettings.RequiredVars.Count);
        }

        [Test]
        public void TheOldSharedRewardedVarIsGone()
        {
            CollectionAssert.DoesNotContain(AdSettings.RequiredVars, "TILEVAULT_ADMOB_REWARDED_ID");
        }
    }
}
