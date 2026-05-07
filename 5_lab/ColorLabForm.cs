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
        private readonly Label elapsedLabel = new Label();
        private readonly Button loadImageButton = new Button();

        private Bitmap originalBitmap;
        private readonly object renderLock = new object();
        private bool isRendering = false;
        private bool renderQueued = false;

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

            elapsedLabel.Left = panelX;
            elapsedLabel.Top = 252;
            elapsedLabel.Width = 250;
            elapsedLabel.Height = 108;
            controlsPanel.Controls.Add(elapsedLabel);

            loadImageButton.Left = panelX;
            loadImageButton.Top = 336;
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
            Bitmap sourceSnapshot = new Bitmap(originalBitmap);
            int sourceWidth = sourceSnapshot.Width;
            int sourceHeight = sourceSnapshot.Height;

            lock (renderLock)
            {
                if (isRendering)
                {
                    renderQueued = true;
                    sourceSnapshot.Dispose();
                    return;
                }
                isRendering = true;
            }

            elapsedLabel.Text = "Обработка: Parallel.For...";

            Task.Run(() =>
            {
                try
                {
                    PreparedSource prepared = PrepareSource(sourceSnapshot);

                    Stopwatch parallelSw = Stopwatch.StartNew();
                    byte[] parallelBytes = ProcessPixels(prepared.SourceBytes, prepared.Width, prepared.Height, prepared.Stride, r, g, b, true);
                    parallelSw.Stop();

                    Bitmap parallelResult = BuildBitmapFromBytes(prepared.Width, prepared.Height, parallelBytes);
                    try
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            Image old = pictureBox.Image;
                            pictureBox.Image = parallelResult;
                            if (old != null)
                            {
                                old.Dispose();
                            }

                            elapsedLabel.Text =
                                "Parallel.For: " + parallelSw.ElapsedMilliseconds + " ms\n" +
                                "Размер: " + sourceWidth + "x" + sourceHeight;
                        });
                    }
                    catch (ObjectDisposedException)
                    {
                        parallelResult.Dispose();
                    }
                    catch (InvalidOperationException)
                    {
                        parallelResult.Dispose();
                    }

                    Stopwatch rawThreadsSw = Stopwatch.StartNew();
                    byte[] rawThreadsBytes = ProcessPixelsRawThreads(prepared.SourceBytes, prepared.Width, prepared.Height, prepared.Stride, r, g, b);
                    rawThreadsSw.Stop();

                    Bitmap rawThreadsResult = BuildBitmapFromBytes(prepared.Width, prepared.Height, rawThreadsBytes);
                    try
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            Image old = pictureBox.Image;
                            pictureBox.Image = rawThreadsResult;
                            if (old != null)
                            {
                                old.Dispose();
                            }

                            elapsedLabel.Text =
                                "Parallel.For: " + parallelSw.ElapsedMilliseconds + " ms\n" +
                                "Raw threads: " + rawThreadsSw.ElapsedMilliseconds + " ms\n" +
                                "Размер: " + sourceWidth + "x" + sourceHeight;
                        });
                    }
                    catch (ObjectDisposedException)
                    {
                        rawThreadsResult.Dispose();
                    }
                    catch (InvalidOperationException)
                    {
                        rawThreadsResult.Dispose();
                    }

                    Stopwatch singleSw = Stopwatch.StartNew();
                    byte[] singleBytes = ProcessPixels(prepared.SourceBytes, prepared.Width, prepared.Height, prepared.Stride, r, g, b, false);
                    singleSw.Stop();

                    Bitmap singleResult = BuildBitmapFromBytes(prepared.Width, prepared.Height, singleBytes);
                    try
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            Image old = pictureBox.Image;
                            pictureBox.Image = singleResult;
                            if (old != null)
                            {
                                old.Dispose();
                            }

                            elapsedLabel.Text =
                                "Parallel.For: " + parallelSw.ElapsedMilliseconds + " ms\n" +
                                "Raw threads: " + rawThreadsSw.ElapsedMilliseconds + " ms\n" +
                                "Single: " + singleSw.ElapsedMilliseconds + " ms\n" +
                                "S-P: " + (singleSw.ElapsedMilliseconds - parallelSw.ElapsedMilliseconds) + " ms\n" +
                                "S-R: " + (singleSw.ElapsedMilliseconds - rawThreadsSw.ElapsedMilliseconds) + " ms\n" +
                                "Размер: " + sourceWidth + "x" + sourceHeight;
                        });
                    }
                    catch (ObjectDisposedException)
                    {
                        singleResult.Dispose();
                    }
                    catch (InvalidOperationException)
                    {
                        singleResult.Dispose();
                    }
                }
                finally
                {
                    sourceSnapshot.Dispose();

                    bool shouldRenderAgain = false;
                    lock (renderLock)
                    {
                        isRendering = false;
                        if (renderQueued)
                        {
                            renderQueued = false;
                            shouldRenderAgain = true;
                        }
                    }

                    if (shouldRenderAgain)
                    {
                        try
                        {
                            BeginInvoke((MethodInvoker)delegate
                            {
                                QueueRender();
                            });
                        }
                        catch (ObjectDisposedException)
                        {
                        }
                        catch (InvalidOperationException)
                        {
                        }
                    }
                }
            });
        }

        private static Bitmap ApplySingleThread(Bitmap source, byte rScale, byte gScale, byte bScale)
        {
            // Single mode: обрабатываем все пиксели последовательно (одним потоком).
            return ApplyColorInternal(source, rScale, gScale, bScale, false);
        }

        private static Bitmap ApplyMultiThread(Bitmap source, byte rScale, byte gScale, byte bScale)
        {
            // Multi mode: внутри обработки используем Parallel.For (несколько потоков CPU).
            return ApplyColorInternal(source, rScale, gScale, bScale, true);
        }

        private static Bitmap ApplyColorInternal(Bitmap source, byte rScale, byte gScale, byte bScale, bool parallel)
        {
            PreparedSource prepared = PrepareSource(source);
            byte[] dstBytes = ProcessPixels(prepared.SourceBytes, prepared.Width, prepared.Height, prepared.Stride, rScale, gScale, bScale, parallel);
            return BuildBitmapFromBytes(prepared.Width, prepared.Height, dstBytes);
        }

        private static PreparedSource PrepareSource(Bitmap source)
        {
            Bitmap src = EnsureArgb(source);
            Rectangle rect = new Rectangle(0, 0, src.Width, src.Height);
            BitmapData srcData = src.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int stride = Math.Abs(srcData.Stride);
                int bytes = stride * src.Height;
                byte[] srcBytes = new byte[bytes];
                Marshal.Copy(srcData.Scan0, srcBytes, 0, bytes);
                return new PreparedSource(src.Width, src.Height, stride, srcBytes);
            }
            finally
            {
                src.UnlockBits(srcData);
                if (!ReferenceEquals(src, source))
                {
                    src.Dispose();
                }
            }
        }

        private static byte[] ProcessPixels(byte[] srcBytes, int width, int height, int stride, byte rScale, byte gScale, byte bScale, bool parallel)
        {
            byte[] dstBytes = new byte[srcBytes.Length];

            Action<int> processRow = y =>
            {
                int rowStart = y * stride;
                for (int x = 0; x < width; x++)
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
                Parallel.For(0, height, processRow);
            }
            else
            {
                for (int y = 0; y < height; y++)
                {
                    processRow(y);
                }
            }

            return dstBytes;
        }

        private static byte[] ProcessPixelsRawThreads(byte[] srcBytes, int width, int height, int stride, byte rScale, byte gScale, byte bScale)
        {
            byte[] dstBytes = new byte[srcBytes.Length];
            int threadCount = Math.Min(Environment.ProcessorCount, Math.Max(1, height));
            Thread[] workers = new Thread[threadCount];

            for (int threadIndex = 0; threadIndex < threadCount; threadIndex++)
            {
                int startRow = threadIndex * height / threadCount;
                int endRow = (threadIndex + 1) * height / threadCount;

                workers[threadIndex] = new Thread(delegate()
                {
                    for (int y = startRow; y < endRow; y++)
                    {
                        int rowStart = y * stride;
                        for (int x = 0; x < width; x++)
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
                    }
                });
            }

            for (int i = 0; i < threadCount; i++)
            {
                workers[i].Start();
            }

            for (int i = 0; i < threadCount; i++)
            {
                workers[i].Join();
            }

            return dstBytes;
        }

        private static Bitmap BuildBitmapFromBytes(int width, int height, byte[] dstBytes)
        {
            Bitmap dst = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            Rectangle rect = new Rectangle(0, 0, width, height);
            BitmapData dstData = dst.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                int bytes = Math.Abs(dstData.Stride) * height;
                Marshal.Copy(dstBytes, 0, dstData.Scan0, Math.Min(bytes, dstBytes.Length));
            }
            finally
            {
                dst.UnlockBits(dstData);
            }

            return dst;
        }

        private struct PreparedSource
        {
            public PreparedSource(int width, int height, int stride, byte[] sourceBytes)
            {
                Width = width;
                Height = height;
                Stride = stride;
                SourceBytes = sourceBytes;
            }

            public int Width { get; }
            public int Height { get; }
            public int Stride { get; }
            public byte[] SourceBytes { get; }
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
