using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace TSP_City_Traffic_Routing_System
{
    // Visual polish only: animations, hover feedback and render caching.
    // Nothing in this file changes routing, selection or any other behaviour.
    public partial class Form1
    {
        private readonly System.Windows.Forms.Timer fxTimer = new System.Windows.Forms.Timer();
        private readonly Stopwatch fxClock = Stopwatch.StartNew();
        private double fxLastTick;
        private bool fxEnabled = true;          // false when Windows "Show animations" is off

        private const int FastFrameMs = 16;     // while something is moving
        private const int IdleFrameMs = 33;     // gentle ambient effects only

        // Route draw-in and the marker that travels along the finished route.
        private List<int>? fxRouteRef;
        private double fxRouteStart;
        private double fxRouteDuration = 1000;
        private const double TravelerSpeed = 0.11;  // px per ms

        // Springy city dots.
        private readonly Dictionary<int, float> dotRadius = new Dictionary<int, float>();
        private readonly Dictionary<int, float> dotVelocity = new Dictionary<int, float>();
        private readonly Dictionary<int, float> dotTarget = new Dictionary<int, float>();

        // Ripples when a city becomes the start or a destination.
        private readonly List<(int cityId, Color color, double start)> ripples = new List<(int, Color, double)>();
        private const double RippleMs = 650;
        private bool fxSelectionTracked;
        private int? fxLastStartId;
        private HashSet<int> fxLastDestinations = new HashSet<int>();

        // Button hover blend (0 = rest, 1 = hovered).
        private readonly Dictionary<Button, float> buttonHover = new Dictionary<Button, float>();
        private bool applyingButtonColor;
        private const float ButtonFadeMs = 140;

        // Status box flash.
        private double statusFlashStart = -1;
        private Color statusFlashFrom;
        private Color statusTarget;
        private const double StatusFlashMs = 550;

        // Scaled map kept in memory so animation frames stay cheap.
        private Bitmap? mapCache;
        private RectangleF mapCacheRect;

        private static readonly Color PrimaryBlue = Color.FromArgb(37, 99, 235);
        private static readonly Color PrimaryBlueHover = Color.FromArgb(29, 78, 216);
        private static readonly Color DisabledGray = Color.FromArgb(170, 180, 200);
        private static readonly Color SecondaryHover = Color.FromArgb(239, 246, 255);
        private static readonly Color SecondaryBorder = Color.FromArgb(200, 208, 222);
        private static readonly Color SecondaryBorderHover = Color.FromArgb(147, 180, 250);

        private double Now => fxClock.Elapsed.TotalMilliseconds;

        // Opacity must be set before the window exists: changing it afterwards
        // recreates the main window's handle, which ends the application.
        private bool fxFadePrepared;

        protected override void CreateHandle()
        {
            if (!fxFadePrepared)
            {
                fxFadePrepared = true;
                fxEnabled = ClientAreaAnimationEnabled();
                PrepareFadeIn(this, 260);
            }

            base.CreateHandle();
        }

        protected override void OnLoad(EventArgs e)
        {
            fxTimer.Interval = FastFrameMs;
            fxTimer.Tick += FxTick;

            foreach (Button button in new[] { btnFindRoute, btnRouteDetails, btnSelectAll, btnClear })
                AttachButtonHover(button);

            lblStatus.TextChanged += (s, args) =>
            {
                statusFlashStart = -1;            // let SetStatus finish setting colours first
                if (IsHandleCreated)
                    BeginInvoke(StartStatusFlash);
            };
            lblStatus.Paint += lblStatus_PaintAccent;

            panelSide.Paint += (s, args) =>
            {
                using Pen divider = new Pen(Color.FromArgb(226, 232, 240));
                args.Graphics.DrawLine(divider, 0, 0, 0, panelSide.ClientSize.Height);
            };

            Resize += (s, args) =>
            {
                if (WindowState != FormWindowState.Minimized)
                    EnsureFx();
            };

            FormClosed += (s, args) =>
            {
                fxTimer.Stop();
                fxTimer.Dispose();
                mapCache?.Dispose();
            };

            base.OnLoad(e);
        }

        // ---------- frame loop ----------

        private void EnsureFx()
        {
            if (IsDisposed || fxTimer.Enabled)
                return;

            fxLastTick = Now;
            fxTimer.Start();
        }

        private void FxTick(object? sender, EventArgs e)
        {
            if (WindowState == FormWindowState.Minimized)
            {
                fxTimer.Stop();
                return;
            }

            double now = Now;
            float dt = (float)Math.Clamp(now - fxLastTick, 0, 50);
            fxLastTick = now;

            bool routeDrawing = route.Count >= 2 && now - fxRouteStart < fxRouteDuration;
            bool canvasMoving = StepDots() | ripples.Count > 0 | routeDrawing;
            bool buttonsMoving = StepButtons(dt);
            bool statusMoving = StepStatus(now);
            bool ambient = fxEnabled && (startCity != null || route.Count >= 2);

            if (canvasMoving || ambient)
                mapCanvas.Invalidate();

            bool fast = canvasMoving || buttonsMoving || statusMoving;

            if (!fast && !ambient)
            {
                fxTimer.Stop();
                return;
            }

            int interval = fast ? FastFrameMs : IdleFrameMs;
            if (fxTimer.Interval != interval)
                fxTimer.Interval = interval;
        }

        // ---------- map ----------

        private void DrawCachedMap(Graphics g, RectangleF rect, Image image)
        {
            int x = (int)Math.Floor(rect.X);
            int y = (int)Math.Floor(rect.Y);

            if (mapCache == null || mapCacheRect != rect)
            {
                float offsetX = rect.X - x;
                float offsetY = rect.Y - y;

                mapCache?.Dispose();
                mapCache = new Bitmap(
                    Math.Max(1, (int)Math.Ceiling(rect.Width + offsetX)),
                    Math.Max(1, (int)Math.Ceiling(rect.Height + offsetY)),
                    PixelFormat.Format32bppPArgb);

                using (Graphics cg = Graphics.FromImage(mapCache))
                {
                    cg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    cg.DrawImage(image, new RectangleF(offsetX, offsetY, rect.Width, rect.Height));
                }

                mapCacheRect = rect;
            }

            InterpolationMode oldInterpolation = g.InterpolationMode;
            PixelOffsetMode oldOffset = g.PixelOffsetMode;

            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(mapCache, new Rectangle(x, y, mapCache.Width, mapCache.Height));

            g.InterpolationMode = oldInterpolation;
            g.PixelOffsetMode = oldOffset;
        }

        // ---------- route ----------

        private void RenderRoute(Graphics g, PointF[] points)
        {
            float[] cumulative = CumulativeLengths(points);
            float total = cumulative[cumulative.Length - 1];

            if (!ReferenceEquals(route, fxRouteRef))
            {
                fxRouteRef = route;
                fxRouteStart = Now;
                EnsureFx();
            }

            fxRouteDuration = Math.Clamp(total * 1.6, 700, 1700);

            double elapsed = Now - fxRouteStart;
            double progress = fxEnabled ? Math.Clamp(elapsed / fxRouteDuration, 0, 1) : 1;
            float drawn = total * (float)EaseInOutCubic(progress);

            PointF[] visible = progress >= 1 ? points : Truncate(points, cumulative, drawn);

            if (visible.Length >= 2)
            {
                using Pen glow = RoundPen(Color.FromArgb(70, routeColor), 11);
                using Pen pen = RoundPen(routeColor, 4);

                g.DrawLines(glow, visible);
                g.DrawLines(pen, visible);
            }

            if (!fxEnabled || total <= 0)
                return;

            // The tip of the line while drawing, then a marker looping the tour.
            PointF marker = progress < 1
                ? visible[visible.Length - 1]
                : PointAt(points, cumulative, (float)(((elapsed - fxRouteDuration) * TravelerSpeed) % total));

            DrawTraveler(g, marker);
        }

        private void DrawTraveler(Graphics g, PointF p)
        {
            using SolidBrush halo = new SolidBrush(Color.FromArgb(70, routeColor));
            using SolidBrush core = new SolidBrush(Color.White);
            using Pen ring = new Pen(routeColor, 2.2f);

            g.FillEllipse(halo, p.X - 9, p.Y - 9, 18, 18);
            g.FillEllipse(core, p.X - 4.5f, p.Y - 4.5f, 9, 9);
            g.DrawEllipse(ring, p.X - 4.5f, p.Y - 4.5f, 9, 9);
        }

        private static Pen RoundPen(Color color, float width)
        {
            return new Pen(color, width)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };
        }

        private static float[] CumulativeLengths(PointF[] points)
        {
            float[] cumulative = new float[points.Length];

            for (int i = 1; i < points.Length; i++)
            {
                float dx = points[i].X - points[i - 1].X;
                float dy = points[i].Y - points[i - 1].Y;
                cumulative[i] = cumulative[i - 1] + (float)Math.Sqrt(dx * dx + dy * dy);
            }

            return cumulative;
        }

        private static PointF[] Truncate(PointF[] points, float[] cumulative, float length)
        {
            List<PointF> result = new List<PointF> { points[0] };

            for (int i = 1; i < points.Length; i++)
            {
                if (cumulative[i] <= length)
                {
                    result.Add(points[i]);
                    continue;
                }

                result.Add(PointAt(points, cumulative, length));
                break;
            }

            return result.ToArray();
        }

        private static PointF PointAt(PointF[] points, float[] cumulative, float length)
        {
            for (int i = 1; i < points.Length; i++)
            {
                if (cumulative[i] < length)
                    continue;

                float segment = cumulative[i] - cumulative[i - 1];
                float t = segment > 0 ? (length - cumulative[i - 1]) / segment : 0;

                return new PointF(
                    points[i - 1].X + (points[i].X - points[i - 1].X) * t,
                    points[i - 1].Y + (points[i].Y - points[i - 1].Y) * t);
            }

            return points[points.Length - 1];
        }

        // ---------- cities ----------

        private float AnimatedRadius(vertices city, float target)
        {
            dotTarget[city.id] = target;

            if (!fxEnabled)
                return target;

            if (!dotRadius.TryGetValue(city.id, out float radius))
            {
                dotRadius[city.id] = target;
                return target;
            }

            if (Math.Abs(radius - target) > 0.01f)
                EnsureFx();

            return radius;
        }

        private bool StepDots()
        {
            bool moving = false;

            foreach (int id in dotTarget.Keys)
            {
                float target = dotTarget[id];
                float radius = dotRadius.TryGetValue(id, out float r) ? r : target;
                float velocity = dotVelocity.TryGetValue(id, out float v) ? v : 0;

                // A lightly damped spring gives a small, natural overshoot.
                velocity = (velocity + (target - radius) * 0.2f) * 0.7f;
                radius += velocity;

                if (Math.Abs(target - radius) < 0.02f && Math.Abs(velocity) < 0.02f)
                {
                    radius = target;
                    velocity = 0;
                }
                else
                {
                    moving = true;
                }

                dotRadius[id] = radius;
                dotVelocity[id] = velocity;
            }

            return moving;
        }

        private void TrackSelectionChanges()
        {
            int? startId = startCity?.id;
            HashSet<int> current = destinations.Select(city => city.id).ToHashSet();

            if (fxSelectionTracked && fxEnabled)
            {
                double now = Now;

                if (startId != null && startId != fxLastStartId)
                    ripples.Add((startId.Value, startColor, now));

                int stagger = 0;
                foreach (vertices city in destinations)
                {
                    if (!fxLastDestinations.Contains(city.id))
                        ripples.Add((city.id, destinationColor, now + 22 * stagger++));
                }

                if (ripples.Count > 0)
                    EnsureFx();
            }

            fxSelectionTracked = true;
            fxLastStartId = startId;
            fxLastDestinations = current;
        }

        private void DrawEffects(Graphics g, RectangleF rect)
        {
            if (!fxEnabled)
                return;

            double now = Now;

            // Soft, slow pulse around the start city.
            if (startCity != null && cityPoints.ContainsKey(startCity.id))
            {
                PointF p = GetCityPoint(startCity, rect);
                double phase = (now % 2200) / 2200;
                float radius = 10 + 13 * (float)EaseOutCubic(phase);
                int alpha = (int)(130 * Math.Pow(1 - phase, 2));

                using Pen pulse = new Pen(Color.FromArgb(alpha, startColor), 2);
                g.DrawEllipse(pulse, p.X - radius, p.Y - radius, radius * 2, radius * 2);

                EnsureFx();
            }

            ripples.RemoveAll(r => now - r.start > RippleMs);

            foreach ((int cityId, Color color, double start) in ripples)
            {
                double t = (now - start) / RippleMs;

                if (t < 0 || !cityPoints.ContainsKey(cityId))
                    continue;

                vertices? city = cities.Find(c => c.id == cityId);
                if (city == null)
                    continue;

                PointF p = GetCityPoint(city, rect);
                float radius = 8 + 16 * (float)EaseOutCubic(t);
                int alpha = (int)(190 * (1 - t));

                using Pen ring = new Pen(Color.FromArgb(alpha, color), 2);
                g.DrawEllipse(ring, p.X - radius, p.Y - radius, radius * 2, radius * 2);
            }
        }

        // ---------- buttons ----------

        private void AttachButtonHover(Button button)
        {
            buttonHover[button] = 0;

            button.MouseEnter += (s, e) => EnsureFx();
            button.MouseLeave += (s, e) => EnsureFx();
            button.EnabledChanged += (s, e) => EnsureFx();
            button.BackColorChanged += (s, e) =>
            {
                if (!applyingButtonColor)
                    ApplyButtonColor(button);
            };

            ApplyButtonColor(button);
        }

        private bool IsPrimary(Button button) => button == btnFindRoute || button == btnRouteDetails;

        private bool StepButtons(float dt)
        {
            bool moving = false;

            foreach (Button button in buttonHover.Keys.ToList())
            {
                bool hovered = button.Enabled &&
                    button.IsHandleCreated &&
                    button.ClientRectangle.Contains(button.PointToClient(Cursor.Position));

                float target = hovered ? 1 : 0;
                float value = buttonHover[button];

                if (value == target)
                    continue;

                float step = fxEnabled ? dt / ButtonFadeMs : 1;
                value = target > value
                    ? Math.Min(target, value + step)
                    : Math.Max(target, value - step);

                buttonHover[button] = value;
                ApplyButtonColor(button);

                if (value != target)
                    moving = true;
            }

            return moving;
        }

        private void ApplyButtonColor(Button button)
        {
            float t = (float)EaseOutCubic(buttonHover.TryGetValue(button, out float h) ? h : 0);

            Color rest, hover;

            if (IsPrimary(button))
            {
                rest = button.Enabled ? PrimaryBlue : DisabledGray;
                hover = button.Enabled ? PrimaryBlueHover : DisabledGray;
            }
            else
            {
                rest = Color.White;
                hover = SecondaryHover;
            }

            Color color = Lerp(rest, hover, t);

            applyingButtonColor = true;

            button.BackColor = color;
            button.FlatAppearance.MouseOverBackColor = color;
            button.FlatAppearance.MouseDownBackColor = IsPrimary(button)
                ? Lerp(color, Color.Black, 0.18f)
                : Color.FromArgb(219, 234, 254);

            if (!IsPrimary(button))
                button.FlatAppearance.BorderColor = Lerp(SecondaryBorder, SecondaryBorderHover, t);

            applyingButtonColor = false;
        }

        // ---------- status ----------

        private void StartStatusFlash()
        {
            if (IsDisposed)
                return;

            statusTarget = lblStatus.BackColor;

            if (!fxEnabled)
                return;

            statusFlashFrom = Lerp(statusTarget, lblStatus.ForeColor, 0.16f);
            statusFlashStart = Now;
            lblStatus.BackColor = statusFlashFrom;

            EnsureFx();
        }

        private bool StepStatus(double now)
        {
            if (statusFlashStart < 0)
                return false;

            double t = (now - statusFlashStart) / StatusFlashMs;

            if (t >= 1)
            {
                lblStatus.BackColor = statusTarget;
                statusFlashStart = -1;
                return false;
            }

            lblStatus.BackColor = Lerp(statusFlashFrom, statusTarget, (float)EaseOutCubic(t));
            return true;
        }

        private void lblStatus_PaintAccent(object? sender, PaintEventArgs e)
        {
            using SolidBrush accent = new SolidBrush(Color.FromArgb(170, lblStatus.ForeColor));
            e.Graphics.FillRectangle(accent, 0, 0, 3, lblStatus.Height);
        }

        // ---------- windows ----------

        private void PrepareFadeIn(Form form, int durationMs = 180)
        {
            if (!fxEnabled)
                return;

            form.Opacity = 0;

            form.Shown += (s, e) =>
            {
                Stopwatch clock = Stopwatch.StartNew();
                System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 15 };

                timer.Tick += (ts, te) =>
                {
                    double t = Math.Min(1, clock.Elapsed.TotalMilliseconds / durationMs);

                    if (form.IsDisposed)
                    {
                        timer.Dispose();
                        return;
                    }

                    form.Opacity = t >= 1 ? 1 : EaseOutCubic(t);

                    if (t >= 1)
                    {
                        timer.Stop();
                        timer.Dispose();
                    }
                };

                timer.Start();
            };
        }

        // ---------- helpers ----------

        private static double EaseOutCubic(double t) => 1 - Math.Pow(1 - Math.Clamp(t, 0, 1), 3);

        private static double EaseInOutCubic(double t)
        {
            t = Math.Clamp(t, 0, 1);
            return t < 0.5 ? 4 * t * t * t : 1 - Math.Pow(-2 * t + 2, 3) / 2;
        }

        private static Color Lerp(Color a, Color b, float t)
        {
            t = Math.Clamp(t, 0f, 1f);

            return Color.FromArgb(
                (int)Math.Round(a.A + (b.A - a.A) * t),
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }

        // Honour the Windows "Show animations in Windows" setting.
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SystemParametersInfo(uint action, uint param, ref bool value, uint winIni);

        private static bool ClientAreaAnimationEnabled()
        {
            const uint SPI_GETCLIENTAREAANIMATION = 0x1042;
            bool enabled = true;

            try
            {
                if (!SystemParametersInfo(SPI_GETCLIENTAREAANIMATION, 0, ref enabled, 0))
                    return true;
            }
            catch
            {
                return true;
            }

            return enabled;
        }
    }
}
