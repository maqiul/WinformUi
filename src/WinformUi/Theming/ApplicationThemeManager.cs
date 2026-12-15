using System;
using System.Drawing;
using System.Windows.Forms;

namespace WinformUi.Theming
{
    /// <summary>
    /// Global theme entry point: switches light/dark palettes and notifies subscribers.
    /// Call <see cref="Apply(ApplicationTheme)"/> once at startup; every Fluent control
    /// picks up the current <see cref="Palette"/> and repaints on <see cref="ThemeChanged"/>.
    /// </summary>
    public static class ApplicationThemeManager
    {
        private static FluentPalette _palette = BuildPalette(ApplicationTheme.Light, Theming.AccentColor.GetSystemAccent());
        private static bool _accentFollowsSystem = true;

        public static event EventHandler ThemeChanged;

        public static ApplicationTheme CurrentTheme { get; private set; } = ApplicationTheme.Light;

        /// <summary>The theme actually in effect (System is resolved to Light/Dark).</summary>
        public static ApplicationTheme EffectiveTheme => _palette.Theme;

        public static FluentPalette Palette => _palette;

        public static Color AccentColor => _palette.SystemAccentColor;

        public static void Apply(ApplicationTheme theme)
        {
            ApplyCore(theme, Theming.AccentColor.GetSystemAccent(), true);
        }

        public static void Apply(ApplicationTheme theme, Color accent)
        {
            ApplyCore(theme, accent, false);
        }

        private static void ApplyCore(ApplicationTheme theme, Color accent, bool accentFollowsSystem)
        {
            CurrentTheme = theme;
            _accentFollowsSystem = accentFollowsSystem;
            _palette = BuildPalette(theme, accent);
            OnThemeChanged();
        }

        public static void ApplySystemTheme()
        {
            Apply(Theming.ApplicationTheme.System);
        }

        /// <summary>
        /// Re-reads the OS accent / app theme (useful after WM_SETTINGCHANGE).
        /// </summary>
        public static void RefreshSystemColors()
        {
            // An explicit Light or Dark still takes its accent from the OS unless the caller
            // handed one over, so a Windows accent change has to reach those apps too.
            if (CurrentTheme != ApplicationTheme.System && !_accentFollowsSystem)
            {
                return;
            }

            _palette = BuildPalette(CurrentTheme, Theming.AccentColor.GetSystemAccent());
            OnThemeChanged();
        }

        private static FluentPalette BuildPalette(ApplicationTheme theme, Color accent)
        {
            ApplicationTheme resolved = theme == ApplicationTheme.System
                ? (Theming.AccentColor.IsSystemThemeDark() ? ApplicationTheme.Dark : ApplicationTheme.Light)
                : theme;

            FluentPalette palette = resolved == ApplicationTheme.Dark
                ? FluentPalette.CreateDark()
                : FluentPalette.CreateLight();

            Theming.AccentColor.FillAccent(palette, accent);
            return palette;
        }

        private static void OnThemeChanged()
        {
            ThemeChanged?.Invoke(null, EventArgs.Empty);

            // Repaint everything, including plain WinForms controls hosted on Fluent forms.
            // OpenForms is live and a ThemeChanged handler commonly closes the window it was
            // notified about, so the snapshot keeps the walk off a mutated collection.
            var open = new Form[Application.OpenForms.Count];
            for (int i = 0; i < Application.OpenForms.Count; i++)
            {
                open[i] = Application.OpenForms[i] as Form;
            }
            foreach (Form form in open)
            {
                if (form != null && !form.IsDisposed)
                {
                    InvalidateTree(form);
                }
            }
        }

        private static void InvalidateTree(Control control)
        {
            control.Invalidate(true);
            var children = new Control[control.Controls.Count];
            control.Controls.CopyTo(children, 0);
            foreach (Control child in children)
            {
                InvalidateTree(child);
            }
        }
    }
}