using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Pong.Shared;

namespace Pong.Server
{
    public class GameEngine
    {
        private readonly object _stateLock = new object();
        private readonly Random _random = new Random();

        private GameState _state;
        private InputDirection _leftInput = InputDirection.Stop;
        private InputDirection _rightInput = InputDirection.Stop;
        private volatile bool _running;

        public GameEngine()
        {
            ResetState();
        }

        public void Start()
        {
            _running = true;
            var gameThread = new Thread(GameLoop)
            {
                IsBackground = true,
                Name = "GameLoopThread"
            };
            gameThread.Start();
        }

        public void Stop()
        {
            _running = false;
        }

        public void ApplyInput(PlayerSide side, InputDirection direction)
        {
            lock (_stateLock)
            {
                if (side == PlayerSide.Left)
                {
                    _leftInput = direction;
                }
                else if (side == PlayerSide.Right)
                {
                    _rightInput = direction;
                }
            }
        }

        public GameState GetSnapshot()
        {
            lock (_stateLock)
            {
                return _state.Clone();
            }
        }

        private void ResetState()
        {
            var balls = new BallState[GameConstants.BallCount];
            for (var i = 0; i < balls.Length; i++)
            {
                balls[i] = CreateRandomBall(i);
            }

            _state = new GameState
            {
                Balls = balls,
                PaddleLeftY = GameConstants.FieldHeight / 2f - GameConstants.PaddleHeight / 2f,
                PaddleRightY = GameConstants.FieldHeight / 2f - GameConstants.PaddleHeight / 2f,
                ScoreLeft = 0,
                ScoreRight = 0,
                GameOver = false,
                Winner = string.Empty,
                TimestampMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };
        }

        private BallState CreateRandomBall(int index)
        {
            lock (_random)
            {
                var angle = (float)(_random.NextDouble() * Math.PI / 2 - Math.PI / 4);
                var direction = index % 2 == 0 ? 1f : -1f;
                var speed = GameConstants.BallSpeed + index * 0.5f;

                return new BallState(
                    GameConstants.FieldWidth / 2f + index * 20f,
                    GameConstants.FieldHeight / 2f + index * 15f,
                    (float)Math.Cos(angle) * speed * direction,
                    (float)Math.Sin(angle) * speed);
            }
        }

        private void GameLoop()
        {
            const int frameMs = 16;
            while (_running)
            {
                var started = DateTime.UtcNow;
                lock (_stateLock)
                {
                    if (!_state.GameOver)
                    {
                        UpdatePaddles();
                        UpdateBallsParallel();
                        _state.TimestampMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    }
                }

                var elapsed = (int)(DateTime.UtcNow - started).TotalMilliseconds;
                var sleep = frameMs - elapsed;
                if (sleep > 0)
                {
                    Thread.Sleep(sleep);
                }
            }
        }

        private void UpdatePaddles()
        {
            MovePaddle(ref _state.PaddleLeftY, _leftInput);
            MovePaddle(ref _state.PaddleRightY, _rightInput);
        }

        private static void MovePaddle(ref float paddleY, InputDirection input)
        {
            if (input == InputDirection.Up)
            {
                paddleY -= GameConstants.PaddleSpeed;
            }
            else if (input == InputDirection.Down)
            {
                paddleY += GameConstants.PaddleSpeed;
            }

            var maxY = GameConstants.FieldHeight - GameConstants.PaddleHeight;
            if (paddleY < 0)
            {
                paddleY = 0;
            }
            else if (paddleY > maxY)
            {
                paddleY = maxY;
            }
        }

        private void UpdateBallsParallel()
        {
            var balls = _state.Balls;
            var paddleLeft = _state.PaddleLeftY;
            var paddleRight = _state.PaddleRightY;
            var leftScores = 0;
            var rightScores = 0;
            var respawnIndices = new ConcurrentBag<int>();

            Parallel.For(0, balls.Length, i =>
            {
                var ball = balls[i];
                ball.X += ball.Vx;
                ball.Y += ball.Vy;

                if (ball.Y <= 0)
                {
                    ball.Y = 0;
                    ball.Vy = -ball.Vy;
                }
                else if (ball.Y + GameConstants.BallSize >= GameConstants.FieldHeight)
                {
                    ball.Y = GameConstants.FieldHeight - GameConstants.BallSize;
                    ball.Vy = -ball.Vy;
                }

                if (ball.Vx < 0 && ball.X <= GameConstants.PaddleWidth)
                {
                    if (ball.Y + GameConstants.BallSize >= paddleLeft &&
                        ball.Y <= paddleLeft + GameConstants.PaddleHeight)
                    {
                        ball.X = GameConstants.PaddleWidth;
                        ball.Vx = -ball.Vx;
                        ball.Vy += (ball.Y - paddleLeft - GameConstants.PaddleHeight / 2f) * 0.05f;
                    }
                    else if (ball.X < 0)
                    {
                        Interlocked.Increment(ref rightScores);
                        respawnIndices.Add(i);
                        return;
                    }
                }
                else if (ball.Vx > 0 &&
                         ball.X + GameConstants.BallSize >= GameConstants.FieldWidth - GameConstants.PaddleWidth)
                {
                    if (ball.Y + GameConstants.BallSize >= paddleRight &&
                        ball.Y <= paddleRight + GameConstants.PaddleHeight)
                    {
                        ball.X = GameConstants.FieldWidth - GameConstants.PaddleWidth - GameConstants.BallSize;
                        ball.Vx = -ball.Vx;
                        ball.Vy += (ball.Y - paddleRight - GameConstants.PaddleHeight / 2f) * 0.05f;
                    }
                    else if (ball.X + GameConstants.BallSize > GameConstants.FieldWidth)
                    {
                        Interlocked.Increment(ref leftScores);
                        respawnIndices.Add(i);
                        return;
                    }
                }

                balls[i] = ball;
            });

            if (leftScores > 0)
            {
                _state.ScoreLeft += leftScores;
            }

            if (rightScores > 0)
            {
                _state.ScoreRight += rightScores;
            }

            foreach (var index in respawnIndices)
            {
                balls[index] = CreateRandomBall(index);
            }

            if (leftScores > 0 || rightScores > 0)
            {
                CheckWin();
            }
        }

        private void CheckWin()
        {
            if (_state.ScoreLeft >= GameConstants.WinScore)
            {
                _state.GameOver = true;
                _state.Winner = "Left";
            }
            else if (_state.ScoreRight >= GameConstants.WinScore)
            {
                _state.GameOver = true;
                _state.Winner = "Right";
            }
        }
    }
}
