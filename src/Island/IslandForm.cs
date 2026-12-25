using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PengingatSholat
{
    public class IslandForm : Form
    {
        private const float AnimationDuration = 400;
        private const int DpiChangedMessage = 0x02E0;

        private readonly Timer animationTimer = new Timer();
        private readonly Timer fullScreenTimer = new Timer { Interval = 2000 };
        private readonly Stopwatch clock = new Stopwatch();
        private IslandContent content;
        private Bitmap contentImage;
        private SizeF startSize;
        private SizeF size;
        private float scale;
        private bool isAnimating;

        public event EventHandler<IslandButton> ButtonClicked;

        public IslandForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            animationTimer.Tick += OnAnimationTick;
            fullScreenTimer.Tick += OnFullScreenTick;
            SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams p = base.CreateParams;
                p.ExStyle |= LayeredWindow.ExtendedStyle;
                return p;
            }
        }

        public void UpdateContent(IslandContent newContent)
        {
            bool shapeChanged = content != null && content.Shape != newContent.Shape;
            content = newContent;

            if (shapeChanged)
            {
                startSize = size;
                clock.Restart();
                isAnimating = LayeredWindow.AnimationsEnabled();
            }

            RedrawContent();
            RedrawFrame();
            UpdateVisibility(FullScreen.IsActive());
            fullScreenTimer.Start();
        }

        private void RedrawContent()
        {
            scale = LayeredWindow.ScaleOf(this);
            content.Seconds = clock.ElapsedMilliseconds / 1000f;
            contentImage?.Dispose();
            contentImage = IslandPainter.DrawContent(content, scale);
        }

        private void RedrawFrame()
        {
            float elapsed = isAnimating
                ? Math.Min(clock.ElapsedMilliseconds, AnimationDuration)
                : AnimationDuration;
            isAnimating = elapsed < AnimationDuration;

            SizeF targetSize = IslandLayout.SizeOf(content.Shape);
            float progress = Animation.EaseOut(elapsed / AnimationDuration);
            float opacity = Math.Min(1, Math.Max(0, (elapsed - 80) / 280));

            size = new SizeF(
                Animation.Interpolate(startSize.Width, targetSize.Width, progress),
                Animation.Interpolate(startSize.Height, targetSize.Height, progress)
            );

            using (Bitmap image = IslandPainter.DrawFrame(contentImage, size, opacity, scale))
            {
                LayeredWindow.Display(this, image, TopCenter(image.Size));
            }

            UpdateTimer();
        }

        private void UpdateTimer()
        {
            bool isWaving =
                content.Shape == IslandShape.Adhan
                && content.IsAudible
                && LayeredWindow.AnimationsEnabled();

            animationTimer.Interval = isAnimating ? 15 : 60;
            animationTimer.Enabled = isAnimating || isWaving;
        }

        private void UpdateVisibility(bool fullScreen)
        {
            Visible = IslandLayout.IsVisible(content.Shape, fullScreen || !content.AlwaysVisible);
        }

        private Point TopCenter(Size imageSize)
        {
            Rectangle screen = Screen.PrimaryScreen.WorkingArea;

            return new Point(
                screen.Left + (screen.Width - imageSize.Width) / 2,
                screen.Top + (int)(12 * scale)
            );
        }

        private IslandButton ButtonAt(MouseEventArgs e)
        {
            if (isAnimating)
            {
                return IslandButton.None;
            }

            return IslandLayout.ButtonAt(content.Shape, new PointF(e.X / scale, e.Y / scale));
        }

        private void OnAnimationTick(object sender, EventArgs e)
        {
            if (content.Shape == IslandShape.Adhan)
            {
                RedrawContent();
            }

            RedrawFrame();
        }

        private void OnFullScreenTick(object sender, EventArgs e)
        {
            UpdateVisibility(FullScreen.IsActive());
        }

        private void OnDisplayChanged(object sender, EventArgs e)
        {
            if (content != null)
            {
                UpdateContent(content);
            }
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);

            if (m.Msg == DpiChangedMessage)
            {
                OnDisplayChanged(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Cursor = ButtonAt(e) == IslandButton.None ? Cursors.Default : Cursors.Hand;
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            IslandButton button = ButtonAt(e);

            if (e.Button == MouseButtons.Left && button != IslandButton.None)
            {
                ButtonClicked?.Invoke(this, button);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
                animationTimer.Dispose();
                fullScreenTimer.Dispose();
                contentImage?.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
