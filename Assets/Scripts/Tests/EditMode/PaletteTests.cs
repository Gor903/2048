using NUnit.Framework;
using Tilevault.Core;

namespace Tilevault.Tests
{
    public class PaletteTests
    {
        [Test]
        public void Contrast_MatchesTheWcagExtremes()
        {
            Assert.AreEqual(21f, Rgb.Contrast(Rgb.FromHex("#000000"), Rgb.FromHex("#FFFFFF")), 0.01f);
            Assert.AreEqual(1f, Rgb.Contrast(Rgb.FromHex("#777777"), Rgb.FromHex("#777777")), 0.001f);
        }

        [Test]
        public void FromHex_RejectsMalformedInput()
        {
            Assert.Throws<System.ArgumentException>(() => Rgb.FromHex("#12345"));
        }

        [TestCase("#F7F7F5", new[] { "#141414" }, "#141414", "#141414")]
        [TestCase("#05060F", new[] { "#19F0FF", "#FF2BD6", "#8B5CFF" }, "#FFFFFF", "#E8F0FF")]
        [TestCase("#F2E9DC", new[] { "#D62828", "#1E40AF", "#111111" }, "#111111", "#111111")]
        public void Derived_TileTextIsReadableOnEveryTile(string bg, string[] accents, string fg, string ui)
        {
            Palette p = Palette.FromCatalog(bg, accents, fg, ui);
            for (int i = 0; i < Palette.TileSteps; i++)
                Assert.GreaterOrEqual(Rgb.Contrast(p.TileFills[i], p.TileTexts[i]), Palette.MinLargeTextContrast,
                    $"tile {i}: {p.TileTexts[i]} on {p.TileFills[i]}");
        }

        [Test]
        public void Derived_FirstTileIsDistinctFromTheEmptyCell()
        {
            Palette p = Palette.FromCatalog("#0E0E10", new[] { "#F2F2F0" }, "#F2F2F0", "#F2F2F0");
            Assert.Greater(Rgb.Contrast(p.TileFills[0], p.EmptyCell), 1.1f);
        }

        [Test]
        public void Derived_NoTwoAdjacentTilesShareAColour()
        {
            Palette p = Palette.FromCatalog("#F2E9DC", new[] { "#D62828", "#1E40AF", "#111111" }, "#111111", "#111111");
            for (int i = 1; i < Palette.TileSteps; i++)
                Assert.AreNotEqual(p.TileFills[i - 1].ToString(), p.TileFills[i].ToString(), $"tiles {i - 1} and {i}");
        }
    }
}
