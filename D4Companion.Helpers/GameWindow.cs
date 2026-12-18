using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Dwm;
using Windows.Win32.UI.WindowsAndMessaging;

namespace D4Companion.Helpers
{
    public static class GameWindow
    {
        private const string Diablo = "Diablo IV";
        private const string GeForceNow = "GeForceNOW";
        private const string VeyraPlayer = "veyra_qml_ui";
        private const string Veyra = "Veyra";

        public static bool IsVeyraProcess(string name) =>
            name.Equals(VeyraPlayer, StringComparison.OrdinalIgnoreCase) ||
            name.Equals(Veyra, StringComparison.OrdinalIgnoreCase);

        // Keep native Diablo/GeForce NOW foreground-only. For a controller stream, keyboard
        // focus may belong to another application or even to a different monitor.
        public static (HWND Handle, bool IsVeyra) GetCaptureTarget(bool allowVeyra, HWND lastVeyra)
        {
            var active = GetForeground(allowVeyra);
            if (!allowVeyra || !active.Handle.IsNull) return active;

            if (!lastVeyra.IsNull && IsDisplayed(lastVeyra) &&
                PInvoke.GetWindowThreadProcessId(lastVeyra, out uint pid) != 0)
            {
                try
                {
                    using var process = Process.GetProcessById((int)pid);
                    if (IsVeyraProcess(process.ProcessName)) return (lastVeyra, true);
                }
                catch (ArgumentException) { } // The player was restarted.
                catch (InvalidOperationException) { }
            }

            var window = FindMainWindow(VeyraPlayer);
            if (window.IsNull) window = FindMainWindow(Veyra);
            return window.IsNull ? default : (window, true);
        }

        public static bool IsDisplayed(HWND window)
        {
            if (window.IsNull || !PInvoke.IsWindowVisible(window) || PInvoke.IsIconic(window)) return false;
            Span<byte> cloaked = stackalloc byte[sizeof(int)];
            return !OperatingSystem.IsWindowsVersionAtLeast(6, 2) ||
                PInvoke.DwmGetWindowAttribute(window, DWMWINDOWATTRIBUTE.DWMWA_CLOAKED, cloaked).Failed ||
                BitConverter.ToInt32(cloaked) == 0;
        }

        // Compute the same window-relative rectangles for OCR and drawing. A desktop
        // copy must never treat an app sitting in front of Veyra as the game image.
        public static Rectangle[] GetVisibleAreas(HWND window, Rectangle bounds, nint overlay)
        {
            if (!IsDisplayed(window)) return [];
            var covers = new List<Rectangle>();
            var visited = new HashSet<HWND> { window };
            for (var other = PInvoke.GetWindow(window, GET_WINDOW_CMD.GW_HWNDPREV);
                 !other.IsNull; other = PInvoke.GetWindow(other, GET_WINDOW_CMD.GW_HWNDPREV))
            {
                // The stacking order can change while walking it. Retry on the next frame.
                if (!visited.Add(other)) return [];
                if (other == (HWND)overlay || !IsDisplayed(other)) continue;
                // Cursor highlights and other non-interactive layered overlays can
                // span the entire desktop without hiding the video under them.
                const WINDOW_EX_STYLE passThrough = WINDOW_EX_STYLE.WS_EX_LAYERED |
                    WINDOW_EX_STYLE.WS_EX_TRANSPARENT | WINDOW_EX_STYLE.WS_EX_NOACTIVATE;
                var style = (WINDOW_EX_STYLE)PInvoke.GetWindowLong(other, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE);
                if ((style & passThrough) == passThrough) continue;
                if (!PInvoke.GetWindowRect(other, out RECT rect)) return [];
                var cover = Rectangle.FromLTRB(rect.left, rect.top, rect.right, rect.bottom);
                if (cover.Contains(bounds)) return [];
                if (cover.IntersectsWith(bounds)) covers.Add(cover);
            }
            return SubtractCoveredAreas(bounds, covers);
        }

        public static Rectangle[] SubtractCoveredAreas(Rectangle bounds, IReadOnlyList<Rectangle> covers)
        {
            if (covers.Count == 0) return [new Rectangle(Point.Empty, bounds.Size)];
            using var visible = new Region(bounds);
            foreach (var cover in covers) visible.Exclude(cover);
            using var transform = new Matrix();
            transform.Translate(-bounds.Left, -bounds.Top);
            return visible.GetRegionScans(transform).Select(Rectangle.Truncate).ToArray();
        }

        public static (HWND Handle, bool IsVeyra) GetForeground(bool allowVeyra)
        {
            HWND window = PInvoke.GetForegroundWindow();
            if (window.IsNull || PInvoke.IsIconic(window) ||
                PInvoke.GetWindowThreadProcessId(window, out uint processId) == 0)
            {
                return default;
            }

            try
            {
                using var process = Process.GetProcessById((int)processId);
                string name = process.ProcessName;

                // Veyra can present fullscreen video in a separate top-level window.
                // Its title identifies the input, not the game on the console.
                if (allowVeyra && IsVeyraProcess(name)) return (window, true);

                if ((name.Equals(Diablo, StringComparison.OrdinalIgnoreCase) ||
                     (name.Equals(GeForceNow, StringComparison.OrdinalIgnoreCase) &&
                      process.MainWindowTitle.Contains("Diablo", StringComparison.OrdinalIgnoreCase))) &&
                    (HWND)process.MainWindowHandle == window)
                {
                    return (window, false);
                }
            }
            catch (ArgumentException)
            {
                // The foreground process exited between the Win32 and Process calls.
            }
            catch (InvalidOperationException)
            {
                // The process exited before its window could be inspected.
            }

            return default;
        }

        // A dashboard command is invoked with Companion itself in the foreground.
        public static HWND GetDashboardWindow(bool allowVeyra)
        {
            HWND window = FindMainWindow(Diablo);
            if (!window.IsNull || !allowVeyra) return window;
            window = FindMainWindow(VeyraPlayer);
            return window.IsNull ? FindMainWindow(Veyra) : window;
        }

        public static HWND GetDebugWindow() => FindMainWindow("firefox", "Screenshot");

        private static HWND FindMainWindow(string name, string? titlePrefix = null)
        {
            var processes = Process.GetProcessesByName(name);
            try
            {
                foreach (var process in processes)
                {
                    HWND window = (HWND)process.MainWindowHandle;
                    if (IsDisplayed(window) &&
                        (titlePrefix == null || process.MainWindowTitle.StartsWith(titlePrefix, StringComparison.Ordinal)))
                    {
                        return window;
                    }
                }
                return HWND.Null;
            }
            finally
            {
                foreach (var process in processes) process.Dispose();
            }
        }
    }
}
