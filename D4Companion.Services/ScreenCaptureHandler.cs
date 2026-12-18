using CommunityToolkit.Mvvm.Messaging;
using D4Companion.Constants;
using D4Companion.Helpers;
using D4Companion.Interfaces;
using D4Companion.Messages;
using Microsoft.Extensions.Logging;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace D4Companion.Services
{
    public class ScreenCaptureHandler : IScreenCaptureHandler
    {
        private readonly ILogger _logger;
        private readonly ISettingsManager _settingsManager;
        private readonly IScreenProcessHandler _screenProcessHandler;
        private readonly IOverlayHandler _overlayHandler;

        private Bitmap? _lockedScreen;
        private HWND _lastVeyra;
        private bool _inBackground;
        private volatile bool _veyraActive;
        private double _delayUpdateMouse = ScreenCaptureConstants.DelayMouse;
        private double _delayUpdateScreen = ScreenCaptureConstants.DefaultDelay;
        private bool _isEnabled = false;
        private bool _isSaveScreenshotRequested = false;
        private ScreenCapture _screenCapture = new ScreenCapture();
        private int _offsetTop = 0;
        private int _offsetLeft = 0;
        private System.Timers.Timer _timerDispose = new();

        // Start of Constructors region

        #region Constructors

        public ScreenCaptureHandler(ILogger<ScreenCaptureHandler> logger, ISettingsManager settingsManager,
            IScreenProcessHandler screenProcessHandler, IOverlayHandler overlayHandler)
        {
            // Init services
            _logger = logger;
            _settingsManager = settingsManager;
            _screenProcessHandler = screenProcessHandler;
            _overlayHandler = overlayHandler;

            // Init messages
            WeakReferenceMessenger.Default.Register<ApplicationLoadedMessage>(this, HandleApplicationLoadedMessage);
            WeakReferenceMessenger.Default.Register<TakeScreenshotRequestedMessage>(this, HandleScreencaptureSaveRequestedMessage);
            WeakReferenceMessenger.Default.Register<ToggleDebugLockScreencaptureKeyBindingMessage>(this, HandleToggleDebugLockScreencaptureKeyBindingMessage);
            WeakReferenceMessenger.Default.Register<ToggleOverlayMessage>(this, HandleToggleOverlayMessage);
            WeakReferenceMessenger.Default.Register<ToggleOverlayFromGUIMessage>(this, HandleToggleOverlayFromGUIMessage);

            // Init timers
            _timerDispose.Interval = 500;
            _timerDispose.Elapsed += TimerDisposeElapsed;
        }

        #endregion

        // Start of Events region

        #region Events

        #endregion

        // Start of Properties region

        #region Properties

        public bool IsEnabled { get => _isEnabled; set => _isEnabled = value; }
        public bool IsScreencaptureLocked { get; private set; }

        #endregion

        // Start of Event handlers region

        #region Event handlers

        private void HandleApplicationLoadedMessage(object recipient, ApplicationLoadedMessage message)
        {
            _ = StartMouseTask();
            _ = StartScreenTask();
        }

        private void HandleScreencaptureSaveRequestedMessage(object recipient, TakeScreenshotRequestedMessage message)
        {
            _isSaveScreenshotRequested = true;
        }

        private void HandleToggleDebugLockScreencaptureKeyBindingMessage(object recipient, ToggleDebugLockScreencaptureKeyBindingMessage message)
        {
            IsScreencaptureLocked = !IsScreencaptureLocked;
        }

        private void HandleToggleOverlayMessage(object recipient, ToggleOverlayMessage message)
        {
            var toggleOverlayMessageParams = message.Value;

            IsEnabled = toggleOverlayMessageParams.IsEnabled;
        }

        private void HandleToggleOverlayFromGUIMessage(object recipient, ToggleOverlayFromGUIMessage message)
        {
            var toggleOverlayFromGUIMessageParams = message.Value;

            IsEnabled = toggleOverlayFromGUIMessageParams.IsEnabled;
        }

        private void TimerDisposeElapsed(object? sender, System.Timers.ElapsedEventArgs e)
        {
            _timerDispose.Stop();
        }

        #endregion

        // Start of Methods region

        #region Methods

        private async Task StartScreenTask()
        {
            while (true)
            {
                await Task.Run(() =>
                {
                    try
                    {
                        UpdateScreen();
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, MethodBase.GetCurrentMethod()?.Name);
                        _delayUpdateScreen = ScreenCaptureConstants.DelayErrorShort;
                    }
                });
                await Task.Delay(TimeSpan.FromMilliseconds(_delayUpdateScreen));
            }
        }

        private async Task StartMouseTask()
        {
            while (true)
            {
                await Task.Run(() =>
                {
                    try
                    {
                        //Application.Current.Dispatcher.Invoke((Action)delegate
                        //{
                            UpdateMouse();
                        //});

                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, MethodBase.GetCurrentMethod()?.Name);
                        _delayUpdateMouse = ScreenCaptureConstants.DelayErrorShort;
                    }
                });
                await Task.Delay(TimeSpan.FromMilliseconds(_delayUpdateMouse));
            }
        }

        private void UpdateScreen()
        {
            var settings = _settingsManager.Settings;
            var (windowHandle, isVeyra) = settings.DebugMode
                ? (GameWindow.GetDebugWindow(), false)
                : GameWindow.GetCaptureTarget(settings.IsVeyraCaptureEnabled, _lastVeyra);

            using var pixels = new ScreenCapture.PhysicalPixelScope(isVeyra);
            Rectangle bounds = Rectangle.Empty;
            if (!windowHandle.IsNull && PInvoke.GetWindowRect(windowHandle, out RECT region))
                bounds = Rectangle.FromLTRB(region.left, region.top, region.right, region.bottom);

            if (isVeyra) _lastVeyra = windowHandle;
            else if (!settings.IsVeyraCaptureEnabled) _lastVeyra = HWND.Null;
            var visible = isVeyra && bounds.Width > 0 && bounds.Height > 100
                ? GameWindow.GetVisibleAreas(windowHandle, bounds, _overlayHandler.WindowHandle)
                : null;
            if (bounds.Width <= 0 || bounds.Height <= 100 || visible is { Length: 0 })
            {
                _offsetTop = 0;
                _offsetLeft = 0;
                _lockedScreen?.Dispose();
                _lockedScreen = null;
                if (_veyraActive)
                {
                    _logger.LogInformation("Veyra capture paused");
                    _veyraActive = false;
                    WeakReferenceMessenger.Default.Send(new WindowHandleUpdatedMessage(new WindowHandleUpdatedMessageParams
                    {
                        IsVeyra = true,
                        VisibleAreas = []
                    }));
                }
                WeakReferenceMessenger.Default.Send(new ScreenCaptureReadyMessage(new ScreenCaptureReadyMessageParams()));
                _delayUpdateScreen = isVeyra ? 200 : ScreenCaptureConstants.DelayErrorShort;
                return;
            }

            _offsetTop = bounds.Top;
            _offsetLeft = bounds.Left;
            _delayUpdateScreen = settings.ScreenCaptureDelay;

            bool background = isVeyra && PInvoke.GetForegroundWindow() != windowHandle;
            if (isVeyra && (!_veyraActive || _inBackground != background))
            {
                _logger.LogInformation("Veyra window detected ({Width}x{Height}), preset {Preset}, language {Language}, background {Background}, visible areas {Count}",
                    bounds.Width, bounds.Height, settings.SelectedSystemPreset, settings.SelectedAffixLanguage, background, visible!.Length);
            }
            _inBackground = background;
            if (_veyraActive != isVeyra || !IsScreencaptureLocked)
            {
                _lockedScreen?.Dispose();
                _lockedScreen = null;
            }
            _veyraActive = isVeyra;

            WeakReferenceMessenger.Default.Send(new WindowHandleUpdatedMessage(new WindowHandleUpdatedMessageParams
            {
                WindowHandle = windowHandle,
                IsVeyra = isVeyra,
                VisibleAreas = visible
            }));

            // Avoid copying another 4K frame while the previous one is still being processed.
            if (IsEnabled && (!_screenProcessHandler.IsBusy || _isSaveScreenshotRequested))
            {
                // The receiver disposes each submitted frame. Keep a separate copy for debug lock.
                var screen = _lockedScreen == null ? _screenCapture.GetScreenCapture(windowHandle, bounds, visible) : (Bitmap)_lockedScreen.Clone();
                if (IsScreencaptureLocked && _lockedScreen == null && screen != null)
                {
                    _lockedScreen = (Bitmap)screen.Clone();
                }

                if (_isSaveScreenshotRequested && screen != null)
                {
                    _isSaveScreenshotRequested = false;
                    ScreenCapture.WriteBitmapToFile($"Screenshots/{settings.SelectedSystemPreset}_{DateTime.Now.ToFileTimeUtc()}.png", screen);
                }

                WeakReferenceMessenger.Default.Send(new ScreenCaptureReadyMessage(new ScreenCaptureReadyMessageParams
                {
                    CurrentScreen = screen,
                    IsVeyra = isVeyra
                }));
            }

            if(!_timerDispose.Enabled)
            {
                GC.Collect();
                //GC.WaitForPendingFinalizers();
                //GC.Collect();

                _timerDispose.Start();
            }
        }

        private void UpdateMouse()
        {
            using var pixels = new ScreenCapture.PhysicalPixelScope(_veyraActive);
            CURSORINFO cursorInfo = new CURSORINFO();
            cursorInfo.cbSize = (uint)Marshal.SizeOf(cursorInfo);
            PInvoke.GetCursorInfo(ref cursorInfo);

            //var monitor = PInvoke.User32.MonitorFromPoint(cursorInfo.ptScreenPos, PInvoke.User32.MonitorOptions.MONITOR_DEFAULTTONEAREST);
            //var dpi = PInvoke.User32.GetDpiForMonitor(monitor, PInvoke.User32.MonitorDpiType.EFFECTIVE_DPI, out int dpiX, out int dpiY);
            var dpi = PInvoke.GetDpiForSystem();
            var dpiScaling = Math.Round(dpi / (double)96, 2);

            string mouseCoordinates = $"X: {cursorInfo.ptScreenPos.X}, Y: {cursorInfo.ptScreenPos.Y}";
            string mouseCoordinatesScaled = $"X: {(int)(cursorInfo.ptScreenPos.X / dpiScaling)}, Y: {(int)(cursorInfo.ptScreenPos.Y / dpiScaling)}";
            string mouseCoordinatesWindow = $"X: {cursorInfo.ptScreenPos.X - _offsetLeft}, Y: {cursorInfo.ptScreenPos.Y - _offsetTop}";
            string mouseCoordinatesWindowScaled = $"X: {(int)((cursorInfo.ptScreenPos.X - _offsetLeft) / dpiScaling)}, Y: {(int)((cursorInfo.ptScreenPos.Y - _offsetTop) / dpiScaling)}";

            WeakReferenceMessenger.Default.Send(new MouseUpdatedMessage(new MouseUpdatedMessageParams
            {
                CoordsMouseX = cursorInfo.ptScreenPos.X - _offsetLeft,
                CoordsMouseY = cursorInfo.ptScreenPos.Y - _offsetTop
            }));

            //_logger.LogDebug($"{MethodBase.GetCurrentMethod()?.Name}: {mouseCoordinates}");
            //_logger.LogDebug($"{MethodBase.GetCurrentMethod()?.Name}: {mouseCoordinatesScaled} (SCALED)");
            //_logger.LogDebug($"{MethodBase.GetCurrentMethod()?.Name}: {mouseCoordinatesWindow}");
            //_logger.LogDebug($"{MethodBase.GetCurrentMethod()?.Name}: {mouseCoordinatesWindowScaled} (SCALED)");

            _delayUpdateMouse = 100;
        }

        #endregion
    }
}
