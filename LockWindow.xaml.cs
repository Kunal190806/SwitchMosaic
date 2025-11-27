using Microsoft.Win32;
using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace SwitchMosaic
{
    public partial class LockWindow : Window
    {
        private Point dragStart;

        public LockWindow()
        {
            InitializeComponent();
            LoadWallpaper();
            StartClock();
            DragArea.MouseDown += DragStart;
            DragArea.MouseMove += DragMove;
        }

        private void LoadWallpaper()
        {
            try
            {
                string key = @"Control Panel\Desktop";
                using var reg = Registry.CurrentUser.OpenSubKey(key);
                string? path = reg?.GetValue("WallPaper") as string;

                if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(path);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    bitmap.Freeze(); // Improves performance for WPF UI binding

                    DataContext = new { DesktopWallpaper = bitmap };
                }
                else
                {
                    // Optional: Use fallback image
                    Console.WriteLine("Wallpaper not found. You can set a fallback wallpaper here.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error loading wallpaper: " + ex.Message);
            }
        }

        private void StartClock()
        {
            DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(1) };
            timer.Tick += (s, e) => TimeBlock.Text = DateTime.Now.ToString("HH:mm");
            timer.Start();
        }

        private void DragStart(object s, MouseButtonEventArgs e)
        {
            dragStart = e.GetPosition(this);
        }

        private void DragMove(object s, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                var pos = e.GetPosition(this);
                if (dragStart.Y - pos.Y > 100)
                {
                    Unlock();
                }
            }
        }

        private void Unlock()
        {
            this.Close();
        }
    }
}
