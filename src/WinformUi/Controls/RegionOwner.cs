using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using WinformUi.Drawing;

namespace WinformUi.Controls
{
    /// <summary>
    /// Tracks the region a control rounds itself with. Assigning a region, or clearing it, releases
    /// the region it replaces on its own, but tearing the control down leaves the region that is
    /// still applied alive, so whoever rounded the control has to let go of it at the end.
    /// </summary>
    internal static class RegionOwner
    {
        /// <summary>Rounds the control and records the region the caller has to release later.</summary>
        public static void Apply(Control target, ref Region applied, RectangleF bounds, float radius)
        {
            using (GraphicsPath path = FluentGraphics.RoundedRect(bounds, radius))
            {
                applied = new Region(path);
                target.Region = applied;
            }
        }

        /// <summary>Releases the region a rounded control is left wearing once it goes away.</summary>
        public static void Release(ref Region applied)
        {
            applied?.Dispose();
            applied = null;
        }
    }
}
