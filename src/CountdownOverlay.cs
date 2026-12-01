using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Windows.Forms;

namespace ClipTyper
{
    public class CountdownOverlay : Form
    {
        private readonly int _totalSeconds;
        private readonly bool _playAudio;
        private double _remainingSeconds;
        private System.Windows.Forms.Timer _timer;
        private bool _isCancelled = false;

        public event EventHandler CountdownFinished;
        public event EventHandler CountdownCancelled;

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_NOACTIVATE;
                cp.ExStyle |= NativeMethods.WS_EX_TOPMOST;
                cp.ExStyle |= NativeMethods.WS_EX_TOOLWINDOW;
                return cp;
            }
        }

        public CountdownOverlay(int totalSeconds, bool playAudio)
        {
            _totalSeconds = totalSeconds > 0 ? totalSeconds : 5;
            _remainingSeconds = _totalSeconds;
            _playAudio = playAudio;

            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.Manual;
            this.ShowInTaskbar = false;
            this.TopMost = true;
            this.Size = new Size(380, 220);
            this.BackColor = Color.FromArgb(22, 25, 34);
            this.DoubleBuffered = true;

            // Center on primary screen
            Rectangle screen = Screen.PrimaryScreen.WorkingArea;
            this.Location = new Point(
                screen.Left + (screen.Width - this.Width) / 2,
                screen.Top + (screen.Height - this.Height) / 3 // Slightly above center for great visibility
            );

            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = 40; // ~25 FPS for smooth progress ring
            _timer.Tick += OnTimerTick;
        }

        public void Start()
        {
            _remainingSeconds = _totalSeconds;
            _isCancelled = false;
            this.Show();
            _timer.Start();

            if (_playAudio)
            {
                ThreadPool.QueueUserWorkItem(delegate { NativeMethods.Beep(750, 80); });
            }
        }

        private int _lastBeepSecond = -1;

        private void OnTimerTick(object sender, EventArgs e)
        {
            // Check for ESC key press to cancel countdown
            if ((NativeMethods.GetAsyncKeyState(NativeMethods.VK_ESCAPE) & 0x8000) != 0)
            {
                CancelCountdown();
                return;
            }

            _remainingSeconds -= 0.040;

            int currentSecondCeil = (int)Math.Ceiling(_remainingSeconds);
            if (currentSecondCeil != _lastBeepSecond && currentSecondCeil > 0 && currentSecondCeil < _totalSeconds)
            {
                _lastBeepSecond = currentSecondCeil;
                if (_playAudio)
                {
                    int freq = 750 + (_totalSeconds - currentSecondCeil) * 90;
                    ThreadPool.QueueUserWorkItem(delegate { NativeMethods.Beep(freq, 70); });
                }
            }

            if (_remainingSeconds <= 0)
            {
                _timer.Stop();
                if (_playAudio)
                {
                    ThreadPool.QueueUserWorkItem(delegate { NativeMethods.Beep(1350, 120); });
                }

                this.Close();
                if (CountdownFinished != null)
                {
                    CountdownFinished(this, EventArgs.Empty);
                }
                return;
            }

            this.Invalidate();
        }

        public void CancelCountdown()
        {
            if (_isCancelled) return;
            _isCancelled = true;
            _timer.Stop();
            this.Close();

            if (CountdownCancelled != null)
            {
                CountdownCancelled(this, EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            int w = this.Width;
            int h = this.Height;

            // Draw rounded card background
            using (GraphicsPath path = new GraphicsPath())
            {
                int r = 20;
                path.AddArc(1, 1, r, r, 180, 90);
                path.AddArc(w - r - 2, 1, r, r, 270, 90);
                path.AddArc(w - r - 2, h - r - 2, r, r, 0, 90);
                path.AddArc(1, h - r - 2, r, r, 90, 90);
                path.CloseFigure();

                using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(26, 30, 42)))
                {
                    g.FillPath(bgBrush, path);
                }

                // Glowing outline border
                using (Pen borderPen = new Pen(Color.FromArgb(59, 130, 246), 2f))
                {
                    g.DrawPath(borderPen, path);
                }
            }

            // Title Header
            using (Font titleFont = new Font("Segoe UI", 9.5f, FontStyle.Bold))
            using (SolidBrush titleBrush = new SolidBrush(Color.FromArgb(156, 163, 175)))
            {
                string title = "SENDING KEYSTROKES IN";
                SizeF titleSize = g.MeasureString(title, titleFont);
                g.DrawString(title, titleFont, titleBrush, (w - titleSize.Width) / 2f, 18f);
            }

            // Big Countdown Number
            int displaySeconds = Math.Max(1, (int)Math.Ceiling(_remainingSeconds));
            string secStr = displaySeconds.ToString();
            using (Font numFont = new Font("Segoe UI", 56f, FontStyle.Bold))
            using (SolidBrush numBrush = new SolidBrush(Color.FromArgb(243, 244, 246)))
            {
                SizeF numSize = g.MeasureString(secStr, numFont);
                g.DrawString(secStr, numFont, numBrush, (w - numSize.Width) / 2f, 38f);
            }

            // Smooth Progress Bar
            float progress = (float)(_remainingSeconds / _totalSeconds);
            if (progress < 0) progress = 0;
            if (progress > 1) progress = 1;

            float barWidth = w - 60;
            float barHeight = 6;
            float barX = 30;
            float barY = 150;

            // Background bar
            using (SolidBrush barBg = new SolidBrush(Color.FromArgb(45, 52, 70)))
            {
                g.FillRectangle(barBg, barX, barY, barWidth, barHeight);
            }

            // Active bar
            using (LinearGradientBrush barFill = new LinearGradientBrush(
                new PointF(barX, barY), new PointF(barX + barWidth, barY),
                Color.FromArgb(59, 130, 246), Color.FromArgb(16, 185, 129)))
            {
                g.FillRectangle(barFill, barX, barY, barWidth * progress, barHeight);
            }

            // Subtext instruction
            using (Font subFont = new Font("Segoe UI", 9.5f, FontStyle.Regular))
            using (SolidBrush subBrush = new SolidBrush(Color.FromArgb(209, 213, 219)))
            {
                string instruction = "Focus target window now  |  Press [ESC] to Cancel";
                SizeF instrSize = g.MeasureString(instruction, subFont);
                g.DrawString(instruction, subFont, subBrush, (w - instrSize.Width) / 2f, 172f);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_timer != null)
                {
                    _timer.Stop();
                    _timer.Dispose();
                }
            }
            base.Dispose(disposing);
        }
    }
}
