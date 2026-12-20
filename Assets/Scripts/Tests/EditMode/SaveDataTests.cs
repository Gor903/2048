using NUnit.Framework;
using Tilevault.Core;
using Tilevault.Game.Services;

namespace Tilevault.Tests
{
    public class SaveDataTests
    {
        static SaveData Saved(int size, GameMode mode, int preferredSize, GameMode preferredMode) => new SaveData
        {
            hasSavedGame = true,
            savedSize = size,
            savedMode = (int)mode,
            preferredSize = preferredSize,
            preferredMode = (int)preferredMode,
        };

        [Test]
        public void CanResumePreferred_TrueWhenSizeAndModeMatch()
        {
            Assert.IsTrue(Saved(4, GameMode.Stones, 4, GameMode.Stones).CanResumePreferred);
        }

        [Test]
        public void CanResumePreferred_FalseWhenModeDiffers()
        {
            Assert.IsFalse(Saved(4, GameMode.Classic, 4, GameMode.Stones).CanResumePreferred);
        }

        [Test]
        public void CanResumePreferred_FalseWhenSizeDiffers()
        {
            Assert.IsFalse(Saved(4, GameMode.Classic, 5, GameMode.Classic).CanResumePreferred);
        }

        [Test]
        public void CanResumePreferred_FalseWithNoSavedGame()
        {
            SaveData data = Saved(4, GameMode.Classic, 4, GameMode.Classic);
            data.hasSavedGame = false;
            Assert.IsFalse(data.CanResumePreferred);
        }
    }
}
