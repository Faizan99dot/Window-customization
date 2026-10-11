using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Controls;
using MondClock.Models;
using MondClock.Services;
using System.Windows.Documents;

using WpfBrushes = System.Windows.Media.Brushes;
using WpfFontFamily = System.Windows.Media.FontFamily;
using WpfFontWeights = System.Windows.FontWeights;

namespace MondClock
{
    public partial class MainWindow : Window
    {
        private const int HOTKEY_TOGGLE_EDIT = 9001;
        private const int HOTKEY_EXIT = 9002;

        private AppConfig _config = null!;
        private IntPtr _hwnd;
        private DispatcherTimer? _clockTimer;
        private bool _editMode;

        // --- Manual dragging (now HWND-based, not WPF Left/Top) ---
        private bool _isDragging;
        private System.Drawing.Point _dragStartMouse;
        private int _dragStartWindowX;
        private int _dragStartWindowY;

        private string _lastRenderedTime = string.Empty;
        private string _lastRenderedDay = string.Empty;
        private string _lastRenderedDate = string.Empty;

        public MainWindow()
        {
            InitializeComponent();

            _config = ConfigService.Load();

            ApplyVisualSettings();
            StartClockTimer();

            MouseLeftButtonDown += MainWindow_MouseLeftButtonDown;
            MouseMove += MainWindow_MouseMove;
            MouseLeftButtonUp += MainWindow_MouseLeftButtonUp;

            EditModeBorder.MouseLeftButtonDown += EditModeBorder_MouseLeftButtonDown;
            EditModeBorder.MouseMove += MainWindow_MouseMove;
            EditModeBorder.MouseLeftButtonUp += MainWindow_MouseLeftButtonUp;

            Closing += MainWindow_Closing;

            StartupManager.SetStartup(_config.StartWithWindows);
        }

        // ------------------------------------------------------------
        // Native window setup
        // ------------------------------------------------------------
        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            _hwnd = new WindowInteropHelper(this).Handle;

            var source = HwndSource.FromHwnd(_hwnd);
            source?.AddHook(WndProc);

            int exStyle = NativeMethods.GetWindowLong(_hwnd, NativeMethods.GWL_EXSTYLE);
            exStyle |= NativeMethods.WS_EX_TOOLWINDOW;
            NativeMethods.SetWindowLong(_hwnd, NativeMethods.GWL_EXSTYLE, exStyle);

            ApplyClickThrough(_config.ClickThrough);

            PositionWindow();
            RegisterHotkeys();
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_HOTKEY = 0x0312;

            if (msg == WM_HOTKEY)
            {
                int id = wParam.ToInt32();

                System.Diagnostics.Debug.WriteLine($"[MondClock] WM_HOTKEY received, id={id}");

                if (id == HOTKEY_TOGGLE_EDIT)
                {
                    ToggleEditMode();
                    handled = true;
                }
                else if (id == HOTKEY_EXIT)
                {
                    Close();
                    handled = true;
                }
            }

            return IntPtr.Zero;
        }

        private void RegisterHotkeys()
        {
            const uint MOD_CONTROL = 0x0002;
            const uint MOD_ALT = 0x0001;
            const uint VK_E = 0x45;
            const uint VK_Q = 0x51;

            bool editOk = NativeMethods.RegisterHotKey(_hwnd, HOTKEY_TOGGLE_EDIT, MOD_CONTROL | MOD_ALT, VK_E);
            if (!editOk)
            {
                int err = System.Runtime.InteropServices.Marshal.GetLastWin32Error();
                System.Diagnostics.Debug.WriteLine($"[MondClock] Failed to register Ctrl+Alt+E hotkey. Win32 error: {err}");
                System.Windows.MessageBox.Show(
                    $"Could not register Ctrl+Alt+E (error {err}). Another running app is probably using this shortcut already.",
                    "MondClock hotkey registration failed");
            }

            bool exitOk = NativeMethods.RegisterHotKey(_hwnd, HOTKEY_EXIT, MOD_CONTROL | MOD_ALT, VK_Q);
            if (!exitOk)
            {
                int err = System.Runtime.InteropServices.Marshal.GetLastWin32Error();
                System.Diagnostics.Debug.WriteLine($"[MondClock] Failed to register Ctrl+Alt+Q hotkey. Win32 error: {err}");
                System.Windows.MessageBox.Show(
                    $"Could not register Ctrl+Alt+Q (error {err}). Another running app is probably using this shortcut already.",
                    "MondClock hotkey registration failed");
            }
        }

        private void UnregisterHotkeys()
        {
            NativeMethods.UnregisterHotKey(_hwnd, HOTKEY_TOGGLE_EDIT);
            NativeMethods.UnregisterHotKey(_hwnd, HOTKEY_EXIT);
        }

        // ------------------------------------------------------------
        // Visual settings / clock rendering
        // ------------------------------------------------------------
        private void ApplyVisualSettings()
        {
            Opacity = _config.Opacity;

            // Any additional per-config styling (colors, alignment, letter
            // spacing, etc.) that was previously wired up should be re-applied
            // here exactly as before — left untouched to avoid changing the
            // visual design.
        }

        private void StartClockTimer()
        {
            _clockTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(200)
            };
            _clockTimer.Tick += (s, e) => UpdateClock();
            _clockTimer.Start();

            UpdateClock();
        }

        private void UpdateClock()
        {
            DateTime now = DateTime.Now;

            string timeFormat = _config.Use24HourFormat ? "HH:mm" : "hh:mm tt";

            string day = now.ToString(_config.DayFormat);
            string date = now.ToString(_config.DateFormat);
            string time = now.ToString(timeFormat);

            if (day == _lastRenderedDay &&
                date == _lastRenderedDate &&
                time == _lastRenderedTime)
            {
                return;
            }

            _lastRenderedDay = day;
            _lastRenderedDate = date;
            _lastRenderedTime = time;

            RenderClock(day, date, time);
        }

        private void RenderClock(string day, string date, string time)
        {
            ClockText.Inlines.Clear();

            Run dayRun = new Run(day)
            {
                FontSize = 80,
                FontWeight = WpfFontWeights.Normal,
                Foreground = WpfBrushes.White
            };

            dayRun.FontFamily = new WpfFontFamily(_config.DayFontFamily);

            Run dateRun = new Run("\n" + date)
            {
                FontSize = 44.50,
                FontWeight = WpfFontWeights.SemiBold,
                FontFamily = new WpfFontFamily(_config.DateFontFamily),
                Foreground = WpfBrushes.White
            };

            Run timeRun = new Run("\n- " + time + " -")
            {
                FontSize = 44.5,
                FontWeight = WpfFontWeights.SemiBold,
                FontFamily = new WpfFontFamily(_config.TimeFontFamily),
                Foreground = WpfBrushes.White
            };

            ClockText.Inlines.Add(dayRun);
            ClockText.Inlines.Add(dateRun);
            ClockText.Inlines.Add(timeRun);
        }

        // ------------------------------------------------------------
        // Monitor / positioning
        // ------------------------------------------------------------
        private System.Windows.Forms.Screen GetConfiguredScreen()
        {
            var screens = System.Windows.Forms.Screen.AllScreens;

            if (_config.Monitor >= 0 && _config.Monitor < screens.Length)
            {
                return screens[_config.Monitor];
            }

            return System.Windows.Forms.Screen.PrimaryScreen!;
        }

        private void PositionWindow()
        {
            var screen = GetConfiguredScreen();

            int x = screen.Bounds.X + _config.X;
            int y = screen.Bounds.Y + _config.Y;

            NativeMethods.SetWindowPos(
                _hwnd,
                IntPtr.Zero,
                x,
                y,
                0,
                0,
                NativeMethods.SWP_NOSIZE |
                NativeMethods.SWP_NOZORDER |
                NativeMethods.SWP_NOACTIVATE);
        }

        private void SaveCurrentPosition()
        {
            if (!NativeMethods.GetWindowRect(_hwnd, out var rect))
            {
                return;
            }

            var screen = System.Windows.Forms.Screen.FromHandle(_hwnd);
            var screens = System.Windows.Forms.Screen.AllScreens;

            int monitorIndex = Array.IndexOf(screens, screen);
            if (monitorIndex < 0)
            {
                monitorIndex = 0;
            }

            _config.Monitor = monitorIndex;
            _config.X = rect.Left - screen.Bounds.X;
            _config.Y = rect.Top - screen.Bounds.Y;

            ConfigService.Save(_config);
        }

        // ------------------------------------------------------------
        // Click-through
        // ------------------------------------------------------------
        private void ApplyClickThrough(bool enable)
        {
            int exStyle = NativeMethods.GetWindowLong(_hwnd, NativeMethods.GWL_EXSTYLE);

            if (enable)
            {
                exStyle |= NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_NOACTIVATE;
            }
            else
            {
                exStyle &= ~(NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_NOACTIVATE);
            }

            NativeMethods.SetWindowLong(_hwnd, NativeMethods.GWL_EXSTYLE, exStyle);
        }

        // ------------------------------------------------------------
        // Edit mode
        // ------------------------------------------------------------
        private void ToggleEditMode()
        {
            _editMode = !_editMode;

            System.Diagnostics.Debug.WriteLine($"[MondClock] ToggleEditMode called, _editMode is now {_editMode}");

            if (_editMode)
            {
                ApplyClickThrough(false);

                // TEMP DIAGNOSTIC: bright, obvious highlight instead of
                // Transparent so we can visually confirm edit mode is on.
                // Revert to WpfBrushes.Transparent once dragging is confirmed working.
                EditModeBorder.Background = new SolidColorBrush(
                    System.Windows.Media.Color.FromArgb(120, 255, 0, 0));
                EditModeBorder.IsHitTestVisible = true;

                NativeMethods.SetWindowPos(
                    _hwnd,
                    NativeMethods.HWND_TOP,
                    0,
                    0,
                    0,
                    0,
                    NativeMethods.SWP_NOMOVE |
                    NativeMethods.SWP_NOSIZE |
                    NativeMethods.SWP_NOACTIVATE);
            }
            else
            {
                StopDragging();

                SaveCurrentPosition();

                EditModeBorder.Background = WpfBrushes.Transparent;
                EditModeBorder.IsHitTestVisible = false;

                ApplyClickThrough(_config.ClickThrough);
            }
        }

        // ------------------------------------------------------------
        // Dragging — FIXED to move the actual HWND via SetWindowPos
        // instead of the WPF Left/Top properties. Left/Top do nothing
        // useful here because the window's real screen position is
        // driven by native SetWindowPos calls elsewhere (PositionWindow,
        // ToggleEditMode), so WPF's own coordinate properties are not
        // the source of truth for where the HWND actually sits.
        // ------------------------------------------------------------
        private void StartDragging()
        {
            if (!_editMode)
            {
                return;
            }

            if (!NativeMethods.GetWindowRect(_hwnd, out var rect))
            {
                return;
            }

            _isDragging = true;

            _dragStartMouse = System.Windows.Forms.Cursor.Position;
            _dragStartWindowX = rect.Left;
            _dragStartWindowY = rect.Top;

            CaptureMouse();
        }

        private void MainWindow_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (!_editMode)
            {
                return;
            }

            StartDragging();

            e.Handled = true;
        }

        private void EditModeBorder_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (!_editMode)
            {
                return;
            }

            StartDragging();

            e.Handled = true;
        }

        private void MainWindow_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (!_editMode || !_isDragging)
            {
                return;
            }

            System.Drawing.Point currentMouse = System.Windows.Forms.Cursor.Position;

            int deltaX = currentMouse.X - _dragStartMouse.X;
            int deltaY = currentMouse.Y - _dragStartMouse.Y;

            int newX = _dragStartWindowX + deltaX;
            int newY = _dragStartWindowY + deltaY;

            NativeMethods.SetWindowPos(
                _hwnd,
                IntPtr.Zero,
                newX,
                newY,
                0,
                0,
                NativeMethods.SWP_NOSIZE |
                NativeMethods.SWP_NOZORDER |
                NativeMethods.SWP_NOACTIVATE);
        }

        private void MainWindow_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            StopDragging();

            e.Handled = true;
        }

        private void StopDragging()
        {
            if (!_isDragging)
            {
                return;
            }

            _isDragging = false;

            ReleaseMouseCapture();

            SaveCurrentPosition();
        }

        // ------------------------------------------------------------
        // Shutdown
        // ------------------------------------------------------------
        private void MainWindow_Closing(object? sender, CancelEventArgs e)
        {
            _clockTimer?.Stop();
            UnregisterHotkeys();
        }
    }
}
