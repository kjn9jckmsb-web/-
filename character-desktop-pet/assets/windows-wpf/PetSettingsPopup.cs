using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace CharacterDesktopPet
{
    internal sealed class PetSettingsPopup
    {
        private static readonly Brush Ink = Paint(PetTheme.Ink);
        private static readonly Brush Hint = Paint(PetTheme.Muted);
        private static readonly Brush Accent = Paint(PetTheme.Accent);
        private static readonly Brush Rule = Paint(PetTheme.Rule);
        private static readonly Brush ExitInk = Paint(Color.FromRgb(151, 61, 88));
        private static readonly ControlTemplate CheckTemplate = ThemedTemplate(@"
<ControlTemplate xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
 xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"" TargetType=""CheckBox"">
    <Border x:Name=""row"" Padding=""10,9"" Background=""Transparent"" CornerRadius=""9"">
        <Grid>
            <Grid.ColumnDefinitions>
                <ColumnDefinition Width=""28""/>
                <ColumnDefinition Width=""*""/>
            </Grid.ColumnDefinitions>
            <Grid Width=""18"" Height=""18"" HorizontalAlignment=""Left"" VerticalAlignment=""Center"">
                <Border x:Name=""box"" BorderThickness=""1.2"" CornerRadius=""3"" BorderBrush=""#A59CBD"" Background=""White"" />
                <Path x:Name=""tick"" Width=""10"" Height=""8"" Stretch=""Uniform"" Data=""M0,3.7 L3.4,7 L10,0""
                      Stroke=""White"" StrokeThickness=""1.7"" StrokeStartLineCap=""Round"" StrokeEndLineCap=""Round""
                      StrokeLineJoin=""Round"" HorizontalAlignment=""Center"" VerticalAlignment=""Center"" Visibility=""Collapsed"" />
            </Grid>
            <ContentPresenter Grid.Column=""1"" VerticalAlignment=""Center"" />
        </Grid>
    </Border>
    <ControlTemplate.Triggers>
        <Trigger Property=""IsMouseOver"" Value=""True""><Setter TargetName=""row"" Property=""Background"" Value=""#F1ECFC"" /></Trigger>
        <Trigger Property=""IsKeyboardFocused"" Value=""True""><Setter TargetName=""row"" Property=""Background"" Value=""#F1ECFC"" /></Trigger>
        <Trigger Property=""IsChecked"" Value=""True"">
            <Setter TargetName=""box"" Property=""Background"" Value=""#6852AF"" />
            <Setter TargetName=""box"" Property=""BorderBrush"" Value=""#6852AF"" />
            <Setter TargetName=""tick"" Property=""Visibility"" Value=""Visible"" />
        </Trigger>
    </ControlTemplate.Triggers>
</ControlTemplate>");
        private static readonly ControlTemplate ActionTemplate = ThemedTemplate(@"
<ControlTemplate xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
 xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"" TargetType=""Button"">
    <Border x:Name=""row"" Padding=""10,9"" Background=""Transparent"" CornerRadius=""9"">
        <ContentPresenter VerticalAlignment=""Center"" HorizontalAlignment=""Stretch"" />
    </Border>
    <ControlTemplate.Triggers>
        <Trigger Property=""IsMouseOver"" Value=""True""><Setter TargetName=""row"" Property=""Background"" Value=""#F1ECFC"" /></Trigger>
        <Trigger Property=""IsKeyboardFocused"" Value=""True""><Setter TargetName=""row"" Property=""Background"" Value=""#F1ECFC"" /></Trigger>
    </ControlTemplate.Triggers>
</ControlTemplate>");
        private static readonly ControlTemplate VolumeTemplate = ThemedTemplate(@"
<ControlTemplate xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
 xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"" TargetType=""Slider"">
    <Grid Height=""22"" Background=""Transparent"">
        <Border Height=""5"" CornerRadius=""2.5"" Background=""#E8E0F6"" />
        <Track x:Name=""PART_Track"">
            <Track.DecreaseRepeatButton>
                <RepeatButton Command=""Slider.DecreaseLarge"" Focusable=""False"">
                    <RepeatButton.Template>
                        <ControlTemplate TargetType=""RepeatButton"">
                            <Grid Background=""Transparent""><Border Height=""5"" Background=""#8A73C3"" CornerRadius=""2.5"" /></Grid>
                        </ControlTemplate>
                    </RepeatButton.Template>
                </RepeatButton>
            </Track.DecreaseRepeatButton>
            <Track.IncreaseRepeatButton>
                <RepeatButton Command=""Slider.IncreaseLarge"" Focusable=""False"">
                    <RepeatButton.Template>
                        <ControlTemplate TargetType=""RepeatButton""><Border Background=""Transparent"" /></ControlTemplate>
                    </RepeatButton.Template>
                </RepeatButton>
            </Track.IncreaseRepeatButton>
            <Track.Thumb>
                <Thumb Width=""15"" Height=""15"">
                    <Thumb.Template>
                        <ControlTemplate TargetType=""Thumb"">
                            <Border CornerRadius=""7.5"" Background=""#6852AF"" BorderBrush=""White"" BorderThickness=""1.5"" />
                        </ControlTemplate>
                    </Thumb.Template>
                </Thumb>
            </Track.Thumb>
        </Track>
    </Grid>
</ControlTemplate>");

        private readonly Popup popup;
        private readonly CheckBox keyboard;

        internal PetSettingsPopup(Window owner, FrameworkElement pet, PetPreferences preferences,
            Action<int> resize, Action chooseRole, Action repliesDisabled)
        {
            var rows = new StackPanel();
            var header = new DockPanel { Margin = new Thickness(9, 7, 9, 9) };
            var emblem = new Border
            {
                Width = 32, Height = 32, CornerRadius = new CornerRadius(10), Background = Paint(PetTheme.AccentSoft),
                Margin = new Thickness(0, 0, 9, 0), Child = PetSpeechBubble.CreateEmblem(Accent, 1)
            };
            header.Children.Add(emblem);
            header.Children.Add(new TextBlock { Text = PetTheme.Name + "设置", Foreground = Ink, FontSize = 17, FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center });
            rows.Children.Add(header);
            Divide(rows);

            keyboard = AddCheck(rows, "静音键盘声音", preferences.MuteKeyboard, value =>
            {
                preferences.MuteKeyboard = value;
                preferences.Save();
            });
            var volumeSave = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            Action commitVolume = () =>
            {
                volumeSave.Stop();
                preferences.Save();
            };
            volumeSave.Tick += (sender, args) => commitVolume();
            AddVolume(rows, preferences, () =>
            {
                volumeSave.Stop();
                volumeSave.Start();
            });
            AddCheck(rows, "静音抚摸声音", preferences.MuteTouch, value =>
            {
                preferences.MuteTouch = value;
                preferences.Save();
            });
            string repliesLabel = PetTheme.WeatherEvery > 0 ? "抚摸显示天气、时间和对话" : "抚摸显示对话";
            AddCheck(rows, repliesLabel, preferences.ShowReplies, value =>
            {
                preferences.ShowReplies = value;
                preferences.Save();
                if (!value) repliesDisabled();
            });

            TextBlock cityValue, sizeValue, ignored;
            var city = AddAction(rows, "天气城市", preferences.City.IsConfigured ? preferences.City.Name : "未设置", out cityValue, false);
            if (PetTheme.WeatherEvery < 1) city.Visibility = Visibility.Collapsed;
            city.Margin = new Thickness(28, 0, 0, 0);
            city.Click += (sender, args) =>
            {
                Close();
                WeatherCity next = PetDialogs.ChangeCity(owner, preferences.City);
                if (next == null) return;
                preferences.City = next;
                preferences.Save();
                cityValue.Text = next.Name;
            };

            Divide(rows);
            var size = AddAction(rows, "更改大小体型", preferences.SizePercent + "%", out sizeValue, false);
            size.Click += (sender, args) =>
            {
                Close();
                int? next = PetDialogs.ChangeSize(owner, preferences.SizePercent);
                if (!next.HasValue) return;
                resize(next.Value);
                preferences.SizePercent = next.Value;
                preferences.Save();
                sizeValue.Text = next.Value + "%";
            };
            if (chooseRole != null)
            {
                AddAction(rows, "切换角色", "", out ignored, false).Click += (sender, args) =>
                {
                    Close();
                    chooseRole();
                };
            }
            AddAction(rows, "关闭桌宠", null, out ignored, true).Click += (sender, args) =>
            {
                Close();
                owner.Close();
            };

            var card = new Border
            {
                Child = rows, Width = 294, Padding = new Thickness(8),
                Background = Paint(PetTheme.Panel), BorderBrush = Rule, BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(19), Margin = new Thickness(8),
                Effect = new DropShadowEffect { BlurRadius = 15, ShadowDepth = 3, Opacity = .24, Color = Color.FromRgb(44, 33, 75) }
            };
            card.PreviewKeyDown += (sender, args) =>
            {
                if (args.Key != Key.Escape) return;
                Close();
                args.Handled = true;
            };
            popup = new Popup
            {
                Child = card, PlacementTarget = pet, Placement = PlacementMode.RelativePoint,
                AllowsTransparency = true, StaysOpen = false
            };
            popup.Opened += (sender, args) => keyboard.Focus();
            popup.Closed += (sender, args) =>
            {
                if (volumeSave.IsEnabled) commitVolume();
            };
        }

        internal void Open(Point anchor)
        {
            popup.HorizontalOffset = anchor.X + 2;
            popup.VerticalOffset = anchor.Y + 5;
            popup.IsOpen = true;
        }

        internal void Close()
        {
            popup.IsOpen = false;
        }

        private static CheckBox AddCheck(Panel panel, string title, bool initial, Action<bool> changed)
        {
            var item = new CheckBox
            {
                Content = title, Foreground = Ink, FontSize = 13, IsChecked = initial, Template = CheckTemplate,
                HorizontalContentAlignment = HorizontalAlignment.Stretch, Cursor = Cursors.Hand
            };
            item.Checked += (sender, args) => changed(true);
            item.Unchecked += (sender, args) => changed(false);
            panel.Children.Add(item);
            return item;
        }

        private static void AddVolume(Panel panel, PetPreferences preferences, Action changed)
        {
            var block = new StackPanel { Margin = new Thickness(38, 0, 11, 7) };
            var label = new DockPanel();
            var percent = new TextBlock
            {
                Text = preferences.KeyboardVolume + "%", Foreground = Accent, FontSize = 12, FontWeight = FontWeights.SemiBold
            };
            DockPanel.SetDock(percent, Dock.Right);
            label.Children.Add(percent);
            label.Children.Add(new TextBlock { Text = "键盘音量", Foreground = Hint, FontSize = 12 });
            block.Children.Add(label);

            var volume = new Slider
            {
                Minimum = 0, Maximum = 100, Value = preferences.KeyboardVolume,
                SmallChange = 1, LargeChange = 10, TickFrequency = 1, IsSnapToTickEnabled = true,
                IsMoveToPointEnabled = true, Template = VolumeTemplate, Cursor = Cursors.Hand, Margin = new Thickness(0, 2, 0, 0)
            };
            AutomationProperties.SetName(volume, "键盘音量");
            volume.ValueChanged += (sender, args) =>
            {
                preferences.KeyboardVolume = (int)Math.Round(args.NewValue);
                percent.Text = preferences.KeyboardVolume + "%";
                changed();
            };
            block.Children.Add(volume);
            panel.Children.Add(block);
        }

        private static Button AddAction(Panel panel, string label, string value, out TextBlock valueBlock, bool exit)
        {
            var line = new DockPanel();
            valueBlock = new TextBlock { Text = value, Foreground = Hint, MaxWidth = 88,
                TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
            if (value != null)
            {
                var arrow = new TextBlock { Text = "›", FontSize = 16, Foreground = Hint, Margin = new Thickness(6, 0, 0, 0) };
                DockPanel.SetDock(arrow, Dock.Right);
                DockPanel.SetDock(valueBlock, Dock.Right);
                line.Children.Add(arrow);
                line.Children.Add(valueBlock);
            }
            line.Children.Add(new TextBlock { Text = label, Foreground = exit ? ExitInk : Ink, VerticalAlignment = VerticalAlignment.Center });
            var action = new Button { Content = line, Template = ActionTemplate, FontSize = 13, Cursor = Cursors.Hand };
            AutomationProperties.SetName(action, label);
            panel.Children.Add(action);
            return action;
        }

        private static void Divide(Panel panel)
        {
            panel.Children.Add(new Border { Height = 1, Background = Rule, Margin = new Thickness(8, 4, 8, 4) });
        }

        private static ControlTemplate ThemedTemplate(string markup)
        {
            return (ControlTemplate)XamlReader.Parse(markup
                .Replace("#6852AF", PetTheme.Accent.ToString())
                .Replace("#8A73C3", PetTheme.Accent.ToString())
                .Replace("#A59CBD", PetTheme.Muted.ToString())
                .Replace("#F1ECFC", PetTheme.AccentSoft.ToString())
                .Replace("#E8E0F6", PetTheme.Rule.ToString()));
        }

        private static Brush Paint(Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }
    }
}
