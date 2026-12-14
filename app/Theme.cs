// ManualVI.exe: the app's colours and fonts in one place. A dark graphite look with a racing orange.
// Copyright (c) 2026 Lqpv, see LICENSE.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace ManualVI
{
    static class Theme
    {
        // Surfaces, darkest first.
        public static readonly Color Bg = Color.FromArgb(14, 15, 19);
        public static readonly Color Bar = Color.FromArgb(10, 11, 14);
        public static readonly Color Panel = Color.FromArgb(22, 24, 30);
        public static readonly Color PanelHot = Color.FromArgb(31, 34, 42);
        public static readonly Color Field = Color.FromArgb(29, 31, 39);
        public static readonly Color FieldLine = Color.FromArgb(56, 60, 72);
        // Lines and text.
        public static readonly Color Line = Color.FromArgb(22, 255, 255, 255);
        public static readonly Color Text = Color.FromArgb(238, 240, 244);
        public static readonly Color Muted = Color.FromArgb(146, 152, 166);
        public static readonly Color Faint = Color.FromArgb(96, 102, 116);
        // The accent: orange, and amber beside it.
        public static readonly Color Accent = Color.FromArgb(255, 122, 26);
        public static readonly Color Accent2 = Color.FromArgb(255, 186, 80);
        public static readonly Color AccentDim = Color.FromArgb(92, 50, 20);
        public static readonly Color OnAccent = Color.FromArgb(22, 14, 6);
        public static readonly Color Good = Color.FromArgb(88, 214, 141);
        public static readonly Color Warn = Color.FromArgb(255, 186, 80);
        public static readonly Color Bad = Color.FromArgb(240, 88, 88);

        static HashSet<string> installed;
        static bool Has(string family)
        {
            if (installed == null) installed = new HashSet<string>(FontFamily.Families.Select(f => f.Name), StringComparer.OrdinalIgnoreCase);
            return installed.Contains(family);
        }

        static string First(params string[] families)
        {
            foreach (var f in families) if (Has(f)) return f;
            return "Segoe UI";
        }

        // Text in Arabic needs a font with Arabic letters; English gets the newer Windows 11 face where there is one.
        public static string Body(bool arabic) { return arabic ? "Segoe UI" : First("Segoe UI Variable Text", "Segoe UI"); }
        // Titles and tabs: a sporty narrow face for English, Segoe UI's bold for Arabic.
        public static string Heading(bool arabic) { return arabic ? "Segoe UI" : First("Bahnschrift SemiBold", "Bahnschrift", "Segoe UI Variable Display", "Segoe UI"); }
        // Text of any language (names the user typed).
        public const string Any = "Segoe UI";

        // A font for Windows' own controls (dialogs), in points.
        public static Font UiFont(float pt, bool bold) { return new Font(Any, pt, bold ? FontStyle.Bold : FontStyle.Regular); }
    }
}
