using System;
using System.Runtime.InteropServices;
using System.Windows;

namespace CharacterDesktopPet
{
    [Flags]
    internal enum Controls
    {
        None = 0, W = 1, A = 2, S = 4, D = 8, MouseLeft = 16, MouseRight = 32,
        Keyboard = W | A | S | D
    }

    internal struct InputPose
    {
        internal readonly Controls Pressed;
        internal readonly Controls Typing;
        internal readonly Controls NewKeys;
        internal readonly Vector Mouse;
        internal readonly bool IsLive;

        internal InputPose(Controls pressed, Controls typing, Vector mouse, bool isLive, Controls newKeys = Controls.None)
        {
            Pressed = pressed;
            Typing = typing;
            NewKeys = newKeys;
            Mouse = mouse;
            IsLive = isLive;
        }
    }

    internal sealed class PetInputs
    {
        private static readonly Controls[] ControlsRead = { Controls.W, Controls.A, Controls.S, Controls.D, Controls.MouseLeft, Controls.MouseRight };
        private static readonly int[] VirtualKeys = { 0x57, 0x41, 0x53, 0x44, 0x01, 0x02 };
        private readonly double[] litUntil = new double[ControlsRead.Length];
        private Controls lastPhysical;
        private Controls primaryKey;
        private Point? lastCursor;
        private Vector mouse;
        private double liveUntil;

        internal InputPose Read(double now)
        {
            Controls physical = Controls.None;
            for (int index = 0; index < VirtualKeys.Length; index++)
            {
                if ((GetAsyncKeyState(VirtualKeys[index]) & 0x8000) != 0) physical |= ControlsRead[index];
            }

            NativePoint raw;
            Point? point = GetCursorPos(out raw) ? new Point(raw.X, raw.Y) : (Point?)null;
            return Track(physical, point, now);
        }

        internal InputPose Track(Controls physical, Point? cursor, double now)
        {
            Controls down = physical & ~lastPhysical;
            Controls active = Controls.None;
            for (int index = 0; index < ControlsRead.Length; index++)
            {
                Controls input = ControlsRead[index];
                if ((physical & input) != 0) litUntil[index] = now + .095;
                if (litUntil[index] > now) active |= input;
                if (index < 4 && (down & input) != 0) primaryKey = input;
            }
            lastPhysical = physical;

            Vector movement = cursor.HasValue && lastCursor.HasValue ? cursor.Value - lastCursor.Value : new Vector();
            lastCursor = cursor;
            mouse *= .73;
            mouse += movement * .11;
            mouse.X = Clamp(mouse.X, -3.7, 3.7);
            mouse.Y = Clamp(mouse.Y, -2.45, 2.45);

            if (active != Controls.None || movement.LengthSquared > 1) liveUntil = now + .46;
            if ((primaryKey & active) == 0)
            {
                primaryKey = Controls.None;
                for (int index = 0; index < 4; index++)
                {
                    if ((active & ControlsRead[index]) == 0) continue;
                    primaryKey = ControlsRead[index];
                    break;
                }
            }
            return new InputPose(active, primaryKey, mouse, liveUntil > now, down & Controls.Keyboard);
        }

        private static double Clamp(double value, double min, double max)
        {
            return Math.Max(min, Math.Min(max, value));
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint
        {
            internal int X, Y;
        }

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int virtualKey);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetCursorPos(out NativePoint point);
    }
}
