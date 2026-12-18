using System;
using System.Collections.Generic;
using System.Globalization;

namespace Tilevault.Core
{
    public readonly struct Rgb
    {
        public readonly float R, G, B;

        public Rgb(float r, float g, float b)
        {
            R = r;
            G = g;
            B = b;
        }

        public static Rgb FromHex(string hex)
        {
            string h = hex.TrimStart('#');
            if (h.Length != 6) throw new ArgumentException($"'{hex}' is not #RRGGBB.", nameof(hex));
            int v = int.Parse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return new Rgb((v >> 16 & 0xFF) / 255f, (v >> 8 & 0xFF) / 255f, (v & 0xFF) / 255f);
        }

        public static Rgb Mix(Rgb a, Rgb b, float t) =>
            new Rgb(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);

        public float Luminance => 0.2126f * Linear(R) + 0.7152f * Linear(G) + 0.0722f * Linear(B);

        static float Linear(float c) => c <= 0.03928f ? c / 12.92f : (float)Math.Pow((c + 0.055f) / 1.055f, 2.4f);

        // WCAG 2 contrast ratio, 1..21.
        public static float Contrast(Rgb a, Rgb b)
        {
            float hi = Math.Max(a.Luminance, b.Luminance), lo = Math.Min(a.Luminance, b.Luminance);
            return (hi + 0.05f) / (lo + 0.05f);
        }

        public override string ToString() =>
            $"#{(int)Math.Round(R * 255):X2}{(int)Math.Round(G * 255):X2}{(int)Math.Round(B * 255):X2}";
    }

    // Maps the shared catalog's generic roles (unity/_shared/THEMES.md) onto what 2048 draws.
    public sealed class Palette
    {
        public const int TileSteps = 12;
        public const float MinTextContrast = 4.5f;
        public const float MinLargeTextContrast = 3f;

        const float PanelMix = 0.06f, EmptyCellMix = 0.09f, GridMix = 0.18f, StoneMix = 0.4f;
        const float FirstTileMix = 0.22f, SoftAccentMix = 0.45f, NudgeStep = 0.05f;

        public Rgb Background, Panel, Grid, EmptyCell, Stone, StoneText, Accent, ButtonFill, ButtonText, Heading;
        public readonly Rgb[] TileFills = new Rgb[TileSteps];
        public readonly Rgb[] TileTexts = new Rgb[TileSteps];

        public static Palette FromCatalog(string background, string[] accents, string foreground, string uiText)
        {
            if (accents == null || accents.Length == 0) throw new ArgumentException("At least one accent.", nameof(accents));

            Rgb bg = Rgb.FromHex(background), ui = Rgb.FromHex(uiText), fg = Rgb.FromHex(foreground);
            Rgb a0 = Rgb.FromHex(accents[0]);

            var p = new Palette
            {
                Background = bg,
                Heading = ui,
                Panel = Rgb.Mix(bg, ui, PanelMix),
                EmptyCell = Rgb.Mix(bg, ui, EmptyCellMix),
                Grid = Rgb.Mix(bg, ui, GridMix),
                Accent = a0,
                ButtonFill = a0,
            };
            p.ButtonText = BestText(a0, bg, ui, fg);
            p.Stone = Rgb.Mix(bg, ui, StoneMix);
            p.StoneText = Readable(ref p.Stone, bg, ui, MinLargeTextContrast);

            Rgb[] ramp = Ramp(bg, ui, accents, fg);
            for (int i = 0; i < TileSteps; i++)
            {
                Rgb fill = Sample(ramp, i / (float)(TileSteps - 1));
                p.TileTexts[i] = Readable(ref fill, bg, ui, MinLargeTextContrast);
                p.TileFills[i] = fill;
            }
            return p;
        }

        // Monochrome catalogs climb from background to text; coloured ones walk their accents to the foreground.
        static Rgb[] Ramp(Rgb bg, Rgb ui, string[] accents, Rgb fg)
        {
            if (accents.Length == 1)
                return new[] { Rgb.Mix(bg, ui, FirstTileMix), Rgb.Mix(bg, ui, SoftAccentMix), Rgb.FromHex(accents[0]) };

            var anchors = new List<Rgb> { Rgb.Mix(bg, ui, FirstTileMix), Rgb.Mix(bg, Rgb.FromHex(accents[0]), SoftAccentMix) };
            foreach (string accent in accents) AddDistinct(anchors, Rgb.FromHex(accent));
            AddDistinct(anchors, fg);
            return anchors.ToArray();
        }

        // A catalog whose last accent is its foreground would otherwise paint the top tiles one colour.
        static void AddDistinct(List<Rgb> anchors, Rgb c)
        {
            if (!anchors[anchors.Count - 1].Equals(c)) anchors.Add(c);
        }

        static Rgb Sample(Rgb[] anchors, float t)
        {
            float scaled = t * (anchors.Length - 1);
            int i = Math.Min((int)scaled, anchors.Length - 2);
            return Rgb.Mix(anchors[i], anchors[i + 1], scaled - i);
        }

        static Rgb BestText(Rgb fill, params Rgb[] candidates)
        {
            Rgb best = candidates[0];
            foreach (Rgb c in candidates)
                if (Rgb.Contrast(fill, c) > Rgb.Contrast(fill, best)) best = c;
            return best;
        }

        // Mid-luminance fills read poorly against both text colours, so the fill is pushed away from the text until it reads.
        static Rgb Readable(ref Rgb fill, Rgb a, Rgb b, float min)
        {
            bool useA = Rgb.Contrast(fill, a) >= Rgb.Contrast(fill, b);
            Rgb text = useA ? a : b, away = useA ? b : a, start = fill;
            for (float t = NudgeStep; Rgb.Contrast(fill, text) < min && t <= 1f; t += NudgeStep)
                fill = Rgb.Mix(start, away, t);
            return text;
        }
    }
}
