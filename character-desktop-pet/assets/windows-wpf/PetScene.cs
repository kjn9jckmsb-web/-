using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DesktopPetProfiles;

namespace CharacterDesktopPet
{
    internal sealed class PetScene : FrameworkElement
    {
        internal const double ViewSize = 120;
        private static readonly Rect Artwork = new Rect(0, 0, ViewSize, ViewSize);
        private static readonly Rect WindowBounds = new Rect(0, 0, ViewSize, ViewSize);
        private static readonly Brush Glass = Haze(PetTheme.Atmosphere, 158, .54, .48);
        private static readonly Brush Night = Haze(PetTheme.Night, 198, .47, .51);
        private static readonly Brush RainMask = Haze(Colors.White, 228, .5, .48);
        private static readonly Brush VerticalFrame = SoftBand(Color.FromArgb(43, 24, 52, 102), true);
        private static readonly Brush HorizontalFrame = SoftBand(Color.FromArgb(36, 21, 46, 87), false);
        private static readonly RainDrop[] Rain = MakeRain();
        private static readonly Brush TableTop = VerticalGradient(PetTheme.Paper, PetTheme.Surface);
        private static readonly Brush TableFront = VerticalGradient(PetTheme.Shell, PetTheme.Ink);
        private static readonly Brush MatFill = VerticalGradient(PetTheme.Shell, PetTheme.Atmosphere);
        private static readonly Brush DeskShadow = FrozenBrush(Color.FromArgb(71, 43, 42, 83));
        private static readonly Brush KeyboardTop = VerticalGradient(PetTheme.Surface, PetTheme.Shell);
        private static readonly Brush KeyboardSide = VerticalGradient(PetTheme.Shell, PetTheme.Ink);
        private static readonly Brush KeyboardTray = FrozenBrush(PetTheme.Ink);
        private static readonly Brush KeyEdge = FrozenBrush(PetTheme.Muted);
        private static readonly Brush KeyLetter = FrozenBrush(PetTheme.Ink);
        private static readonly Brush SnowCaps = FrozenBrush(PetTheme.Paper);
        private static readonly Brush AccentCap = FrozenBrush(PetTheme.Highlight);
        private static readonly Brush PressedCap = FrozenBrush(PetTheme.AccentSoft);
        private static readonly Brush ExtraCap = FrozenBrush(PetTheme.Surface);
        private static readonly Brush MouseBase = VerticalGradient(PetTheme.Highlight, PetTheme.Shell);
        private static readonly Brush MouseButton = VerticalGradient(PetTheme.Paper, PetTheme.Surface);
        private static readonly Brush EmblemInk = FrozenBrush(PetTheme.Accent);
        private static readonly Brush PalmFill = VerticalGradient(PetTheme.Skin, PetTheme.SkinShade);
        private static readonly Brush MouthInk = FrozenBrush(Color.FromRgb(69, 29, 53));
        private static readonly Brush MouthTongue = FrozenBrush(Color.FromRgb(233, 119, 143));
        private static readonly Geometry StarterHead = Shape("M58,9 Q60,5 63,9 L73,29 Q75,33 80,34 L101,37 Q106,38 103,43 L88,59 Q85,62 86,67 L90,86 Q91,92 86,89 L65,80 Q60,77 55,80 L36,89 Q30,92 31,86 L34,66 Q35,61 31,57 L17,43 Q14,38 20,37 L41,34 Q47,33 49,28 Z");
        private static readonly Brush StarterCoat = FrozenBrush(PetTheme.Shell);
        private static readonly Pen TableOutline = Stroke(255, 37, 38, 75, 1.38);
        private static readonly Pen TableShine = Stroke(254, 247, 254, 245, .97);
        private static readonly Pen WaveEdge = Stroke(150, 114, 199, 202, .62);
        private static readonly Pen MatOutline = Stroke(255, 54, 58, 114, .94);
        private static readonly Pen MatStitch = Stroke(201, 185, 211, 247, .62);
        private static readonly Pen DeviceOutline = Stroke(255, 33, 29, 59, 1.05);
        private static readonly Pen MouseSeam = Stroke(225, 68, 79, 132, .83);
        private static readonly Pen KeyShine = Stroke(152, 255, 255, 248, .39);
        private static readonly Pen RibbonLight = Stroke(245, 151, 239, 219, .75);
        private static readonly Brush SleeveFill = VerticalGradient(PetTheme.Shell, PetTheme.Muted);
        private static readonly Pen SleeveFold = Stroke(148, 235, 234, 250, .57);
        private static readonly Pen GripDetail = Stroke(193, 147, 70, 84, .43);
        private static readonly Pen HandOutline = Stroke(255, 32, 27, 54, .78);
        private static readonly Geometry DeskSurface = Shape("M20.2,92.9 C41.6,93.25 74.9,94.35 99.4,95.9 Q103.1,96.5 106.3,99.6 L115.8,109.3 C118.9,112.3 118.0,114.9 112.7,114.75 C94,114.15 77.3,114.8 59.8,113.05 C41.1,111.18 26.1,112.47 9.7,111.82 C4.65,111.62 2.45,110 5.70,106.54 L14.8,96.92 Q17.2,92.9 20.2,92.9 Z");
        private static readonly Geometry DeskApron = Shape("M4.37,108.85 C26.8,111.8 48.6,109.9 64.3,111.8 Q97.4,115.2 117.5,111.5 L116.7,114.8 Q116.32,118.63 111.6,118.1 C92.4,117.5 76.4,117.9 58.9,116.5 C40.4,114.6 27.5,116.0 9.7,115.2 Q4.57,115.0 4.37,111.5 Z");
        private static readonly Geometry DeskPearlEdge = Shape("M7.4,110.1 C22,111.9 40.8,109.9 59.8,111.8 C77.8,113.6 94.0,113.0 113.6,113.5");
        private static readonly Geometry MouseMat = Shape("M28.5,97.13 C33.15,96.4 38,97.55 42.2,97.0 Q47.1,96.33 48.14,99.12 L50.0,107.62 Q50.52,110.3 47.82,110.71 C42.12,111.4 37.8,110.01 32.27,110.84 C28.3,111.46 22.81,110.95 23.34,108.25 L25.95,99.58 Q26.47,97.6 28.5,97.13 Z");
        private static readonly Geometry MatCurl = Shape("M25.2,108.63 C31.52,110.63 36.78,107.46 42.28,109.27 Q45.4,110.05 48.23,109.07");
        private static readonly Geometry DeskEmblem = Shape(PetTheme.Emblem);
        private static readonly Geometry MouseShell = Shape("M0,-10.8 C4.35,-10.8 7.1,-7.65 7.3,-2.5 L7,2.2 C7.75,5.2 6,9 3.75,10.25 Q1.2,11.03 0,9.95 Q-1.2,11.03 -3.75,10.25 C-6,9 -7.75,5.2 -7,2.2 L-7.3,-2.5 C-7.1,-7.65 -4.35,-10.8 0,-10.8 Z");
        private static readonly Geometry LeftButton = Shape("M-.43,-9.72 C-3.92,-9.43 -5.67,-6.58 -5.95,-3.66 L-5.97,-.78 Q-3.39,.53 -.43,-.59 Z");
        private static readonly Geometry RightButton = Shape("M.43,-9.72 C3.92,-9.43 5.67,-6.58 5.95,-3.66 L5.97,-.78 Q3.39,.53 .43,-.59 Z");
        private static readonly Geometry MouseBand = Shape("M-5.5,3.5 Q-2.18,2.64 0,4.25 Q2.18,2.64 5.5,3.5");
        private static readonly Rect KeyboardBounds = new Rect(0, 0, 31, 12.4);
        private static readonly Matrix KeyboardPlacement = FaceKeyboardTowardsPet();
        private static readonly Rect[] ExtraKeys =
        {
            new Rect(1.75, 1.65, 5.05, 3.5),
            new Rect(13.45, 1.65, 5.05, 3.5),
            new Rect(20.2, 1.65, 2.6, 3),
            new Rect(23.4, 1.65, 2.6, 3),
            new Rect(26.6, 1.65, 2.65, 3),
            new Rect(20.2, 5.3, 4.15, 2.55),
            new Rect(25, 5.3, 4.25, 2.55),
            new Rect(20.2, 8.55, 9.05, 2.15)
        };
        private static readonly DeskKey[] Keys =
        {
            new DeskKey(Controls.W, "W", new Point(9.65, 4.15), AccentCap),
            new DeskKey(Controls.A, "A", new Point(5.15, 8.60), SnowCaps),
            new DeskKey(Controls.S, "S", new Point(9.65, 8.60), SnowCaps),
            new DeskKey(Controls.D, "D", new Point(14.15, 8.60), SnowCaps)
        };
        private static readonly Point MouseHome = new Point(36.2, 103.8);
        private const double MouseRotation = 203;
        private const double MouseGripAngle = MouseRotation - 180;
        private const double KeyboardHandAngle = -8;
        private static readonly Vector MouseWristOffset =
            new RotateTransform(MouseGripAngle).Value.Transform(new Vector(0, -4.5));

        private readonly BitmapSource character = TryLoad("character.png");
        private readonly BitmapSource blinkFrame = TryLoad("blink.png");
        private readonly BitmapSource talkFrame = TryLoad("talk.png");
        private readonly BitmapSource mouseHand;
        private readonly BitmapSource upperSleeve;
        private readonly double[] keyDepth = new double[Keys.Length];
        private double elapsed;
        private double touchAge;
        private double speakingSince = double.PositiveInfinity;
        private double speechStartLift;
        private InputPose input;
        private Vector pointerOffset;
        private double leftClick;
        private double rightClick;

        public PetScene()
        {
            upperSleeve = TryLoad("sleeve.png");
            mouseHand = TryLoad("mouse-hand.png");
            RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
        }

        internal InputPose Update(double now, InputPose controls, double sinceTouch)
        {
            input = WorkInput(now, controls);
            double delta = Math.Max(0, now - elapsed);
            pointerOffset += (input.Mouse - pointerOffset) * (1 - Math.Exp(-delta * 32));
            leftClick = MoveButton(leftClick, (input.Pressed & Controls.MouseLeft) != 0, delta);
            rightClick = MoveButton(rightClick, (input.Pressed & Controls.MouseRight) != 0, delta);
            for (int index = 0; index < Keys.Length; index++)
            {
                bool down = (input.Pressed & Keys[index].Control) != 0;
                double depth = down ? 1 : 0;
                keyDepth[index] = depth + (keyDepth[index] - depth) * Math.Exp(-delta * (down ? 58 : 24));
            }
            elapsed = now;
            touchAge = sinceTouch;
            InvalidateVisual();
            return input;
        }

        internal void StartSpeaking(double now)
        {
            speechStartLift = SpeechLift(now);
            speakingSince = now;
        }

        internal void StopSpeaking()
        {
            speakingSince = double.PositiveInfinity;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext drawing)
        {
            base.OnRender(drawing);
            double size = Math.Min(RenderSize.Width, RenderSize.Height);
            drawing.PushTransform(new TranslateTransform((RenderSize.Width - size) / 2, (RenderSize.Height - size) / 2));
            drawing.PushTransform(new ScaleTransform(size / ViewSize, size / ViewSize));
            DrawScene(drawing, elapsed, input, touchAge, new MousePose(pointerOffset, leftClick, rightClick), keyDepth);
            drawing.Pop();
            drawing.Pop();
        }

        internal void DrawMoment(DrawingContext drawing, double now, InputPose controls)
        {
            var work = WorkInput(now, controls);
            var mouse = new MousePose(work.Mouse, (work.Pressed & Controls.MouseLeft) != 0 ? 1 : 0,
                (work.Pressed & Controls.MouseRight) != 0 ? 1 : 0);
            DrawScene(drawing, now, work, double.PositiveInfinity, mouse, null);
        }

        private void DrawScene(DrawingContext drawing, double now, InputPose work, double sinceTouch, MousePose mouse, double[] depths)
        {
            DrawWindow(drawing, now);
            double tap = sinceTouch < .31 ? Math.Sin(sinceTouch * 18) * Math.Exp(-9 * sinceTouch) : 0;
            drawing.PushTransform(new ScaleTransform(1 + .028 * tap, 1 - .049 * tap, 60, 114));
            DrawWork(drawing, now, work, mouse, depths);
            drawing.Pop();
        }

        private static void DrawWindow(DrawingContext drawing, double now)
        {
            drawing.DrawRectangle(Night, null, WindowBounds);
            drawing.DrawRectangle(Glass, null, WindowBounds);
            if (!PetTheme.Rain) return;
            drawing.PushOpacityMask(RainMask);
            drawing.DrawRectangle(VerticalFrame, null, new Rect(73, 0, 17, 120));
            drawing.DrawRectangle(HorizontalFrame, null, new Rect(0, 43, 120, 14));
            foreach (RainDrop drop in Rain)
            {
                double y = (drop.StartY + now * drop.Speed) % 135 - 8;
                double x = drop.X + y * .09;
                var top = new Point(x, y);
                var bottom = new Point(x + drop.Length * .12, y + drop.Length);
                drawing.DrawLine(drop.Blur, top, bottom);
                drawing.DrawLine(drop.Ink, top, bottom);
            }
            drawing.Pop();
        }

        private static InputPose WorkInput(double now, InputPose live)
        {
            if (live.IsLive) return live;

            double beat = now * 2.05;
            int step = (int)beat;
            bool tapping = now % 4.4 < 1.5 && beat - step >= .30 && beat - step < .62;
            Controls type = tapping ? Keys[step % Keys.Length].Control : Controls.None;
            var mouse = new Vector(.75 * Math.Sin(now * 1.45), .38 * Math.Sin(now * 2.05));
            return new InputPose(type, type, mouse, false);
        }

        private static double MoveButton(double current, bool down, double delta)
        {
            double target = down ? 1 : 0;
            return target + (current - target) * Math.Exp(-delta * (down ? 52 : 27));
        }

        private void DrawWork(DrawingContext drawing, double now, InputPose input, MousePose mouse, double[] depths)
        {
            DrawFigure(drawing, now);
            DrawDesk(drawing);
            DrawKeyboard(drawing, input.Pressed, depths);
            DrawMouse(drawing, mouse);
            DrawMouseHand(drawing, mouse, now);
            DrawKeyboardHand(drawing, input, depths, now);
        }

        private void DrawFigure(DrawingContext drawing, double now)
        {
            double lift = SpeechLift(now);
            drawing.PushTransform(new MatrixTransform(FigurePlacement(lift)));
            double blink = Ease(1 - Math.Abs((now % 4.4) - 3.8) / .13);
            double syllable = .5 + .5 * Math.Sin(now * 31);
            if (character == null)
            {
                DrawStarterFigure(drawing, blink, lift * syllable);
            }
            else
            {
                drawing.DrawImage(character, Artwork);
                DrawPose(drawing, blinkFrame, blink * (1 - lift));
                DrawPose(drawing, talkFrame, lift * (.30 + .70 * syllable));
            }
            drawing.Pop();
        }

        private static void DrawStarterFigure(DrawingContext drawing, double blink, double opening)
        {
            drawing.DrawRoundedRectangle(StarterCoat, TableOutline, new Rect(40, 74, 43, 25), 11, 11);
            drawing.DrawGeometry(AccentCap, TableOutline, StarterHead);
            double eyeHeight = .72 + 5.6 * (1 - blink);
            drawing.DrawEllipse(KeyLetter, null, new Point(48, 53), 4.15, eyeHeight);
            drawing.DrawEllipse(KeyLetter, null, new Point(72, 53), 4.15, eyeHeight);
            drawing.DrawEllipse(SnowCaps, null, new Point(47, 52.1), 1.45, eyeHeight * .34);
            drawing.DrawEllipse(SnowCaps, null, new Point(71, 52.1), 1.45, eyeHeight * .34);
            drawing.DrawEllipse(MouthTongue, null, new Point(43, 62.8), 3.35, 1.67);
            drawing.DrawEllipse(MouthTongue, null, new Point(77, 62.8), 3.35, 1.67);
            drawing.DrawEllipse(MouthInk, null, new Point(60, 65), 3, .85 + 2.2 * opening);
        }

        private static Matrix FigurePlacement(double lift)
        {
            var placement = Matrix.Identity;
            placement.RotateAt(-1.65 * lift, 60, 85);
            placement.Translate(0, -2.65 * lift);
            return placement;
        }

        private double SpeechLift(double now)
        {
            double age = now - speakingSince;
            if (age < 0 || age >= 1.65) return 0;
            double rise = speechStartLift + (1 - speechStartLift) * Ease(age / .19);
            return rise * Ease((1.65 - age) / .28);
        }

        private void DrawMouseHand(DrawingContext drawing, MousePose mouse, double now)
        {
            Point wrist = mouse.Center + MouseWristOffset;
            Point elbow = new Point(40.4, 95.4) + (mouse.Center - MouseHome) * .24;
            Point shoulder = FigurePlacement(SpeechLift(now)).Transform(new Point(45.8, 90.2));
            PetHands.Sleeve(drawing, DeskSurface, shoulder, elbow, wrist, MouseGripAngle,
                SleeveFill, DeskShadow, HandOutline, SleeveFold, upperSleeve);
            if (mouseHand != null)
            {
                double pressure = Math.Max(mouse.Left, mouse.Right);
                drawing.PushTransform(new RotateTransform(-2 * pressure, wrist.X, wrist.Y));
                drawing.DrawImage(mouseHand, new Rect(wrist.X - 7.6, wrist.Y - 1.6, 12.1, 8.2));
                drawing.Pop();
                return;
            }
            PetHands.Grip(drawing, wrist, MouseGripAngle, mouse.Left, mouse.Right,
                PalmFill, SnowCaps, HandOutline, GripDetail);
        }

        private void DrawKeyboardHand(DrawingContext drawing, InputPose input, double[] depths, double now)
        {
            double a = KeyAmount(input.Pressed, depths, 1);
            double s = KeyAmount(input.Pressed, depths, 2);
            double d = KeyAmount(input.Pressed, depths, 3);
            double reach = Ease(KeyAmount(input.Pressed, depths, 0));
            if (input.Typing == Controls.S) reach *= 1 - s;

            var wrist = new Point(Keys[2].DeskCenter.X + .34 * (a - d), 96.45 + 2.48 * reach);
            Point elbow = new Point(82.5, 93.9) + new Vector(.15 * (a - d), .42 * reach);
            Point shoulder = FigurePlacement(SpeechLift(now)).Transform(new Point(77.8, 90.0));
            PetHands.Sleeve(drawing, DeskSurface, shoulder, elbow, wrist, KeyboardHandAngle,
                SleeveFill, DeskShadow, HandOutline, SleeveFold, upperSleeve);

            Point index = KeyContact(3, d) + new Vector(.26 * (1 - d), reach * (3.65 - 1.4 * d));
            Point ring = KeyContact(1, a) + new Vector(-.26 * (1 - a), reach * (3.65 - 1.4 * a));
            Point middle = KeyContact(2, s);
            middle += (KeyContact(0, 1) - middle) * reach;
            PetHands.Keyboard(drawing, wrist, KeyboardHandAngle, index, middle, ring, PalmFill, SnowCaps, HandOutline);
        }

        private static Point KeyContact(int index, double depth)
        {
            var cap = KeyboardPlacement.Transform(Keys[index].Center + new Vector(0, .90 - depth * .83));
            return cap + new Vector(0, -1.38 + .78 * depth);
        }


        private static void DrawDesk(DrawingContext drawing)
        {
            drawing.DrawGeometry(TableFront, TableOutline, DeskApron);
            drawing.DrawGeometry(TableTop, TableOutline, DeskSurface);
            drawing.DrawGeometry(null, TableShine, DeskPearlEdge);

            drawing.DrawGeometry(MatFill, MatOutline, MouseMat);
            drawing.DrawGeometry(null, MatStitch, MatCurl);
            drawing.DrawEllipse(AccentCap, null, new Point(27.45, 105.3), .95, .79);
            drawing.DrawEllipse(AccentCap, null, new Point(29.25, 103.59), .52, .44);

            drawing.DrawEllipse(AccentCap, WaveEdge, new Point(56.6, 109.2), 5.5, 2.51);
            drawing.PushTransform(new TranslateTransform(56.6, 109.19));
            drawing.PushTransform(new ScaleTransform(.87, .70));
            drawing.DrawGeometry(EmblemInk, null, DeskEmblem);
            drawing.Pop();
            drawing.Pop();

        }

        private static Matrix FaceKeyboardTowardsPet()
        {
            var placement = new Matrix(1, .065, .18, .93, 62.1, 98.15);
            placement.RotateAtPrepend(180, KeyboardBounds.Width / 2, KeyboardBounds.Height / 2);
            return placement;
        }

        private static double KeyAmount(Controls pressed, double[] depths, int index)
        {
            if (depths != null) return depths[index];
            return (pressed & Keys[index].Control) != 0 ? 1 : 0;
        }

        private static void DrawKeyboard(DrawingContext drawing, Controls pressed, double[] depths)
        {
            var board = new MatrixTransform(KeyboardPlacement);
            drawing.PushTransform(new TranslateTransform(.35, 1.45));
            drawing.PushTransform(board);
            drawing.DrawRoundedRectangle(DeskShadow, null, new Rect(-.6, -.55, 32.3, 13.55), 2.15, 2.15);
            drawing.DrawRoundedRectangle(KeyboardSide, DeviceOutline, KeyboardBounds, 2, 2);
            drawing.Pop();
            drawing.Pop();

            drawing.PushTransform(board);
            drawing.DrawRoundedRectangle(KeyboardTop, DeviceOutline, KeyboardBounds, 2, 2);
            drawing.DrawRoundedRectangle(KeyboardTray, null, new Rect(1.15, 1.1, 28.7, 10.3), 1.16, 1.16);
            drawing.DrawLine(RibbonLight, new Point(3, 11.88), new Point(28, 11.88));
            for (int index = 0; index < ExtraKeys.Length; index++)
            {
                Rect slot = ExtraKeys[index];
                drawing.DrawRoundedRectangle(index == ExtraKeys.Length - 1 ? AccentCap : ExtraCap, null, slot, .58, .58);
            }
            drawing.PushTransform(new TranslateTransform(24.6, 9.65));
            drawing.PushTransform(new ScaleTransform(.32, .165));
            drawing.DrawGeometry(EmblemInk, null, DeskEmblem);
            drawing.Pop();
            drawing.Pop();

            for (int index = 0; index < Keys.Length; index++)
            {
                DeskKey key = Keys[index];
                double depth = KeyAmount(pressed, depths, index);
                double travel = depth * .83;
                double x = key.Center.X;
                double y = key.Center.Y;
                drawing.DrawRoundedRectangle(KeyEdge, null, new Rect(x - 2.08, y - 2.40, 4.16, 3.95 - travel), .79, .79);
                var face = new Rect(x - 1.98, y - 1.68 - travel, 3.96, 3.48);
                drawing.DrawRoundedRectangle(key.Face, null, face, .76, .76);
                if (depth > .04)
                {
                    drawing.PushOpacity(depth);
                    drawing.DrawRoundedRectangle(PressedCap, null, face, .76, .76);
                    drawing.Pop();
                }
                drawing.DrawLine(KeyShine, new Point(x - 1.22, face.Top + .42), new Point(x + 1.22, face.Top + .42));
                drawing.PushTransform(new TranslateTransform(x, y + .08 - travel));
                drawing.DrawGeometry(KeyLetter, null, key.Label);
                drawing.Pop();
            }
            drawing.Pop();
        }

        private static void DrawMouse(DrawingContext drawing, MousePose mouse)
        {
            Point center = mouse.Center;
            drawing.DrawEllipse(DeskShadow, null, center + new Vector(-.55, 2.1), 4.9, 5.9);
            drawing.PushTransform(new TranslateTransform(center.X, center.Y));
            // The button end follows the mascot's fingertips, below and to the left of the wrist.
            drawing.PushTransform(new RotateTransform(MouseRotation));
            drawing.PushTransform(new ScaleTransform(.61, .61));
            drawing.DrawGeometry(MouseBase, DeviceOutline, MouseShell);
            DrawMouseButton(drawing, LeftButton, mouse.Left);
            DrawMouseButton(drawing, RightButton, mouse.Right);
            drawing.DrawGeometry(null, RibbonLight, MouseBand);
            drawing.DrawRoundedRectangle(AccentCap, null, new Rect(-1.3, -6.7, 2.6, 3.6), 1.05, 1.05);
            drawing.Pop();
            drawing.Pop();
            drawing.Pop();
        }

        private static void DrawMouseButton(DrawingContext drawing, Geometry button, double depth)
        {
            drawing.DrawGeometry(MouseButton, MouseSeam, button);
            if (depth < .025) return;
            drawing.PushOpacity(depth);
            drawing.DrawGeometry(PressedCap, MouseSeam, button);
            drawing.Pop();
        }

        private static void DrawPose(DrawingContext drawing, BitmapSource pose, double opacity)
        {
            if (pose == null || opacity <= .005) return;
            drawing.PushOpacity(opacity);
            drawing.DrawImage(pose, Artwork);
            drawing.Pop();
        }

        private static BitmapSource TryLoad(string name)
        {
            using (Stream file = Assembly.GetExecutingAssembly().GetManifestResourceStream("CharacterDesktopPet." + name))
            {
                if (file == null) return null;
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.StreamSource = file;
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
        }

        private static RainDrop[] MakeRain()
        {
            var random = new Random(6459);
            var drops = new RainDrop[43];
            for (int index = 0; index < drops.Length; index++)
            {
                drops[index] = new RainDrop
                {
                    X = random.NextDouble() * 123 - 6,
                    StartY = random.NextDouble() * 135,
                    Speed = 39 + random.NextDouble() * 57,
                    Length = 3.2 + random.NextDouble() * 11,
                    Blur = Stroke((byte)(15 + random.Next(22)), 155, 204, 235, 2.7 + random.NextDouble()),
                    Ink = Stroke((byte)(24 + random.Next(29)), 181, 219, 243, .7 + random.NextDouble() * .7)
                };
            }
            return drops;
        }

        private static Brush Haze(Color color, byte opacity, double x, double y)
        {
            var brush = new RadialGradientBrush
            {
                Center = new Point(x, y),
                GradientOrigin = new Point(x, y),
                RadiusX = .46,
                RadiusY = .47
            };
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(opacity, color.R, color.G, color.B), .12));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(opacity * .83), color.R, color.G, color.B), .57));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(opacity * .23), color.R, color.G, color.B), .86));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, color.R, color.G, color.B), 1));
            brush.Freeze();
            return brush;
        }

        private static Brush SoftBand(Color color, bool horizontalGradient)
        {
            var transparent = Color.FromArgb(0, color.R, color.G, color.B);
            var brush = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = horizontalGradient ? new Point(1, 0) : new Point(0, 1)
            };
            brush.GradientStops.Add(new GradientStop(transparent, 0));
            brush.GradientStops.Add(new GradientStop(color, .5));
            brush.GradientStops.Add(new GradientStop(transparent, 1));
            brush.Freeze();
            return brush;
        }

        private static Brush FrozenBrush(Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        private static Brush VerticalGradient(Color top, Color bottom)
        {
            var brush = new LinearGradientBrush(top, bottom, new Point(0, 0), new Point(0, 1));
            brush.Freeze();
            return brush;
        }

        private static Geometry Shape(string path)
        {
            var shape = Geometry.Parse(path);
            shape.Freeze();
            return shape;
        }

        private static Pen Stroke(byte opacity, byte r, byte g, byte b, double width)
        {
            var pen = new Pen(FrozenBrush(Color.FromArgb(opacity, r, g, b)), width);
            pen.StartLineCap = PenLineCap.Round;
            pen.EndLineCap = PenLineCap.Round;
            pen.Freeze();
            return pen;
        }

        internal static double Ease(double value)
        {
            double t = Math.Min(1, Math.Max(0, value));
            return t * t * (3 - 2 * t);
        }

        private struct RainDrop
        {
            internal double X, StartY, Speed, Length;
            internal Pen Ink, Blur;
        }

        private struct MousePose
        {
            internal readonly Point Center;
            internal readonly double Left, Right;

            internal MousePose(Vector offset, double left, double right)
            {
                Center = MouseHome + new Vector(offset.X * .84, offset.Y * .43);
                Left = left;
                Right = right;
            }
        }

        private sealed class DeskKey
        {
            internal readonly Controls Control;
            internal readonly Point Center;
            internal readonly Point DeskCenter;
            internal readonly Geometry Label;
            internal readonly Brush Face;

            internal DeskKey(Controls control, string label, Point center, Brush face)
            {
                Control = control;
                Center = center;
                DeskCenter = KeyboardPlacement.Transform(center);
                Face = face;
                var typeface = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
                var text = new FormattedText(label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    typeface, 3.55, KeyLetter, 1.0);
                Label = text.BuildGeometry(new Point());
                Rect ink = Label.Bounds;
                Label.Transform = new TranslateTransform(-ink.X - ink.Width / 2, -ink.Y - ink.Height / 2);
                Label.Freeze();
            }
        }
    }

}
