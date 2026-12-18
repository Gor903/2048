using System.Linq;
using NUnit.Framework;
using Tilevault.Core;
using Tilevault.Game.Services;
using UnityEngine;

namespace Tilevault.Tests
{
    public class ThemeCatalogTests
    {
        static readonly Theme[] Catalog = Theme.Catalog.ToArray();

        static float Contrast(Color a, Color b) => Rgb.Contrast(new Rgb(a.r, a.g, a.b), new Rgb(b.r, b.g, b.b));

        [Test]
        public void EveryThemeHasAUniqueId()
        {
            Assert.AreEqual(Theme.All.Count, Theme.All.Select(t => t.Id).Distinct().Count());
        }

        [Test]
        public void ById_FindsEveryCatalogTheme([ValueSource(nameof(Catalog))] Theme theme)
        {
            Assert.AreSame(theme, Theme.ById(theme.Id));
        }

        [Test]
        public void CatalogTheme_PassesContrastChecks([ValueSource(nameof(Catalog))] Theme theme)
        {
            Assert.GreaterOrEqual(Contrast(theme.HeadingText, theme.Background), Palette.MinTextContrast, "heading");
            Assert.GreaterOrEqual(Contrast(theme.ButtonText, theme.ButtonFill), Palette.MinLargeTextContrast, "button");
            Assert.GreaterOrEqual(Contrast(theme.CardText, theme.GridBackground), Palette.MinLargeTextContrast, "card");
            Assert.GreaterOrEqual(Contrast(theme.StoneText, theme.StoneColour), Palette.MinLargeTextContrast, "stone");
            for (int value = 2, i = 0; i < Palette.TileSteps; value *= 2, i++)
                Assert.GreaterOrEqual(Contrast(theme.TileTextFor(value), theme.TileFillFor(value)),
                    Palette.MinLargeTextContrast, $"tile {value}");
        }
    }
}
