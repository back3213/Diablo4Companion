using CommunityToolkit.Mvvm.Messaging;
using D4Companion.Entities;
using D4Companion.Helpers;
using D4Companion.Interfaces;
using D4Companion.Messages;
using D4Companion.Services;
using Microsoft.Extensions.Logging.Abstractions;
using System.Drawing;
using System.Text.Json;

namespace D4Companion.Tests
{
    [NonParallelizable]
    public class VeyraTests
    {
        [TestCase("Veyra", true)]
        [TestCase("VEyRa_QML_UI", true)]
        [TestCase("veyra_update_worker", false)]
        [TestCase("veyra_frame_analyzer", false)]
        [TestCase("Diablo IV", false)]
        [TestCase("GeForceNOW", false)]
        public void OnlyPlayerProcessesAreRecognized(string processName, bool expected)
        {
            Assert.That(GameWindow.IsVeyraProcess(processName), Is.EqualTo(expected));
        }

        [Test]
        public void VeyraCaptureRequiresOptIn()
        {
            var defaults = new SettingsD4();
            Assert.That(defaults.IsVeyraCaptureEnabled, Is.False);
            Assert.That(defaults.IsVeyraOverlayEnabled, Is.False);
        }

        [Test]
        public void WindowOnAnotherMonitorDoesNotHideTheStream()
        {
            var bounds = new Rectangle(-3840, 0, 3840, 2160);
            var areas = GameWindow.SubtractCoveredAreas(bounds, [new Rectangle(0, 0, 1920, 1080)]);
            Assert.That(areas, Is.EqualTo(new[] { new Rectangle(0, 0, 3840, 2160) }));
        }

        [Test]
        public void OverlappingWindowsOnlyMaskTheCoveredPixels()
        {
            var bounds = new Rectangle(-120, 45, 200, 100);
            Rectangle[] covers = [new Rectangle(-100, 45, 60, 60), new Rectangle(-70, 75, 90, 100)];
            var visible = GameWindow.SubtractCoveredAreas(bounds, covers);
            for (int y = 0; y < bounds.Height; y++)
            for (int x = 0; x < bounds.Width; x++)
            {
                bool hidden = covers.Any(r => r.Contains(bounds.Left + x, bounds.Top + y));
                if (visible.Count(r => r.Contains(x, y)) != (hidden ? 0 : 1))
                    Assert.Fail($"Invalid coverage at ({x}, {y})");
            }
        }

        [Test]
        public void FullyCoveredStreamHasNoCaptureOrDrawingArea()
        {
            var bounds = new Rectangle(0, 0, 3840, 2160);
            var areas = GameWindow.SubtractCoveredAreas(bounds,
                [new Rectangle(0, 0, 1920, 2160), new Rectangle(1920, 0, 1920, 2160)]);
            Assert.That(areas, Is.Empty);
        }

        [Test, Explicit("Run with Veyra visible behind an unrelated foreground window.")]
        public void LiveVeyraWindowInBackground()
        {
            Assert.That(GameWindow.GetForeground(true).Handle.IsNull, Is.True);
            Assert.That(GameWindow.GetCaptureTarget(false, default).Handle.IsNull, Is.True);
            var (window, isVeyra) = GameWindow.GetCaptureTarget(true, default);
            Assert.That(isVeyra, Is.True);
            Assert.That(window.IsNull, Is.False);
            Assert.That(GameWindow.GetCaptureTarget(false, window).Handle.IsNull, Is.True);
            Assert.That(GameWindow.GetCaptureTarget(true, window).Handle, Is.EqualTo(window));
        }

        private sealed class TestSettings : ISettingsManager
        {
            public SettingsD4 Settings { get; } = new() { SelectedAffixLanguage = "koKR" };
            public void LoadSettings() { }
            public void SaveSettings() { }
        }

        [Test]
        public void HiddenOverlayDoesNotToggleWhenPointerStaysInCorner()
        {
            var menu = new OverlayMenuItem(new TestSettings()) { Width = 50, Height = 50, IsLocked = true };
            var corner = new MouseUpdatedMessageParams();
            menu.UpdateHover(corner, true);
            Assert.That(menu.LockWatch.IsRunning, Is.True);
            menu.UpdateHover(corner, false);
            Assert.That(menu.LockWatch.IsRunning, Is.False);
            Assert.That(menu.LockWatch.ElapsedMilliseconds, Is.Zero);
            Assert.That(menu.IsLocked, Is.True);
            Assert.That(menu.IsVisible, Is.False);
        }

        [Test]
        public void KoreanPowerAndAffixValues()
        {
            var ocr = new OcrHandler(NullLogger<OcrHandler>.Instance, new TestSettings());
            var affixes = JsonSerializer.Deserialize<List<AffixInfo>>(File.ReadAllText("Data/Affixes.koKR.json"))!;
            const string header = "희귀 가슴 방어구\n아이템 위력 579";
            Assert.That(ocr.ConvertToPower(header).TextClean, Is.EqualTo("579"));
            Assert.That(ocr.ConvertToPower("아이템 위력 1,024").TextClean, Is.EqualTo("1024"));
            Assert.That(ocr.ConvertToPower("방어도 1,520").TextClean, Is.Empty);
            Assert.That(ocr.ConvertToItemType(header).TypeId, Is.EqualTo("chest"));
            Assert.That(ocr.ConvertToItemType(header).Rarity, Is.EqualTo("Rare"));
            const string legendary = "전설 장갑\n아이템 위력 730";
            Assert.That(ocr.ConvertToItemType(legendary).TypeId, Is.EqualTo("gloves"));
            Assert.That(ocr.ConvertToItemType(legendary).Rarity, Is.EqualTo("Legendary"));
            Assert.That(ocr.ConvertToPower(legendary).TextClean, Is.EqualTo("730"));

            void Check(string line, string description, double value)
            {
                var result = ocr.ConvertToAffix(line);
                Assert.That(result.AffixId, Is.EqualTo(affixes.Single(a => a.DescriptionClean == description).IdName));
                Assert.That(result.TextValue, Is.EqualTo(value));
            }
            Check("최대 생명력 +128 [116 - 175]", "최대 생명력", 128);
            Check("처치 시 생명력 회복 +24 +[20 - 31]", "처치 시 생명력 회복", 24);
            Check("보강 재생량 +5.5% [3.0 - 8.0]%", "보강 재생량", 5.5);
            Check("저항 +1,224 독 [800 - 1,400]", "독 저항", 1224);
            Check("지능 +72 +[70 - 84]", "지능", 72);
            Check("보호막 생성량 +5.5% [5.0 - 10.0]%", "보호막 생성량", 5.5);
            Check("재사용 대기시간 감소 4.5% [4.0 - 5.0]%", "재사용 대기시간 감소", 4.5);
        }

        private static AffixPreset ReadKeepTarget() =>
            JsonSerializer.Deserialize<AffixPreset>(File.ReadAllText("Data/MinionsEndgame.json"))!;

        private static SettingsD4 KeepSettings(AffixPreset target) => new()
        {
            SelectedAffixPreset = "S16 초반 - 소환 강령 (Maxroll)",
            VeyraKeepPreset = target.Name,
            IsVeyraCaptureEnabled = true,
            IsUniqueDetectionEnabled = true
        };

        [TestCase("gloves", "Gloves_Unique_Necro_102")]
        [TestCase("helm", "Helm_Unique_Necro_101")]
        [TestCase("pants", "Pants_Unique_Necro_100")]
        [TestCase("weapon", "2HScythe_Unique_Necro_100")]
        public void KeepTargetUniqueFromKoreanPower(string slot, string id)
        {
            var target = ReadKeepTarget();
            var settings = KeepSettings(target);
            var ocr = new OcrHandler(NullLogger<OcrHandler>.Instance, new TestSettings());
            var uniques = JsonSerializer.Deserialize<List<UniqueInfo>>(File.ReadAllText("Data/Uniques.koKR.json"))!;
            var item = new ItemTooltipDescriptor
            {
                ItemType = slot, IsUniqueItem = true,
                OcrResultAspect = ocr.ConvertToUnique(uniques.Single(u => u.IdName == id).DescriptionClean)
            };
            Assert.That(item.OcrResultAspect.AffixId, Is.EqualTo(id));
            Assert.That(VeyraKeepRecommendation.Evaluate(item, settings, [target]), Is.EqualTo(target.Name));
            item.OcrResultAspect.TextClean = "  ";
            Assert.That(VeyraKeepRecommendation.Evaluate(item, settings, [target]), Is.Empty);
        }

        [Test]
        public void KeepThreeDistinctKoreanRollsOnTheRightSlot()
        {
            var target = ReadKeepTarget();
            var settings = KeepSettings(target);
            var ocr = new OcrHandler(NullLogger<OcrHandler>.Instance, new TestSettings());
            var item = new ItemTooltipDescriptor { ItemType = "chest" };
            void Add(string text, string type = "normal")
            {
                item.OcrResultAffixes.Add(new() { AreaIndex = item.ItemAffixAreas.Count, OcrResult = ocr.ConvertToAffix(text) });
                item.ItemAffixAreas.Add(new() { AffixType = type });
            }
            string Evaluate() => VeyraKeepRecommendation.Evaluate(item, settings, [target]);
            Add("지능 +72");
            Add("최대 생명력 +583");
            Add("최대 생명력 +128");
            Add("방어도 +548", "tempered");
            Assert.That(Evaluate(), Is.Empty);
            Add("방어도 +548", "greater");
            Assert.That(Evaluate(), Is.EqualTo(target.Name));
            Assert.That(settings.SelectedAffixPreset, Does.Contain("초반"));
            item.ItemType = "gloves";
            Assert.That(Evaluate(), Is.Empty);
            item.ItemType = "chest";
            item.IsUniqueItem = true;
            item.OcrResultAspect = new() { AffixId = "Other", TextClean = "다른 고유 효과" };
            Assert.That(Evaluate(), Is.Empty);
            item.IsUniqueItem = false;
            settings.IsMultiBuildModeEnabled = true;
            Assert.That(Evaluate(), Is.Empty);
            settings.IsMultiBuildModeEnabled = false;
            settings.SelectedAffixPreset = target.Name;
            Assert.That(Evaluate(), Is.Empty);
            settings.SelectedAffixPreset = "Starter";
            settings.VeyraKeepPreset = "";
            Assert.That(Evaluate(), Is.Empty);
        }

        [TestCase(true, false, 1.0, true)]
        [TestCase(true, false, 0.95, true)]
        [TestCase(true, true, 1.0, false)]
        [TestCase(false, false, 1.0, false)]
        public async Task ControllerPromptAwayFromMouse(bool isVeyra, bool selectOnlyX, double scale, bool shouldMatch)
        {
            // The real managers use relative paths for settings and preset images.
            string originalDirectory = Environment.CurrentDirectory;
            var directory = Directory.CreateTempSubdirectory();
            var messenger = WeakReferenceMessenger.Default;
            ScreenProcessHandler? processor = null;
            SystemPresetManager? presets = null;
            try
            {
                Environment.CurrentDirectory = directory.FullName;
                string source = Path.Combine(TestContext.CurrentContext.TestDirectory, "Images", "2160p_Veyra");
                const string target = "Images/2160p_Veyra";
                Directory.CreateDirectory($"{target}/Tooltips");
                foreach (var path in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
                    File.Copy(path, Path.Combine(target, Path.GetRelativePath(source, path)));
                var defaults = JsonSerializer.Deserialize<SystemPresetDefaults>(File.ReadAllText($"{target}/config.json"))!;
                var settings = new SettingsManager();
                settings.Settings.SelectedSystemPreset = "2160p_Veyra";
                settings.Settings.SelectedAffixLanguage = "koKR";
                settings.Settings.TooltipWidth = defaults.TooltipWidth;
                settings.Settings.ThresholdMin = defaults.ThresholdMin;
                settings.Settings.IsVeyraCaptureEnabled = true;
                presets = new SystemPresetManager(NullLogger<SystemPresetManager>.Instance, null!, settings);
                if (selectOnlyX) presets.AddController("tooltip_gc_x.png");

                // Only the prompt is present. There are no affixes to OCR or trade.
                processor = new ScreenProcessHandler(NullLogger<ScreenProcessHandler>.Instance, null!, null!, settings, presets, null!)
                {
                    IsEnabled = true
                };
                var received = new TaskCompletionSource<ItemTooltipDescriptor>(TaskCreationOptions.RunContinuationsAsynchronously);
                messenger.Register<TooltipDataReadyMessage>(this, (_, message) => received.TrySetResult(message.Value.Tooltip));
                var frame = new Bitmap(3840, 2160);
                using (var graphics = Graphics.FromImage(frame))
                using (var prompt = new Bitmap($"{target}/Tooltips/tooltip_gc_square.png"))
                {
                    graphics.Clear(Color.Black);
                    // Use pixel dimensions explicitly so the PNG's DPI metadata cannot scale it.
                    graphics.DrawImage(prompt, 2500, 1600, (int)Math.Round(prompt.Width * scale), (int)Math.Round(prompt.Height * scale));
                }
                messenger.Send(new ScreenCaptureReadyMessage(new ScreenCaptureReadyMessageParams
                {
                    CurrentScreen = frame,
                    IsVeyra = isVeyra
                }));
                var tooltip = await received.Task.WaitAsync(TimeSpan.FromSeconds(15));
                Assert.That(tooltip.Location, Is.EqualTo(shouldMatch ? new Rectangle(2500, 0, 750, 1600) : Rectangle.Empty));
                Assert.That(settings.Settings.ControllerMode, Is.False);
                Assert.That(presets.ControllerConfig, Has.Count.EqualTo(selectOnlyX ? 1 : 0));
            }
            finally
            {
                messenger.UnregisterAll(this);
                if (processor != null) messenger.UnregisterAll(processor);
                if (presets != null) messenger.UnregisterAll(presets);
                Environment.CurrentDirectory = originalDirectory;
                directory.Delete(recursive: true);
            }
        }

        [Test, Explicit("Run with Veyra open and in the foreground on an interactive Windows desktop.")]
        public void LiveVeyraWindow()
        {
            Assert.That(GameWindow.GetForeground(false).Handle.IsNull, Is.True);
            var (window, isVeyra) = GameWindow.GetForeground(true);
            Assert.That(isVeyra, Is.True);
            Assert.That(GameWindow.GetDashboardWindow(true).IsNull, Is.False);
            using var pixels = new ScreenCapture.PhysicalPixelScope(isVeyra);
            using var frame = new ScreenCapture().GetScreenCapture(window);
            Assert.That(frame, Is.Not.Null);
            TestContext.Out.WriteLine($"Veyra capture: {frame!.Width} x {frame.Height}");
            var colors = new HashSet<int>();
            for (int y = 0; y < frame.Height; y += 32)
            for (int x = 0; x < frame.Width; x += 32)
                colors.Add(frame.GetPixel(x, y).ToArgb());
            Assert.That(colors.Count, Is.GreaterThan(1), "Veyra returned a blank frame.");
        }
    }
}
