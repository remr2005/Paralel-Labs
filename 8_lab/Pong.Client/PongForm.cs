using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Pong.Shared;

namespace Pong.Client
{
    public class PongForm : Form
    {
        private readonly TextBox nameTextBox = new TextBox();
        private readonly TextBox hostTextBox = new TextBox();
        private readonly Button connectButton = new Button();
        private readonly PictureBox fieldBox = new PictureBox();
        private readonly Label statusLabel = new Label();

        private GameClient _client;
        private GameState _state;
        private readonly object _stateLock = new object();
        private InputDirection _currentInput = InputDirection.Stop;
        private PlayerSide _side = PlayerSide.None;
        private Bitmap _renderBuffer;
        private readonly Stopwatch _fpsWatch = new Stopwatch();
        private int _frameCounter;
        private int _lastFps;
        private long _lastServerTimestamp;
        private int _latencyMs;

        public PongForm()
        {
            Text = "Лаба 8: Multiplayer Pong";
            Width = GameConstants.FieldWidth + 40;
            Height = GameConstants.FieldHeight + 160;
            MinimumSize = new Size(640, 520);
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;
            KeyPreview = true;

            BuildUi();
            KeyDown += OnKeyDown;
            KeyUp += OnKeyUp;
            FormClosing += OnFormClosing;

            _fpsWatch.Start();
            var timer = new Timer { Interval = 16 };
            timer.Tick += OnRenderTick;
            timer.Start();
        }

        private void BuildUi()
        {
            var topPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 88,
                Padding = new Padding(12)
            };
            Controls.Add(topPanel);

            topPanel.Controls.Add(new Label { Text = "Ник:", Left = 12, Top = 14, Width = 36 });
            nameTextBox.Left = 52;
            nameTextBox.Top = 10;
            nameTextBox.Width = 120;
            topPanel.Controls.Add(nameTextBox);

            topPanel.Controls.Add(new Label { Text = "Хост:", Left = 190, Top = 14, Width = 40 });
            hostTextBox.Left = 236;
            hostTextBox.Top = 10;
            hostTextBox.Width = 160;
            hostTextBox.Text = "127.0.0.1";
            topPanel.Controls.Add(hostTextBox);

            connectButton.Text = "Подключиться";
            connectButton.Left = 410;
            connectButton.Top = 8;
            connectButton.Width = 130;
            connectButton.Click += OnConnectClick;
            topPanel.Controls.Add(connectButton);

            statusLabel.Left = 12;
            statusLabel.Top = 48;
            statusLabel.Width = 760;
            statusLabel.Text = "Не подключено. Левый: W/S, правый: стрелки.";
            topPanel.Controls.Add(statusLabel);

            fieldBox.Dock = DockStyle.Fill;
            fieldBox.BackColor = Color.Black;
            Controls.Add(fieldBox);

            _renderBuffer = new Bitmap(GameConstants.FieldWidth, GameConstants.FieldHeight, PixelFormat.Format24bppRgb);
        }

        private void OnConnectClick(object sender, EventArgs e)
        {
            if (_client != null)
            {
                Disconnect();
                return;
            }

            var name = nameTextBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                name = "Player";
            }

            connectButton.Enabled = false;
            statusLabel.Text = "Подключение...";

            Task.Run(() =>
            {
                try
                {
                    var client = new GameClient(hostTextBox.Text.Trim(), GameConstants.ServerPort);
                    client.StateReceived += OnStateReceived;
                    client.SideAssigned += OnSideAssigned;
                    client.Disconnected += OnDisconnected;
                    client.Join(name);

                    BeginInvoke(new Action(() =>
                    {
                        _client = client;
                        nameTextBox.Enabled = false;
                        hostTextBox.Enabled = false;
                        connectButton.Text = "Отключиться";
                        connectButton.Enabled = true;
                        statusLabel.Text = "Подключено. Ожидание назначения стороны...";
                    }));
                }
                catch (Exception ex)
                {
                    BeginInvoke(new Action(() =>
                    {
                        connectButton.Enabled = true;
                        statusLabel.Text = "Ошибка подключения";
                        MessageBox.Show("Не удалось подключиться: " + ex.Message);
                    }));
                }
            });
        }

        private void OnSideAssigned(PlayerSide side)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<PlayerSide>(OnSideAssigned), side);
                return;
            }

            _side = side;
            statusLabel.Text = side == PlayerSide.None
                ? "Подключено как зритель (обе стороны заняты)."
                : "Вы играете за " + side + ". Управление: " + GetControlHint(side);
        }

        private static string GetControlHint(PlayerSide side)
        {
            if (side == PlayerSide.Left)
            {
                return "W / S";
            }

            if (side == PlayerSide.Right)
            {
                return "↑ / ↓";
            }

            return "-";
        }

        private void OnStateReceived(GameState state)
        {
            lock (_stateLock)
            {
                _state = state;
                if (_lastServerTimestamp > 0)
                {
                    _latencyMs = (int)(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - state.TimestampMs);
                }

                _lastServerTimestamp = state.TimestampMs;
            }
        }

        private void OnDisconnected(string reason)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(OnDisconnected), reason);
                return;
            }

            Disconnect();
            MessageBox.Show(reason);
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (_client == null || _side == PlayerSide.None)
            {
                return;
            }

            InputDirection direction = InputDirection.Stop;
            if (_side == PlayerSide.Left)
            {
                if (e.KeyCode == Keys.W)
                {
                    direction = InputDirection.Up;
                }
                else if (e.KeyCode == Keys.S)
                {
                    direction = InputDirection.Down;
                }
            }
            else if (_side == PlayerSide.Right)
            {
                if (e.KeyCode == Keys.Up)
                {
                    direction = InputDirection.Up;
                }
                else if (e.KeyCode == Keys.Down)
                {
                    direction = InputDirection.Down;
                }
            }

            if (direction != InputDirection.Stop && direction != _currentInput)
            {
                _currentInput = direction;
                _client.SendInput(direction);
            }
        }

        private void OnKeyUp(object sender, KeyEventArgs e)
        {
            if (_client == null || _side == PlayerSide.None)
            {
                return;
            }

            var releaseUp = _side == PlayerSide.Left && e.KeyCode == Keys.W ||
                            _side == PlayerSide.Right && e.KeyCode == Keys.Up;
            var releaseDown = _side == PlayerSide.Left && e.KeyCode == Keys.S ||
                              _side == PlayerSide.Right && e.KeyCode == Keys.Down;

            if ((releaseUp && _currentInput == InputDirection.Up) ||
                (releaseDown && _currentInput == InputDirection.Down))
            {
                _currentInput = InputDirection.Stop;
                _client.SendInput(InputDirection.Stop);
            }
        }

        private void OnRenderTick(object sender, EventArgs e)
        {
            GameState snapshot;
            lock (_stateLock)
            {
                snapshot = _state;
            }

            if (snapshot == null)
            {
                return;
            }

            RenderStateParallel(snapshot);
            fieldBox.Image = _renderBuffer;
            fieldBox.Invalidate();

            _frameCounter++;
            if (_fpsWatch.ElapsedMilliseconds >= 1000)
            {
                _lastFps = _frameCounter;
                _frameCounter = 0;
                _fpsWatch.Restart();
                UpdateStatus(snapshot);
            }
        }

        private void UpdateStatus(GameState snapshot)
        {
            statusLabel.Text = string.Format(
                "Счёт L:{0} R:{1} | FPS:{2} | Latency:~{3}ms | {4}",
                snapshot.ScoreLeft,
                snapshot.ScoreRight,
                _lastFps,
                _latencyMs,
                snapshot.GameOver ? "Победитель: " + snapshot.Winner : "Side: " + _side);
        }

        private void RenderStateParallel(GameState state)
        {
            var rect = new Rectangle(0, 0, GameConstants.FieldWidth, GameConstants.FieldHeight);
            var data = _renderBuffer.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            var stride = data.Stride;
            var bytes = stride * GameConstants.FieldHeight;
            var buffer = new byte[bytes];

            Parallel.For(0, GameConstants.FieldHeight, y =>
            {
                for (var x = 0; x < GameConstants.FieldWidth; x++)
                {
                    var color = GetPixelColor(x, y, state);
                    var offset = y * stride + x * 3;
                    buffer[offset] = color.B;
                    buffer[offset + 1] = color.G;
                    buffer[offset + 2] = color.R;
                }
            });

            Marshal.Copy(buffer, 0, data.Scan0, bytes);
            _renderBuffer.UnlockBits(data);
        }

        private static Color GetPixelColor(int x, int y, GameState state)
        {
            if (IsInPaddle(x, y, 0, state.PaddleLeftY) || IsInPaddle(x, y, GameConstants.FieldWidth - GameConstants.PaddleWidth, state.PaddleRightY))
            {
                return Color.White;
            }

            if (state.Balls != null)
            {
                foreach (var ball in state.Balls)
                {
                    if (x >= ball.X && x < ball.X + GameConstants.BallSize &&
                        y >= ball.Y && y < ball.Y + GameConstants.BallSize)
                    {
                        return Color.Yellow;
                    }
                }
            }

            if (x == GameConstants.FieldWidth / 2)
            {
                return Color.FromArgb(40, 40, 40);
            }

            return Color.FromArgb(20, 20, 20);
        }

        private static bool IsInPaddle(int x, int y, int paddleX, float paddleY)
        {
            return x >= paddleX &&
                   x < paddleX + GameConstants.PaddleWidth &&
                   y >= paddleY &&
                   y < paddleY + GameConstants.PaddleHeight;
        }

        private void Disconnect()
        {
            if (_client != null)
            {
                _client.StateReceived -= OnStateReceived;
                _client.SideAssigned -= OnSideAssigned;
                _client.Disconnected -= OnDisconnected;
                _client.Dispose();
                _client = null;
            }

            _side = PlayerSide.None;
            _currentInput = InputDirection.Stop;
            nameTextBox.Enabled = true;
            hostTextBox.Enabled = true;
            connectButton.Text = "Подключиться";
            connectButton.Enabled = true;
            statusLabel.Text = "Не подключено.";
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            Disconnect();
        }
    }
}
