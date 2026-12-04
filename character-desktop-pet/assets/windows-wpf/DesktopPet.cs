using System;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

[assembly: AssemblyTitle(CharacterDesktopPet.PetTheme.Name)]
[assembly: AssemblyDescription(CharacterDesktopPet.PetTheme.Description)]
[assembly: AssemblyVersion(CharacterDesktopPet.PetTheme.Version)]

namespace DesktopPetProfiles
{
    public static class CharacterEntry
    {
        public const string Id = CharacterDesktopPet.PetTheme.Id;
        public const string Name = CharacterDesktopPet.PetTheme.Name;

        public static Window Create(Action chooseRole)
        {
            return new CharacterDesktopPet.PetWindow(CharacterDesktopPet.PetPreferences.LoadLocal(), chooseRole);
        }
    }
}

namespace CharacterDesktopPet
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            DesktopPetProfiles.PetRoster.Run(Assembly.GetExecutingAssembly());
        }
    }

    internal sealed class PetWindow : Window
    {
        internal const double PetSize = 96.0 * 60.0 / 25.4;
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly DispatcherTimer animationTimer;
        private readonly PetInputs inputs = new PetInputs();
        private readonly PetSounds sounds = new PetSounds();
        private readonly PetScene scene = new PetScene();
        private readonly PetPreferences preferences;
        private readonly PetSpeechBubble speech;
        private readonly PetSettingsPopup settings;
        private readonly Random random = new Random();
        private Point? pressedAt;
        private double lastTouch = double.NegativeInfinity;
        private Controls lastAutonomousKey;
        private int lastReply = -1;
        private bool closed;

        public PetWindow() : this(PetPreferences.LoadLocal(), null)
        {
        }

        internal PetWindow(PetPreferences preferences, Action chooseRole)
        {
            this.preferences = preferences;
            Title = PetTheme.Name;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = true;
            Cursor = Cursors.Hand;
            Content = scene;
            AutomationProperties.SetName(this, Title);
            AutomationProperties.SetHelpText(this, "点按抚摸与对话，拖动挪位置，右键打开设置。");

            speech = new PetSpeechBubble(scene);
            settings = new PetSettingsPopup(this, scene, preferences, size => ApplySize(size, false), chooseRole, () =>
            {
                speech.Hide();
                scene.StopSpeaking();
            });
            ApplySize(preferences.SizePercent, true);

            animationTimer = new DispatcherTimer(DispatcherPriority.Render);
            animationTimer.Interval = TimeSpan.FromMilliseconds(16);
            animationTimer.Tick += (sender, args) => DrawCurrentMoment();
            Loaded += (sender, args) => animationTimer.Start();
        }

        private void ApplySize(int percent, bool startup)
        {
            Rect workArea = SystemParameters.WorkArea;
            double size = PetSize * percent / 100.0;
            double right = startup ? workArea.Right - 12 : Left + Width;
            double bottom = startup ? workArea.Bottom - 12 : Top + Height;
            Width = Height = size;
            Left = size > workArea.Width ? workArea.Left + (workArea.Width - size) / 2
                : Math.Max(workArea.Left, Math.Min(right - size, workArea.Right - size));
            Top = size > workArea.Height ? workArea.Top
                : Math.Max(workArea.Top, Math.Min(bottom - size, workArea.Bottom - size));
        }

        private void DrawCurrentMoment()
        {
            double now = clock.Elapsed.TotalSeconds;
            InputPose live = inputs.Read(now);
            InputPose rendered = scene.Update(now, live, now - lastTouch);
            Controls autonomous = live.IsLive ? Controls.None : rendered.Typing;
            if (!preferences.MuteKeyboard)
            {
                if (live.NewKeys != Controls.None) sounds.PlayKey(live.NewKeys, false, preferences.KeyboardVolume);
                else if (autonomous != Controls.None && autonomous != lastAutonomousKey)
                    sounds.PlayKey(autonomous, true, preferences.KeyboardVolume);
            }
            lastAutonomousKey = autonomous;
        }

        private string PickReply()
        {
            string[] replies = PetTheme.Replies;
            if (replies.Length == 1) return replies[0];
            int next = random.Next(replies.Length - (lastReply < 0 ? 0 : 1));
            if (lastReply >= 0 && next >= lastReply) next++;
            lastReply = next;
            return replies[next];
        }

        private async void TouchPet()
        {
            lastTouch = clock.Elapsed.TotalSeconds;
            if (preferences.ShowReplies) scene.StartSpeaking(lastTouch);
            DrawCurrentMoment();
            if (!preferences.MuteTouch) sounds.PlayTap();
            if (!preferences.ShowReplies) return;

            bool showWeather = preferences.CountDialogueClick();
            WeatherCity city = preferences.City;
            int message = speech.Show(PickReply(), showWeather ? (DateTime?)DateTime.Now : null, city);
            if (!showWeather || !city.IsConfigured) return;

            string forecast = await PetWeather.ReadAsync(city).ConfigureAwait(false);
            try
            {
                await Dispatcher.InvokeAsync(() =>
                {
                    if (!closed && preferences.ShowReplies && preferences.City == city)
                        speech.SetWeather(message, forecast);
                });
            }
            catch (OperationCanceledException) { }
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs args)
        {
            base.OnMouseLeftButtonDown(args);
            pressedAt = args.GetPosition(this);
            CaptureMouse();
            args.Handled = true;
        }

        protected override void OnMouseRightButtonUp(MouseButtonEventArgs args)
        {
            base.OnMouseRightButtonUp(args);
            speech.Hide();
            settings.Open(args.GetPosition(scene));
            args.Handled = true;
        }

        protected override void OnMouseMove(MouseEventArgs args)
        {
            base.OnMouseMove(args);
            if (!pressedAt.HasValue || args.LeftButton != MouseButtonState.Pressed) return;

            Vector movement = args.GetPosition(this) - pressedAt.Value;
            if (Math.Abs(movement.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(movement.Y) < SystemParameters.MinimumVerticalDragDistance) return;

            pressedAt = null;
            ReleaseMouseCapture();
            speech.Hide();
            DragMove();
            args.Handled = true;
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs args)
        {
            base.OnMouseLeftButtonUp(args);
            if (!pressedAt.HasValue) return;
            pressedAt = null;
            ReleaseMouseCapture();

            Point point = args.GetPosition(this);
            if (new Rect(0, 0, ActualWidth, ActualHeight).Contains(point))
                TouchPet();
            args.Handled = true;
        }

        protected override void OnLostMouseCapture(MouseEventArgs args)
        {
            base.OnLostMouseCapture(args);
            pressedAt = null;
        }

        protected override void OnClosed(EventArgs args)
        {
            closed = true;
            settings.Close();
            preferences.Save();
            speech.Hide();
            animationTimer.Stop();
            sounds.Dispose();
            base.OnClosed(args);
        }
    }

}
