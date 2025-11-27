using NAudio.CoreAudioApi;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Drawing; // For Icon handling
using System.Drawing.Imaging;

namespace SwitchMosaic
{
    public partial class MainWindow : Window
    {
        private const string CONFIG_PATH = "shortcuts.json";

        private List<AppShortcut> shortcuts = new();
        private readonly MMDeviceEnumerator enumerator = new();
        private readonly MMDevice device;

        // FIX: Fields made nullable to resolve build warnings.
        private DispatcherTimer? clockTimer;
        private DispatcherTimer? statsTimer;
        private PerformanceCounter? cpuCounter;
        private PerformanceCounter? ramCounter;

        public MainWindow()
        {
            InitializeComponent();
            device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);

            InitializeSystemCounters();
            InitializeTimers();

            LoadShortcuts();
            BuildButtons();
        }

        private void InitializeSystemCounters()
        {
            cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
            ramCounter = new PerformanceCounter("Memory", "Available MBytes");
        }

        private void InitializeTimers()
        {
            clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            clockTimer.Tick += UpdateClock;
            clockTimer.Start();

            statsTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            statsTimer.Tick += UpdateSystemStats;
            statsTimer.Start();
        }

        private void UpdateClock(object? sender, EventArgs e)
        {
            TimeTextBlock.Text = DateTime.Now.ToString("h:mm tt");
            DateTextBlock.Text = DateTime.Now.ToString("dd/MM/yyyy");
            DayTextBlock.Text = DateTime.Now.ToString("dddd");
        }

        private void UpdateSystemStats(object? sender, EventArgs e)
        {
            // FIX: Added null-checks for safety.
            if (cpuCounter == null || ramCounter == null) return;

            float cpuUsage = cpuCounter.NextValue();
            float ramAvailable = ramCounter.NextValue();

            CpuTextBlock.Text = $"{Math.Round(cpuUsage)}%";
            RamTextBlock.Text = $"{ramAvailable:N0} MB";
            FanTextBlock.Text = "N/A";
        }

        private void LoadShortcuts()
        {
            if (File.Exists(CONFIG_PATH))
            {
                shortcuts = JsonConvert.DeserializeObject<List<AppShortcut>>(File.ReadAllText(CONFIG_PATH)) ?? new List<AppShortcut>();
            }
            else
            {
                shortcuts = new()
                {
                    new AppShortcut { Name = "Mute", Category = "System", Style = "Circle" },
                    new AppShortcut { Name = "Discord", Path = @"C:\Users\YourUser\AppData\Local\Discord\Update.exe", Category = "System", Style = "RoundedRect" },
                    new AppShortcut { Name = "Play", Category = "Media", Style = "Circle" },
                    new AppShortcut { Name = "AppleMusic", StoreAppId = "AppleInc.AppleMusic_zx03kxexxbjvj!App", Category = "App", Style = "RoundedRect" },
                };
                SaveShortcuts();
            }
        }

        private void SaveShortcuts()
        {
            File.WriteAllText(CONFIG_PATH, JsonConvert.SerializeObject(shortcuts, Formatting.Indented));
        }

        private void BuildButtons()
        {
            SystemControlsPanel.Children.Clear();
            MediaControlsPanel.Children.Clear();
            AppShortcutPanel.Children.Clear();

            foreach (var sc in shortcuts)
            {
                var btn = new Button
                {
                    Style = sc.Style == "Circle" ? (Style)FindResource("CircleButton") : (Style)FindResource("RoundedRectButton"),
                    Tag = sc
                };
                var img = new System.Windows.Controls.Image { Width = 48, Height = 48, Stretch = Stretch.Uniform };
                img.Source = GetAppIcon(sc);
                btn.Content = img;
                btn.Click += (s, e) => LaunchApp(sc);
                switch (sc.Category)
                {
                    case "System": SystemControlsPanel.Children.Add(btn); break;
                    case "Media": MediaControlsPanel.Children.Add(btn); break;
                    case "App": AppShortcutPanel.Children.Add(btn); break;
                }
            }
        }

        private void LaunchApp(AppShortcut sc)
        {
            try
            {
                if (sc.Name == "Mute")
                {
                    device.AudioEndpointVolume.Mute = !device.AudioEndpointVolume.Mute;
                    return;
                }
                if (!string.IsNullOrWhiteSpace(sc.StoreAppId))
                {
                    Process.Start(new ProcessStartInfo($"shell:AppsFolder\\{sc.StoreAppId}") { UseShellExecute = true });
                }
                else if (!string.IsNullOrWhiteSpace(sc.Path) && File.Exists(sc.Path))
                {
                    Process.Start(sc.Path);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to perform action for '{sc.Name}': {ex.Message}");
            }
        }

        private ImageSource? GetAppIcon(AppShortcut sc)
        {
            try
            {
                if (sc.Name == "Mute")
                {
                    return new BitmapImage(new Uri("pack://application:,,,/Resources/mic.png"));
                }
                if (!string.IsNullOrWhiteSpace(sc.Path) && File.Exists(sc.Path))
                {
                    // FIX: Changed ImageSource.ExtractAssociatedIcon to Icon.ExtractAssociatedIcon
                    using Icon? icon = System.Drawing.Icon.ExtractAssociatedIcon(sc.Path);
                    if (icon != null)
                    {
                        using var bmp = icon.ToBitmap();
                        using var ms = new MemoryStream();
                        bmp.Save(ms, ImageFormat.Png);
                        ms.Seek(0, SeekOrigin.Begin);
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.StreamSource = ms;
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.EndInit();
                        bitmap.Freeze();
                        return bitmap;
                    }
                }
                else if (sc.Name == "AppleMusic")
                {
                    return new BitmapImage(new Uri("pack://application:,,,/Resources/apple_music.png"));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading icon for {sc.Name}: {ex.Message}");
            }
            return null;
        }

        private void SystemSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (device != null)
            {
                device.AudioEndpointVolume.MasterVolumeLevelScalar = (float)(SystemSlider.Value / 100.0);
            }
        }

        public class AppShortcut
        {
            public string Name { get; set; } = string.Empty;
            public string? Path { get; set; }
            public string? StoreAppId { get; set; }
            public string Category { get; set; } = "App";
            public string Style { get; set; } = "RoundedRect";
        }
    }
}