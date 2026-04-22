using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Lab5ColorCompare
{
    public class ColorLabForm : Form
    {
        private readonly Panel controlsPanel = new Panel();
        private readonly PictureBox pictureBox = new PictureBox();
        private readonly TrackBar rTrack = new TrackBar();
        private readonly TrackBar gTrack = new TrackBar();
        private readonly TrackBar bTrack = new TrackBar();
        private readonly Label rLabel = new Label();
        private readonly Label gLabel = new Label();
        private readonly Label bLabel = new Label();
        private readonly Label modeLabel = new Label();
        private readonly Label elapsedLabel = new Label();
        private readonly Label hintLabel = new Label();
        private readonly RadioButton singleMode = new RadioButton();
        private readonly RadioButton multiMode = new RadioButton();
        private readonly Button loadImageButton = new Button();

        private Bitmap originalBitmap;
        private CancellationTokenSource renderCts = new CancellationTokenSource();
        private int renderVersion = 0;

        public ColorLabForm()
        {
            Text = "Лаба 5: Сравнение Single и Multi потока";
            Width = 1200;
            Height = 760;
            MinimumSize = new Size(1000, 680);
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;

            BuildUi();
            originalBitmap = BuildDefaultImage(900, 620);
            QueueRender();
        }

        private void BuildUi()
        {
            controlsPanel.Dock = DockStyle.Right;
            controlsPanel.Width = 290;
            controlsPanel.Padding = new Padding(12);
            controlsPanel.BackColor = Color.FromArgb(245, 245, 245);
            Controls.Add(controlsPanel);

            pictureBox.Dock = DockStyle.Fill;
            pictureBox.BorderStyle = BorderStyle.FixedSingle;
            pictureBox.SizeMode = PictureBoxSizeMode.Zoom;
            Controls.Add(pictureBox);

            int panelX = 12;

            rLabel.Left = panelX;
            rLabel.Top = 12;
            rLabel.Width = 250;
            controlsPanel.Controls.Add(rLabel);

            rTrack.Left = panelX;
            rTrack.Top = 36;
            rTrack.Width = 250;
            rTrack.Minimum = 0;
            rTrack.Maximum = 255;
            rTrack.Value = 255;
            rTrack.TickFrequency = 5;
            rTrack.Scroll += OnSliderChanged;
            controlsPanel.Controls.Add(rTrack);

            gLabel.Left = panelX;
            gLabel.Top = 90;
            gLabel.Width = 250;
            controlsPanel.Controls.Add(gLabel);

            gTrack.Left = panelX;
            gTrack.Top = 114;
            gTrack.Width = 250;
            gTrack.Minimum = 0;
            gTrack.Maximum = 255;
            gTrack.Value = 255;
            gTrack.TickFrequency = 5;
            gTrack.Scroll += OnSliderChanged;
            controlsPanel.Controls.Add(gTrack);

            bLabel.Left = panelX;
            bLabel.Top = 168;
            bLabel.Width = 250;
            controlsPanel.Controls.Add(bLabel);

            bTrack.Left = panelX;
            bTrack.Top = 192;
            bTrack.Width = 250;
            bTrack.Minimum = 0;
            bTrack.Maximum = 255;
            bTrack.Value = 255;
            bTrack.TickFrequency = 5;
            bTrack.Scroll += OnSliderChanged;
            controlsPanel.Controls.Add(bTrack);

            modeLabel.Left = panelX;
            modeLabel.Top = 252;
            modeLabel.Width = 250;
            modeLabel.Text = "Режим обработки:";
            controlsPanel.Controls.Add(modeLabel);

            singleMode.Left = panelX;
            singleMode.Top = 282;
            singleMode.Width = 250;
            singleMode.Text = "Single thread";
            singleMode.Checked = true;
            singleMode.CheckedChanged += OnModeChanged;
            controlsPanel.Controls.Add(singleMode);

            multiMode.Left = panelX;
            multiMode.Top = 312;
            multiMode.Width = 250;
            multiMode.Text = "Multi thread (Parallel.For)";
            multiMode.CheckedChanged += OnModeChanged;
            controlsPanel.Controls.Add(multiMode);

            elapsedLabel.Left = panelX;
            elapsedLabel.Top = 360;
            elapsedLabel.Width = 250;
            elapsedLabel.Height = 40;
            controlsPanel.Controls.Add(elapsedLabel);

            loadImageButton.Left = panelX;
            loadImageButton.Top = 408;
            loadImageButton.Width = 250;
            loadImageButton.Height = 35;
            loadImageButton.Text = "Загрузить картинку";
            loadImageButton.Click += OnLoadImageClicked;
            controlsPanel.Controls.Add(loadImageButton);

        }

        private void OnLoadImageClicked(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp";
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    using (Bitmap loaded = new Bitmap(dialog.FileName))
                    {
                        originalBitmap.Dispose();
                        originalBitmap = new Bitmap(loaded);
                    }
                    QueueRender();
                }
            }
        }

        private void OnSliderChanged(object sender, EventArgs e)
        {
            QueueRender();
        }

        private void OnModeChanged(object sender, EventArgs e)
        {
            QueueRender();
        }

        private void QueueRender()
        {
            if (originalBitmap == null)
            {
                return;
            }

            rLabel.Text = "R: " + rTrack.Value;
            gLabel.Text = "G: " + gTrack.Value;
            bLabel.Text = "B: " + bTrack.Value;

            byte r = (byte)rTrack.Value;
            byte g = (byte)gTrack.Value;
            byte b = (byte)bTrack.Value;
            bool useSingleThread = singleMode.Checked;

            int version = Interlocked.Increment(ref renderVersion);
            CancellationTokenSource oldCts = renderCts;
            renderCts = new CancellationTokenSource();
            oldCts.Cancel();
            oldCts.Dispose();

            CancellationToken token = renderCts.Token;
            Bitmap sourceSnapshot = new Bitmap(originalBitmap);
            int sourceWidth = sourceSnapshot.Width;
            int sourceHeight = sourceSnapshot.Height;
            elapsedLabel.Text = "Обработка...";

            Task.Run(() =>
            {
                Bitmap result = null;
                Stopwatch sw = Stopwatch.StartNew();
                try
                {
                    result = useSingleThread
                        ? ApplySingleThread(sourceSnapshot, r, g, b)
                        : ApplyMultiThread(sourceSnapshot, r, g, b);
                    sw.Stop();

                    if (token.IsCancellationRequested)
                    {
                        result.Dispose();
                        return;
                    }

                    try
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            if (token.IsCancellationRequested || version != renderVersion)
                            {
                                result.Dispose();
                                return;
                            }

                            Image old = pictureBox.Image;
                            pictureBox.Image = result;
                            if (old != null)
                            {
                                old.Dispose();
                            }

                            elapsedLabel.Text =
                                "Время: " + sw.ElapsedMilliseconds + " ms\n" +
                                "Размер: " + sourceWidth + "x" + sourceHeight;
                        });
                    }
                    catch (ObjectDisposedException)
                    {
                        result.Dispose();
                    }
                    catch (InvalidOperationException)
                    {
                        result.Dispose();
                    }
                }
                finally
                {
                    sourceSnapshot.Dispose();
                }
            }, token);
        }

        private static Bitmap ApplySingleThread(Bitmap source, byte rScale, byte gScale, byte bScale)
        {
            return ApplyColorInternal(source, rScale, gScale, bScale, false);
        }

        private static Bitmap ApplyMultiThread(Bitmap source, byte rScale, byte gScale, byte bScale)
        {
            return ApplyColorInternal(source, rScale, gScale, bScale, true);
        }

        private static Bitmap ApplyColorInternal(Bitmap source, byte rScale, byte gScale, byte bScale, bool parallel)
        {
            Bitmap src = EnsureArgb(source);
            Bitmap dst = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
            Rectangle rect = new Rectangle(0, 0, src.Width, src.Height);

            BitmapData srcData = src.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            BitmapData dstData = dst.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                int bytes = Math.Abs(srcData.Stride) * src.Height;
                byte[] srcBytes = new byte[bytes];
                byte[] dstBytes = new byte[bytes];

                Marshal.Copy(srcData.Scan0, srcBytes, 0, bytes);

                Action<int> processRow = y =>
                {
                    int rowStart = y * srcData.Stride;
                    for (int x = 0; x < src.Width; x++)
                    {
                        int i = rowStart + x * 4;
                        byte b = srcBytes[i + 0];
                        byte g = srcBytes[i + 1];
                        byte r = srcBytes[i + 2];
                        byte a = srcBytes[i + 3];

                        dstBytes[i + 0] = (byte)(b * bScale / 255);
                        dstBytes[i + 1] = (byte)(g * gScale / 255);
                        dstBytes[i + 2] = (byte)(r * rScale / 255);
                        dstBytes[i + 3] = a;
                    }
                };

                if (parallel)
                {
                    Parallel.For(0, src.Height, processRow);
                }
                else
                {
                    for (int y = 0; y < src.Height; y++)
                    {
                        processRow(y);
                    }
                }

                Marshal.Copy(dstBytes, 0, dstData.Scan0, bytes);
            }
            finally
            {
                src.UnlockBits(srcData);
                dst.UnlockBits(dstData);
                if (!ReferenceEquals(src, source))
                {
                    src.Dispose();
                }
            }

            return dst;
        }

        private static Bitmap EnsureArgb(Bitmap source)
        {
            if (source.PixelFormat == PixelFormat.Format32bppArgb)
            {
                return source;
            }

            Bitmap converted = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(converted))
            {
                g.DrawImage(source, 0, 0, source.Width, source.Height);
            }

            return converted;
        }

        private static Bitmap BuildDefaultImage(int width, int height)
        {
            Bitmap bmp = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int r = x * 255 / Math.Max(1, width - 1);
                    int g = y * 255 / Math.Max(1, height - 1);
                    int b = (x + y) % 256;
                    bmp.SetPixel(x, y, Color.FromArgb(255, r, g, b));
                }
            }
            return bmp;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            renderCts.Cancel();
            renderCts.Dispose();

            Image old = pictureBox.Image;
            if (old != null)
            {
                old.Dispose();
            }
            if (originalBitmap != null)
            {
                originalBitmap.Dispose();
            }
            base.OnFormClosed(e);
        }
    }
}
