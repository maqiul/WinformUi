using System;
using System.Collections.Generic;
using System.Drawing;

namespace WinformUi.Theming
{
    /// <summary>
    /// Fluent typography ramp, sizes converted from DIP to points.
    /// </summary>
    public static class FluentTypography
    {
        // GDI+ realizes variable fonts unreliably: the same Regular request can
        // land on a heavier face depending on font creation order. Use the
        // static Segoe UI family, which GDI+ maps consistently.
        public const string FontFamily = "Segoe UI";
        public const string FallbackFamily = "Segoe UI";
        public const string IconFamily = "Segoe Fluent Icons";
        public const string IconFallbackFamily = "Segoe MDL2 Assets";
        public const string MonoFamily = "Cascadia Mono";
        public const string MonoFallbackFamily = "Consolas";

        private static string _resolvedFamily;
        private static string _resolvedIconFamily;
        private static string _resolvedMonoFamily;
        // Fonts are handed out from one process-wide table, and controls can legitimately live on
        // more than one UI thread, so the lookups and the inserts below run under this gate.
        private static readonly Dictionary<string, Font> Cache = new Dictionary<string, Font>();

        // Icon sizes arrive from control geometry and DPI, so a plain table would keep every size a
        // resized or re-dpiated window ever asked for. Entries are dropped least-recently-used and
        // never disposed: a control still drawing with one holds its own reference, and the
        // collector takes the handle back once nothing does.
        private const int CacheCap = 128;
        private const float SizeStep = 0.25f;
        private static readonly Dictionary<string, long> Touched = new Dictionary<string, long>();
        private static long _clock;

        private static readonly object Gate = new object();

        public static string ResolvedFamily
        {
            get
            {
                if (_resolvedFamily == null)
                {
                    _resolvedFamily = IsFontInstalled(FontFamily) ? FontFamily : FallbackFamily;
                }

                return _resolvedFamily;
            }
        }

        public static string ResolvedIconFamily
        {
            get
            {
                if (_resolvedIconFamily == null)
                {
                    _resolvedIconFamily = IsFontInstalled(IconFamily) ? IconFamily : IconFallbackFamily;
                }

                return _resolvedIconFamily;
            }
        }

        /// <summary>
        /// Face used for the columns of a log or a code listing, where a row has to line up one
        /// character at a time. Cascadia Mono ships with Windows Terminal and the newer Windows
        /// builds; Consolas is on every one this library targets, and Courier New is the last resort.
        /// </summary>
        public static string ResolvedMonoFamily
        {
            get
            {
                if (_resolvedMonoFamily == null)
                {
                    _resolvedMonoFamily = IsFontInstalled(MonoFamily) ? MonoFamily
                        : IsFontInstalled(MonoFallbackFamily) ? MonoFallbackFamily : "Courier New";
                }

                return _resolvedMonoFamily;
            }
        }

        public static Font Caption => Get("Caption", 9f, FontStyle.Regular);          // 12 DIP
        public static Font Body => Get("Body", 10.5f, FontStyle.Regular);              // 14 DIP
        public static Font BodyStrong => Get("BodyStrong", 10.5f, FontStyle.Bold);
        public static Font BodyLarge => Get("BodyLarge", 13.5f, FontStyle.Regular);    // 18 DIP
        public static Font Subtitle => Get("Subtitle", 15f, FontStyle.Bold);           // 20 DIP
        public static Font Title => Get("Title", 21f, FontStyle.Bold);                 // 28 DIP
        public static Font TitleLarge => Get("TitleLarge", 30f, FontStyle.Bold);       // 40 DIP
        public static Font Display => Get("Display", 51f, FontStyle.Bold);             // 68 DIP

        public static Font Icon(float sizePt = 12f)
        {
            return Get("Icon", sizePt, FontStyle.Regular, ResolvedIconFamily);
        }

        /// <summary>Font for SymbolRegular codepoints (embedded FluentSystemIcons).</summary>
        public static Font IconRegular(float sizePt = 12f)
        {
            System.Drawing.FontFamily family = FluentIconFonts.RegularFamily;
            return family != null ? GetPrivate("IconRegular_", sizePt, family) : Icon(sizePt);
        }

        /// <summary>Font for SymbolFilled codepoints (embedded FluentSystemIcons).</summary>
        public static Font IconFilled(float sizePt = 12f)
        {
            System.Drawing.FontFamily family = FluentIconFonts.FilledFamily;
            return family != null ? GetPrivate("IconFilled_", sizePt, family) : Icon(sizePt);
        }

        /// <summary>Monospaced face for logs, terminals and any column that has to line up per character.</summary>
        public static Font Mono(float sizePt = 9f)
        {
            return Get("Mono", sizePt, FontStyle.Regular, ResolvedMonoFamily);
        }

        private static Font GetPrivate(string keyPrefix, float sizePt, System.Drawing.FontFamily family)
        {
            float em = ReadableSize(sizePt);
            string cacheKey = keyPrefix + em.ToString(System.Globalization.CultureInfo.InvariantCulture);
            lock (Gate)
            {
                Font font;
                if (Cache.TryGetValue(cacheKey, out font))
                {
                    Touched[cacheKey] = ++_clock;
                    return font;
                }

                font = new Font(family, em, FontStyle.Regular, GraphicsUnit.Point);
                Remember(cacheKey, font);
                return font;
            }
        }

        public static Font Get(string key, float sizePt, FontStyle style, string family = null)
        {
            float em = ReadableSize(sizePt);
            string cacheKey = key + "|" + em.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + "|" + style + "|" + (family ?? ResolvedFamily);
            lock (Gate)
            {
                Font font;
                if (Cache.TryGetValue(cacheKey, out font))
                {
                    Touched[cacheKey] = ++_clock;
                    return font;
                }

                font = new Font(family ?? ResolvedFamily, em, style, GraphicsUnit.Point);
                Remember(cacheKey, font);
                return font;
            }
        }

        /// <summary>A point size GDI+ will actually draw at: it rejects zero, negatives and absurd ems.</summary>
        private static float ReadableSize(float sizePt)
        {
            if (sizePt < 1f || float.IsNaN(sizePt) || float.IsInfinity(sizePt))
            {
                return 1f;
            }

            if (sizePt > 1024f)
            {
                sizePt = 1024f;
            }

            // Icon sizes come out of control geometry and dpi, so an exact key would keep one font per
            // pixel of a resized window. A quarter point is below what the rasteriser distinguishes.
            return (float)Math.Round(sizePt / SizeStep) * SizeStep;
        }

        private static void Remember(string key, Font font)
        {
            Cache[key] = font;
            Touched[key] = ++_clock;
            if (Cache.Count <= CacheCap)
            {
                return;
            }

            // Releasing a quarter of the table at once, rather than one entry per insert, keeps the
            // scan off every new size that follows the overflow.
            int victims = Cache.Count - CacheCap * 3 / 4;
            for (int round = 0; round < victims; round++)
            {
                string oldest = null;
                long oldestStamp = long.MaxValue;
                foreach (KeyValuePair<string, long> pair in Touched)
                {
                    if (pair.Value < oldestStamp)
                    {
                        oldestStamp = pair.Value;
                        oldest = pair.Key;
                    }
                }

                if (oldest == null)
                {
                    break;
                }

                Touched.Remove(oldest);
                Cache.Remove(oldest);
            }
        }

        private static bool IsFontInstalled(string family)
        {
            try
            {
                using (var test = new Font(family, 10f, FontStyle.Regular, GraphicsUnit.Point))
                {
                    return string.Equals(test.Name, family, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return false;
            }
        }
    }
}