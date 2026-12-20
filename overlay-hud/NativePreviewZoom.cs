using System;

namespace OverlayHUD
{
    // All offsets are in menu units relative to the centre of the preview frame.
    // Zoom is local to one editor session and never participates in HUD layout.
    internal sealed class NativePreviewZoom
    {
        internal const float Maximum = 4;
        internal float Factor { get; private set; } = 1;
        internal float Scale { get; private set; }
        internal float X { get; private set; }
        internal float Y { get; private set; }
        private bool followHud = true;
        private float hudX, hudY, halfWidth, halfHeight;

        internal void Reset()
        {
            Factor = 1;
            followHud = true;
        }

        internal void Step(int direction, float? mouseX = null, float? mouseY = null)
        {
            float next = Math.Max(1, Math.Min(Maximum, Factor + .5f * Math.Sign(direction)));
            if (next == Factor) return;

            // Wheel over a detail keeps it under the cursor. Buttons and scrolling
            // over empty space focus the actual HUD, even with a corner anchor.
            followHud = true;
            if (next > 1 && mouseX is float x && mouseY is float y &&
                Math.Abs(x - hudX) <= halfWidth && Math.Abs(y - hudY) <= halfHeight)
            {
                X = x + (X - x) * next / Factor;
                Y = y + (Y - y) * next / Factor;
                followHud = false;
            }
            Factor = next;
        }

        internal void Pan(float dx, float dy)
        {
            if (Factor == 1 || (dx == 0 && dy == 0)) return;
            followHud = false;
            X += dx;
            Y += dy;
        }

        internal void StopFollowingHud() => followHud = false;

        internal void Fit(float frameWidth, float frameHeight, float viewWidth, float viewHeight,
            float centerX, float centerY, float width, float height)
        {
            Scale = Math.Min(frameWidth / viewWidth, frameHeight / viewHeight) * Factor;
            halfWidth = width * Scale / 2;
            halfHeight = height * Scale / 2;
            X = Offset(X, frameWidth, viewWidth * Scale, centerX * Scale, halfWidth);
            Y = Offset(Y, frameHeight, viewHeight * Scale, centerY * Scale, halfHeight);
            hudX = centerX * Scale + X;
            hudY = centerY * Scale + Y;
        }

        private float Offset(float position, float frame, float view, float center, float halfSize)
        {
            if (Factor == 1) return 0;
            // Keep at least part of the HUD in reach and never drag past the
            // virtual screen. A letterboxed axis stays centred until it fills.
            float limit = Math.Max(0, (view - frame) / 2);
            float travel = Math.Max(halfSize, frame / 2) - Math.Min(halfSize, 12);
            float offset = followHud ? -center : Math.Max(-center - travel, Math.Min(-center + travel, position));
            return Math.Max(-limit, Math.Min(limit, offset));
        }
    }
}
