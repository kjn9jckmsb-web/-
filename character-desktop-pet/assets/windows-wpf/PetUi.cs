using System;
using System.Globalization;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace CharacterDesktopPet
{
    internal sealed class PetSpeechBubble
    {
        private static readonly Brush Ink = new SolidColorBrush(PetTheme.Ink);
        private static readonly Brush Hint = new SolidColorBrush(PetTheme.Muted);
        private static readonly Geometry EmblemShape = Geometry.Parse(PetTheme.Emblem);
        private readonly Popup popup;
        private readonly DispatcherTimer timeout;
        private readonly Grid surface;
        private readonly StackPanel text;
        private readonly Path emblem;
        private readonly TextBlock reply;
        private readonly TextBlock date;
        private readonly TextBlock weather;
        private readonly TextBlock attribution;
        private readonly StackPanel weatherDetails;
        private int messageId;

        internal PetSpeechBubble(FrameworkElement pet)
        {
            reply = new TextBlock { Foreground = Ink, FontSize = 16, TextWrapping = TextWrapping.Wrap, LineHeight = 23,
                LineStackingStrategy = LineStackingStrategy.BlockLineHeight, TextAlignment = TextAlignment.Center };
            date = new TextBlock { Foreground = Hint, FontSize = 12, Margin = new Thickness(0, 0, 0, 3) };
            weather = new TextBlock { Foreground = Ink, FontSize = 13, TextWrapping = TextWrapping.Wrap };
            weatherDetails = new StackPanel { Margin = new Thickness(0, 9, 0, 0), Visibility = Visibility.Collapsed };
            weatherDetails.Children.Add(date);
            weatherDetails.Children.Add(weather);
            attribution = new TextBlock { Text = "天气数据 · Open-Meteo", Foreground = Hint, FontSize = 10,
                Margin = new Thickness(0, 4, 0, 0) };
            weatherDetails.Children.Add(attribution);
            foreach (TextBlock detail in weatherDetails.Children) detail.TextAlignment = TextAlignment.Center;

            text = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            text.Children.Add(reply);
            text.Children.Add(weatherDetails);
            surface = new Grid
            {
                Margin = new Thickness(8), IsHitTestVisible = false,
                Effect = new DropShadowEffect { BlurRadius = 14, ShadowDepth = 2, Opacity = .25, Color = Color.FromRgb(41, 35, 82) }
            };
            surface.Children.Add(new Ellipse
            {
                Fill = Brushes.White, Stroke = new SolidColorBrush(PetTheme.Rule), StrokeThickness = 1
            });
            emblem = CreateEmblem(new SolidColorBrush(PetTheme.Accent), .25);
            emblem.HorizontalAlignment = HorizontalAlignment.Left;
            emblem.VerticalAlignment = VerticalAlignment.Top;
            surface.Children.Add(emblem);
            surface.Children.Add(text);
            popup = new Popup
            {
                Child = surface, PlacementTarget = pet, Placement = PlacementMode.Custom,
                CustomPopupPlacementCallback = PlaceBubble, AllowsTransparency = true,
                StaysOpen = true, IsHitTestVisible = false, Focusable = false
            };
            timeout = new DispatcherTimer();
            timeout.Tick += (sender, args) => Hide();
        }

        internal static Path CreateEmblem(Brush color, double opacity)
        {
            return new Path { Data = EmblemShape, Fill = color, Opacity = opacity,
                Width = 22, Height = 15, Stretch = Stretch.Uniform };
        }

        private static CustomPopupPlacement[] PlaceBubble(Size bubble, Size pet, Point offset)
        {
            double centered = (pet.Width - bubble.Width) / 2;
            return new[]
            {
                new CustomPopupPlacement(new Point(centered, -bubble.Height + 5), PopupPrimaryAxis.Horizontal),
                new CustomPopupPlacement(new Point(centered, pet.Height - 5), PopupPrimaryAxis.Horizontal),
                new CustomPopupPlacement(new Point(pet.Width + 5, 0), PopupPrimaryAxis.Vertical),
                new CustomPopupPlacement(new Point(-bubble.Width - 5, 0), PopupPrimaryAxis.Vertical),
                new CustomPopupPlacement(new Point(Math.Max(6, pet.Width - bubble.Width - 10), 4), PopupPrimaryAxis.Horizontal)
            };
        }

        internal int Show(string line, DateTime? weatherTime, WeatherCity city)
        {
            bool round = weatherTime.HasValue;
            reply.Text = line;
            weatherDetails.Visibility = round ? Visibility.Visible : Visibility.Collapsed;
            if (round)
            {
                date.Text = weatherTime.Value.ToString("M月d日 dddd  HH:mm", CultureInfo.GetCultureInfo("zh-CN"));
                weather.Text = city.IsConfigured ? city.Name + " · 正在查询天气…" : "可在右键设置里选择天气城市";
                attribution.Visibility = city.IsConfigured ? Visibility.Visible : Visibility.Collapsed;
            }
            SizeBubble(round);
            popup.IsOpen = true;
            ArmTimer(round ? 10 : 6);
            return ++messageId;
        }

        internal void SetWeather(int id, string line)
        {
            if (id != messageId || !popup.IsOpen || weatherDetails.Visibility != Visibility.Visible) return;
            weather.Text = line;
            ArmTimer(7);
        }

        internal void Hide()
        {
            timeout.Stop();
            popup.IsOpen = false;
            weatherDetails.Visibility = Visibility.Collapsed;
        }

        private void SizeBubble(bool round)
        {
            if (round)
            {
                surface.Width = surface.Height = 214;
                text.Width = 160;
                text.Margin = new Thickness(0, 14, 0, 0);
                emblem.Width = 32;
                emblem.Height = 22;
                emblem.Margin = new Thickness(43, 37, 0, 0);
                return;
            }
            var typeface = new Typeface(reply.FontFamily, reply.FontStyle, reply.FontWeight, reply.FontStretch);
            var copySize = new FormattedText(reply.Text, CultureInfo.CurrentUICulture, reply.FlowDirection, typeface,
                reply.FontSize, Ink, VisualTreeHelper.GetDpi(popup.PlacementTarget).PixelsPerDip)
            { MaxTextWidth = 205, LineHeight = reply.LineHeight };
            surface.Width = Math.Max(154, Math.Ceiling(copySize.Width) + 64);
            surface.Height = Math.Max(64, Math.Ceiling(copySize.Height) + 33);
            text.Width = surface.Width - 56;
            text.Margin = new Thickness(8, 5, 0, 0);
            emblem.Width = 25;
            emblem.Height = 17;
            emblem.Margin = new Thickness(surface.Width * .18, surface.Height * .18, 0, 0);
        }

        private void ArmTimer(int seconds)
        {
            timeout.Stop();
            timeout.Interval = TimeSpan.FromSeconds(seconds);
            timeout.Start();
        }
    }

    internal static class PetDialogs
    {
        internal static int? ChangeSize(Window owner, int current)
        {
            StackPanel panel;
            Window dialog = Create(owner, "更改大小体型", out panel);
            var slider = new Slider { Minimum = PetPreferences.MinimumSize, Maximum = PetPreferences.MaximumSize,
                Value = current, TickFrequency = 1, IsSnapToTickEnabled = true, Margin = new Thickness(0, 5, 0, 13) };
            panel.Children.Add(new TextBlock { Text = "桌宠缩放（10%～500%）" });
            panel.Children.Add(slider);
            var number = new TextBox { Text = current.ToString(CultureInfo.InvariantCulture), MaxLength = 4,
                Padding = new Thickness(7, 4, 7, 4), Width = 99, HorizontalAlignment = HorizontalAlignment.Left };
            panel.Children.Add(number);
            slider.ValueChanged += (sender, args) => number.Text = ((int)slider.Value).ToString(CultureInfo.InvariantCulture);
            var status = AddStatus(panel);
            Button apply = AddButtons(panel, "应用");
            int result = current;
            apply.Click += (sender, args) =>
            {
                if (!int.TryParse(number.Text.Trim().TrimEnd('%'), out result)
                    || result < PetPreferences.MinimumSize || result > PetPreferences.MaximumSize)
                {
                    status.Text = "请输入 10 到 500 之间的整数。";
                    return;
                }
                dialog.DialogResult = true;
            };
            return dialog.ShowDialog() == true ? (int?)result : null;
        }

        internal static WeatherCity ChangeCity(Window owner, WeatherCity current)
        {
            StackPanel panel;
            Window dialog = Create(owner, "天气城市", out panel);
            panel.Children.Add(new TextBlock { Text = "输入城市名称，可附加省份以区分同名城市。", TextWrapping = TextWrapping.Wrap });
            var name = new TextBox { Text = current.Name, MaxLength = 70, Margin = new Thickness(0, 10, 0, 0),
                Padding = new Thickness(7, 4, 7, 4) };
            panel.Children.Add(name);
            var status = AddStatus(panel);
            Button apply = AddButtons(panel, "应用");
            WeatherCity result = null;
            bool closed = false;
            dialog.Closed += (sender, args) => closed = true;
            apply.Click += async (sender, args) =>
            {
                if (name.Text.Trim().Length < 2)
                {
                    status.Text = "请输入至少两个字符。";
                    return;
                }
                apply.IsEnabled = false;
                status.Text = "正在查询城市…";
                try
                {
                    result = await PetWeather.FindCityAsync(name.Text);
                    if (closed) return;
                    if (result != null) dialog.DialogResult = true;
                    else status.Text = "没找到这个城市。试试城市拼音或加上省份。";
                }
                catch (HttpRequestException) { status.Text = "无法查询城市，请稍后再试。"; }
                catch (TaskCanceledException) { status.Text = "查询城市超时，请稍后再试。"; }
                catch (ArgumentException) { status.Text = "无法识别城市，请检查名称。"; }
                catch (InvalidOperationException) { status.Text = "无法查询城市，请稍后再试。"; }
                finally { if (!closed) apply.IsEnabled = true; }
            };
            return dialog.ShowDialog() == true ? result : null;
        }

        private static Window Create(Window owner, string title, out StackPanel panel)
        {
            panel = new StackPanel { Margin = new Thickness(20), Background = Brushes.White };
            return new Window
            {
                Owner = owner, Title = title, Content = panel, Width = 330, SizeToContent = SizeToContent.Height,
                ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterScreen,
                ShowInTaskbar = false, Background = Brushes.White, Foreground = new SolidColorBrush(PetTheme.Ink),
                FontSize = 13, Topmost = true
            };
        }

        private static TextBlock AddStatus(StackPanel panel)
        {
            var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0),
                Foreground = new SolidColorBrush(Color.FromRgb(89, 91, 137)) };
            panel.Children.Add(status);
            return status;
        }

        private static Button AddButtons(StackPanel panel, string action)
        {
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 13, 0, 0) };
            buttons.Children.Add(new Button { Content = "取消", IsCancel = true, MinWidth = 65, Padding = new Thickness(7, 4, 7, 4) });
            var apply = new Button { Content = action, IsDefault = true, MinWidth = 65,
                Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(7, 4, 7, 4) };
            buttons.Children.Add(apply);
            panel.Children.Add(buttons);
            return apply;
        }
    }
}
