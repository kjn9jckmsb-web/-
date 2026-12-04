using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DesktopPetProfiles
{
    internal static class PetHands
    {
        private static readonly Geometry Cuff = Shape(
            "M-2.8,-1.35 Q0,-.75 2.8,-1.35 L2.68,.70 Q1.98,1.50 1.06,1.18 " +
            "Q0,1.84 -1.05,1.18 Q-2.04,1.50 -2.68,.70 Z");

        internal static void Sleeve(DrawingContext drawing, Geometry desk, Point shoulder, Point elbow, Point wrist,
            double handAngle, Brush fill, Brush shadow, Pen outline, Pen fold, BitmapSource texture)
        {
            Vector upper = elbow - shoulder;
            Vector forearm = wrist - elbow;
            upper.Normalize();
            forearm.Normalize();

            Vector shoulderSide = Across(upper);
            Vector elbowSide = Across(upper + forearm);
            elbowSide.Normalize();
            Vector handAxis = new RotateTransform(handAngle).Value.Transform(new Vector(0, 1));
            Vector wristSide = Across(handAxis);

            var sleeve = new StreamGeometry();
            using (var path = sleeve.Open())
            {
                Point upperOutside = shoulder - shoulderSide * 3.75;
                Point elbowOutside = elbow - elbowSide * 3.55;
                Point outerWrist = wrist - wristSide * 2.33;
                Point innerWrist = wrist + wristSide * 2.33;
                Point elbowInside = elbow + elbowSide * 3.12;
                Point upperInside = shoulder + shoulderSide * 3.45;
                Vector elbowTangent = (wrist - shoulder) * .18;

                path.BeginFigure(upperOutside, true, true);
                path.BezierTo(upperOutside + upper * 2.4, elbowOutside - elbowTangent, elbowOutside, true, true);
                path.BezierTo(elbowOutside + elbowTangent, outerWrist - handAxis * 2.85, outerWrist, true, true);
                path.LineTo(innerWrist, true, false);
                path.BezierTo(innerWrist - handAxis * 2.85, elbowInside + elbowTangent, elbowInside, true, true);
                path.BezierTo(elbowInside - elbowTangent, upperInside + upper * 2.4, upperInside, true, true);
                // The shoulder joins the matching fabric already painted in the portrait.
                path.QuadraticBezierTo(shoulder - upper * 1.5, upperOutside, false, false);
            }

            drawing.PushClip(desk);
            drawing.PushTransform(new TranslateTransform(.22, 1.18));
            drawing.DrawGeometry(shadow, null, sleeve);
            drawing.Pop();
            drawing.Pop();

            drawing.DrawGeometry(fill, null, sleeve);
            if (texture != null)
            {
                Vector span = wrist - shoulder;
                double angle = Math.Atan2(span.Y, span.X) * 180 / Math.PI;
                drawing.PushClip(sleeve);
                drawing.PushTransform(new TranslateTransform(shoulder.X, shoulder.Y));
                drawing.PushTransform(new RotateTransform(angle));
                drawing.DrawImage(texture, new Rect(-1.2, -4.1, span.Length + 2.1, 8.2));
                drawing.Pop();
                drawing.Pop();
                drawing.Pop();
            }
            drawing.DrawGeometry(null, outline, sleeve);
            drawing.DrawLine(fold, elbow - elbowSide * 2.3 + forearm * .45, elbow - elbowSide * .85 + forearm * 1.56);
        }

        internal static void Grip(DrawingContext drawing, Point wrist, double angle, double indexPress, double middlePress,
            Brush skin, Brush cuff, Pen outline, Pen crease)
        {
            var grip = new StreamGeometry();
            double index = .57 * indexPress;
            double middle = .53 * middlePress;
            using (var path = grip.Open())
            {
                path.BeginFigure(new Point(-1.96, .46), true, true);
                path.BezierTo(new Point(-2.19, 1.73), new Point(-2.92, 3.13), new Point(-2.64, 4.85), true, true);
                path.QuadraticBezierTo(new Point(-2.50, 5.86), new Point(-1.68, 5.58), true, true);
                path.BezierTo(new Point(-1.60, 6.62 + middle), new Point(-.88, 7.09 + middle),
                    new Point(-.37, 6.44 + middle), true, true);
                path.BezierTo(new Point(.06, 7.26 + index), new Point(1.08, 7.20 + index),
                    new Point(1.25, 6.20 + index), true, true);
                path.QuadraticBezierTo(new Point(1.35, 5.24), new Point(1.53, 4.88), true, true);
                path.BezierTo(new Point(2.12, 5.22), new Point(2.91, 4.76), new Point(2.93, 4.01), true, true);
                path.BezierTo(new Point(2.90, 3.40), new Point(2.26, 2.67), new Point(2.14, 2.07), true, true);
                path.QuadraticBezierTo(new Point(1.97, 1.05), new Point(1.90, .46), true, true);
            }
            drawing.PushTransform(new TranslateTransform(wrist.X, wrist.Y));
            drawing.PushTransform(new RotateTransform(angle));
            drawing.DrawGeometry(skin, outline, grip);
            drawing.DrawLine(crease, new Point(-.41, 5.31 + middle * .40), new Point(-.37, 6.28 + middle));
            drawing.DrawLine(crease, new Point(-1.72, 4.87), new Point(-1.68, 5.45));
            drawing.DrawGeometry(cuff, outline, Cuff);
            drawing.Pop();
            drawing.Pop();
        }

        internal static void Keyboard(DrawingContext drawing, Point wrist, double angle, Point index, Point middle, Point ring,
            Brush skin, Brush cuff, Pen outline)
        {
            var hand = new StreamGeometry();
            using (var path = hand.Open())
            {
                Point thumbBase = wrist + new Vector(-2.32, 1.67);
                path.BeginFigure(wrist + new Vector(-2.0, .38), true, true);
                path.QuadraticBezierTo(thumbBase, wrist + new Vector(-3.49, 2.49), true, true);
                path.BezierTo(wrist + new Vector(-4.58, 3.24), wrist + new Vector(-3.93, 4.34),
                    wrist + new Vector(-2.87, 3.68), true, true);
                Finger(path, index, FingerWeb(index, middle));
                Finger(path, middle, FingerWeb(middle, ring));
                Finger(path, ring, wrist + new Vector(3.01, 3.12));
                path.QuadraticBezierTo(wrist + new Vector(2.67, 1.03), wrist + new Vector(2.04, .26), true, true);
                path.QuadraticBezierTo(wrist + new Vector(0, -.31), wrist + new Vector(-2.0, .38), true, true);
            }

            drawing.DrawGeometry(skin, outline, hand);
            drawing.PushTransform(new TranslateTransform(wrist.X, wrist.Y));
            drawing.PushTransform(new RotateTransform(angle));
            drawing.DrawGeometry(cuff, outline, Cuff);
            drawing.Pop();
            drawing.Pop();
        }

        private static Vector Across(Vector direction)
        {
            return new Vector(direction.Y, -direction.X);
        }

        private static Point FingerWeb(Point left, Point right)
        {
            double webHeight = Math.Min(left.Y, right.Y) - 1.25 + .23 * Math.Abs(left.Y - right.Y);
            return new Point((left.X + right.X) * .5, webHeight);
        }

        private static void Finger(StreamGeometryContext path, Point tip, Point next)
        {
            path.QuadraticBezierTo(tip + new Vector(-.99, -.59), tip + new Vector(-1.06, .02), true, true);
            path.BezierTo(tip + new Vector(-1.02, 1.19), tip + new Vector(.98, 1.18),
                tip + new Vector(1.08, .02), true, true);
            path.QuadraticBezierTo(tip + new Vector(1.17, -.74), next, true, true);
        }

        private static Geometry Shape(string path)
        {
            var geometry = Geometry.Parse(path);
            geometry.Freeze();
            return geometry;
        }
    }
}
