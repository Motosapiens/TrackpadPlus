using System;
using System.Windows.Forms;

namespace TrackpadPlus
{
    /// <summary>
    /// Detects 3- and 4-finger swipes (fired once, mid-gesture, when the fingers have travelled far enough),
    /// taps (fired on lift if the fingers barely moved and were down briefly) and, when enabled,
    /// three finger drag (left button held while three fingers move the pointer, like macOS).
    /// </summary>
    public class GestureEngine
    {
        public Func<Settings> GetSettings;
        public event Action<string> Recognized;   // gesture key, e.g. "3.up"
        public event Action<bool> DragChanged;    // three finger drag started / ended

        const double DragStartDistance = 0.015;   // pad heights moved before the button goes down

        bool touching, fired, clicked;
        int maxCount;
        DateTime downAt, lastFrameAt;
        double startX, startY, maxMove;

        bool dragging, paused;
        DateTime pausedAt;
        double lastX, lastY, accX, accY;
        int releaseDelayMs = 500;

        public bool Dragging { get { return dragging; } }

        public void Process(TouchFrame f, double aspect)
        {
            var s = GetSettings();
            int n = f.Contacts.Count;
            lastFrameAt = DateTime.UtcNow;
            releaseDelayMs = s.DragReleaseMs;
            if (f.ButtonDown) clicked = true;

            if (dragging)
            {
                // Like macOS: lifting the fingers only pauses the drag. Putting three fingers back within
                // the release delay continues it; a physical click, four fingers or the delay running out drops it.
                if (f.ButtonDown || n >= 4) EndDrag();
                else if (n != 3 && !paused) { paused = true; pausedAt = DateTime.UtcNow; }
                else if (paused && n != 3 && (DateTime.UtcNow - pausedAt).TotalMilliseconds > releaseDelayMs) EndDrag();
            }

            if (n > 0 && !touching)
            {
                touching = true; fired = dragging; clicked = f.ButtonDown;
                maxCount = 0; downAt = f.Time;
            }
            if (!touching) return;

            if (n > 0)
            {
                double cx, cy;
                Centroid(f, aspect, out cx, out cy);
                if (n > maxCount)
                {
                    // more fingers landed: restart measuring from here
                    maxCount = n; startX = cx; startY = cy; maxMove = 0;
                }
                else if (n == maxCount)
                {
                    double dx = cx - startX, dy = cy - startY;
                    double dist = Math.Sqrt(dx * dx + dy * dy);
                    if (dist > maxMove) maxMove = dist;

                    if (n == 3 && s.ThreeFingerDrag)
                    {
                        if (dragging && paused) { paused = false; lastX = cx; lastY = cy; }   // fingers back: continue
                        else if (dragging) MoveDrag(cx, cy, s.DragSpeed);
                        else if (!fired && !clicked && dist >= DragStartDistance) StartDrag(cx, cy);
                    }
                    else if (!fired && (n == 3 || n == 4) && dist >= s.SwipeThreshold)
                    {
                        fired = true;
                        string dir = Math.Abs(dx) > Math.Abs(dy) ? (dx > 0 ? "right" : "left") : (dy > 0 ? "down" : "up");
                        Raise(n + "." + dir);
                    }
                }
                return;
            }

            // all fingers lifted
            touching = false;
            double ms = (f.Time - downAt).TotalMilliseconds;
            if (!fired && !clicked && (maxCount == 3 || maxCount == 4) && ms <= s.TapMaxMs && maxMove < 0.05)
                Raise(maxCount + ".tap");
        }

        /// <summary>Releases the button if frames stopped arriving (trackpad switched off mid-drag).</summary>
        public void Watchdog()
        {
            if (!dragging) return;
            var now = DateTime.UtcNow;
            if (paused && (now - pausedAt).TotalMilliseconds > releaseDelayMs) EndDrag();
            else if (!paused && (now - lastFrameAt).TotalMilliseconds > 700) { EndDrag(); touching = false; }
        }

        public void Reset()
        {
            if (dragging) EndDrag();
            touching = false;
        }

        void StartDrag(double cx, double cy)
        {
            dragging = true; paused = false; fired = true;   // no tap or swipe for this touch
            lastX = cx; lastY = cy; accX = accY = 0;
            Actions.MouseButton(true);
            var h = DragChanged;
            if (h != null) h(true);
        }

        void MoveDrag(double cx, double cy, double speed)
        {
            // pad heights -> pixels: one pad height ≈ 1.2 screen heights at 100% speed
            double scale = Screen.PrimaryScreen.Bounds.Height * 1.2 * speed;
            accX += (cx - lastX) * scale;
            accY += (cy - lastY) * scale;
            lastX = cx; lastY = cy;
            int mx = (int)accX, my = (int)accY;
            if (mx == 0 && my == 0) return;
            accX -= mx; accY -= my;
            Actions.MoveRelative(mx, my);
        }

        void EndDrag()
        {
            dragging = false; paused = false;
            Actions.MouseButton(false);
            var h = DragChanged;
            if (h != null) h(false);
        }

        void Raise(string key)
        {
            var h = Recognized;
            if (h != null) h(key);
        }

        /// <summary>Centroid in units of pad height (x scaled by aspect so both axes match physically).</summary>
        static void Centroid(TouchFrame f, double aspect, out double x, out double y)
        {
            x = 0; y = 0;
            foreach (var c in f.Contacts) { x += c.X * aspect; y += c.Y; }
            x /= f.Contacts.Count; y /= f.Contacts.Count;
        }
    }
}
