using System.Collections.Generic;
using Tilevault.Core;
using Tilevault.Game.Localisation;
using UnityEngine;

namespace Tilevault.Game.Services
{
    public sealed class Theme
    {
        public string Id;
        public string NameKey;
        public bool UnlockedByDefault;

        public Color Background;
        public Color GridBackground;
        public Color EmptyCell;
        public Color StoneColour;
        public Color StoneText;
        public Color Accent;
        public Color PanelBackground;
        public Color ButtonFill;
        public Color ButtonText;
        public Color HeadingText;

        // Indexed by exponent - 1: the 2-tile first; tiles past the end share the last colour.
        public Color[] TileFills;
        public Color TileTextDark;
        public Color TileTextLight;

        // Catalog themes pick text per tile by contrast; the original four keep their hand-tuned rule.
        public Color[] TileTexts;

        public Color TileFillFor(int value) => TileFills[IndexOf(value)];

        int IndexOf(int value) => Mathf.Clamp(Mathf.RoundToInt(Mathf.Log(value, 2f)) - 1, 0, TileFills.Length - 1);

        // The opening tiles are pale in every palette, so they take dark text.
        public Color TileTextFor(int value) =>
            TileTexts != null ? TileTexts[IndexOf(value)]
            : value <= GameConfig.RareSpawnValue ? TileTextDark : TileTextLight;

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }

        public static readonly Theme Classic = new Theme
        {
            Id = "classic",
            NameKey = Strings.Key.ThemeClassic,
            UnlockedByDefault = true,
            Background = Hex("#FAF8EF"),
            GridBackground = Hex("#BBADA0"),
            EmptyCell = Hex("#CDC1B4"),
            StoneColour = Hex("#7A6F66"),
            StoneText = Hex("#EFE9E2"),
            Accent = Hex("#8F7A66"),
            PanelBackground = Hex("#FAF8EF"),
            ButtonFill = Hex("#8F7A66"),
            ButtonText = Hex("#F9F6F2"),
            HeadingText = Hex("#776E65"),
            TileTextDark = Hex("#776E65"),
            TileTextLight = Hex("#F9F6F2"),
            TileFills = new[]
            {
                Hex("#EEE4DA"), Hex("#EDE0C8"), Hex("#F2B179"), Hex("#F59563"),
                Hex("#F67C5F"), Hex("#F65E3B"), Hex("#EDCF72"), Hex("#EDCC61"),
                Hex("#EDC850"), Hex("#EDC53F"), Hex("#EDC22E"), Hex("#3C3A32")
            }
        };

        public static readonly Theme Dark = new Theme
        {
            Id = "dark",
            NameKey = Strings.Key.ThemeDark,
            UnlockedByDefault = true,
            Background = Hex("#15181D"),
            GridBackground = Hex("#262B33"),
            EmptyCell = Hex("#1D222A"),
            StoneColour = Hex("#4A525E"),
            StoneText = Hex("#C9D1DC"),
            Accent = Hex("#4F9DF7"),
            PanelBackground = Hex("#1A1E25"),
            ButtonFill = Hex("#2F6FD0"),
            ButtonText = Hex("#F2F6FC"),
            HeadingText = Hex("#E4EAF2"),
            TileTextDark = Hex("#1A1E25"),
            TileTextLight = Hex("#F2F6FC"),
            TileFills = new[]
            {
                Hex("#C9D1DC"), Hex("#A9B6C7"), Hex("#6FA8F5"), Hex("#4F8EE8"),
                Hex("#3B74D6"), Hex("#2F5EC0"), Hex("#6FD3C0"), Hex("#4BC2AB"),
                Hex("#36AE95"), Hex("#2A947E"), Hex("#1F7A68"), Hex("#0E4B40")
            }
        };

        public static readonly Theme Sunset = new Theme
        {
            Id = "sunset",
            NameKey = Strings.Key.ThemeSunset,
            UnlockedByDefault = false,
            Background = Hex("#2B1B33"),
            GridBackground = Hex("#43264B"),
            EmptyCell = Hex("#35203D"),
            StoneColour = Hex("#6B4A6E"),
            StoneText = Hex("#F7E3EC"),
            Accent = Hex("#FF8C6B"),
            PanelBackground = Hex("#33203B"),
            ButtonFill = Hex("#E26A54"),
            ButtonText = Hex("#FFF3EC"),
            HeadingText = Hex("#FFD9C6"),
            TileTextDark = Hex("#41202A"),
            TileTextLight = Hex("#FFF3EC"),
            TileFills = new[]
            {
                Hex("#FFE0C2"), Hex("#FFCBA0"), Hex("#FFA981"), Hex("#FF8C6B"),
                Hex("#F96F5E"), Hex("#E2544F"), Hex("#C94070"), Hex("#AE3184"),
                Hex("#8E2B8F"), Hex("#6E2A8C"), Hex("#512880"), Hex("#2E1A52")
            }
        };

        public static readonly Theme Forest = new Theme
        {
            Id = "forest",
            NameKey = Strings.Key.ThemeForest,
            UnlockedByDefault = false,
            Background = Hex("#F2F6EC"),
            GridBackground = Hex("#A8BC96"),
            EmptyCell = Hex("#C3D2B4"),
            StoneColour = Hex("#6E7A62"),
            StoneText = Hex("#F2F6EC"),
            Accent = Hex("#5B7F4B"),
            PanelBackground = Hex("#F2F6EC"),
            ButtonFill = Hex("#5B7F4B"),
            ButtonText = Hex("#F6FAF1"),
            HeadingText = Hex("#44543A"),
            TileTextDark = Hex("#44543A"),
            TileTextLight = Hex("#F6FAF1"),
            TileFills = new[]
            {
                Hex("#E4EDD8"), Hex("#D3E2C0"), Hex("#AFCE91"), Hex("#93BC72"),
                Hex("#79A95B"), Hex("#5F9447"), Hex("#E8C66B"), Hex("#DDB152"),
                Hex("#CE9A3E"), Hex("#B9822F"), Hex("#9C6823"), Hex("#3E4A33")
            }
        };

        // The shared catalog, unity/_shared/THEMES.md: same names and colours across every game.
        public static readonly Theme MinimalLight = FromCatalog("minimal-light", Strings.Key.ThemeMinimalLight,
            "#F7F7F5", new[] { "#141414" }, "#141414", "#141414");
        public static readonly Theme MinimalDark = FromCatalog("minimal-dark", Strings.Key.ThemeMinimalDark,
            "#0E0E10", new[] { "#F2F2F0" }, "#F2F2F0", "#F2F2F0");
        public static readonly Theme Neon = FromCatalog("neon", Strings.Key.ThemeNeon,
            "#05060F", new[] { "#19F0FF", "#FF2BD6", "#8B5CFF" }, "#FFFFFF", "#E8F0FF");
        public static readonly Theme Deco = FromCatalog("deco", Strings.Key.ThemeDeco,
            "#0C1412", new[] { "#D9B25F", "#F0E2B6", "#2E8B72" }, "#FFF6DC", "#F0E2B6");
        public static readonly Theme Sumie = FromCatalog("sumie", Strings.Key.ThemeSumie,
            "#F1EAD9", new[] { "#1B1B1B", "#4A4A4A", "#6B6B6B" }, "#D7381F", "#1B1B1B");
        public static readonly Theme Ocean = FromCatalog("ocean", Strings.Key.ThemeOcean,
            "#03161F", new[] { "#3DE8D0", "#5AB8FF", "#7A7CFF" }, "#FFD6A5", "#D6F5F2");
        public static readonly Theme Bauhaus = FromCatalog("bauhaus", Strings.Key.ThemeBauhaus,
            "#F2E9DC", new[] { "#D62828", "#1E40AF", "#111111" }, "#111111", "#111111");
        public static readonly Theme Crt = FromCatalog("crt", Strings.Key.ThemeCrt,
            "#020A04", new[] { "#4DFF7A", "#2BBF55", "#8CFFA8" }, "#FFB000", "#B8FFC9");
        public static readonly Theme Ember = FromCatalog("ember", Strings.Key.ThemeEmber,
            "#140604", new[] { "#FF7A1A", "#FFB02E", "#E8431F" }, "#FFF4D9", "#FFE4CC");

        public static readonly IReadOnlyList<Theme> Catalog =
            new[] { MinimalLight, MinimalDark, Neon, Deco, Sumie, Ocean, Bauhaus, Crt, Ember };

        public static readonly IReadOnlyList<Theme> All = new[]
            { Classic, Dark, Sunset, Forest, MinimalLight, MinimalDark, Neon, Deco, Sumie, Ocean, Bauhaus, Crt, Ember };

        static Theme FromCatalog(string id, string nameKey, string background, string[] accents, string foreground,
            string uiText)
        {
            Palette p = Palette.FromCatalog(background, accents, foreground, uiText);
            var fills = new Color[Palette.TileSteps];
            var texts = new Color[Palette.TileSteps];
            for (int i = 0; i < fills.Length; i++)
            {
                fills[i] = ToColor(p.TileFills[i]);
                texts[i] = ToColor(p.TileTexts[i]);
            }

            return new Theme
            {
                Id = id,
                NameKey = nameKey,
                UnlockedByDefault = true,
                Background = ToColor(p.Background),
                GridBackground = ToColor(p.Grid),
                EmptyCell = ToColor(p.EmptyCell),
                StoneColour = ToColor(p.Stone),
                StoneText = ToColor(p.StoneText),
                Accent = ToColor(p.Accent),
                PanelBackground = ToColor(p.Panel),
                ButtonFill = ToColor(p.ButtonFill),
                ButtonText = ToColor(p.ButtonText),
                HeadingText = ToColor(p.Heading),
                TileFills = fills,
                TileTexts = texts,
                TileTextDark = texts[0],
                TileTextLight = texts[texts.Length - 1],
            };
        }

        static Color ToColor(Rgb c) => new Color(c.R, c.G, c.B, 1f);

        static Rgb ToRgb(Color c) => new Rgb(c.r, c.g, c.b);

        // Button text is tuned for the accent fill, so the theme card falls back to heading text when that reads better.
        public Color CardText =>
            Rgb.Contrast(ToRgb(GridBackground), ToRgb(ButtonText)) >= Rgb.Contrast(ToRgb(GridBackground), ToRgb(HeadingText))
                ? ButtonText : HeadingText;

        public static Theme ById(string id)
        {
            foreach (Theme t in All)
                if (t.Id == id) return t;
            return Classic;
        }
    }
}
