using System;
using System.Globalization;

namespace Pong.Shared
{
    public enum PlayerSide
    {
        None = 0,
        Left = 1,
        Right = 2
    }

    public enum InputDirection
    {
        Stop = 0,
        Up = 1,
        Down = 2
    }

    [Serializable]
    public struct BallState
    {
        public float X;
        public float Y;
        public float Vx;
        public float Vy;

        public BallState(float x, float y, float vx, float vy)
        {
            X = x;
            Y = y;
            Vx = vx;
            Vy = vy;
        }
    }

    [Serializable]
    public class GameState
    {
        public BallState[] Balls { get; set; }
        public float PaddleLeftY { get; set; }
        public float PaddleRightY { get; set; }
        public int ScoreLeft { get; set; }
        public int ScoreRight { get; set; }
        public long TimestampMs { get; set; }
        public bool GameOver { get; set; }
        public string Winner { get; set; }

        public GameState Clone()
        {
            var clone = new GameState
            {
                PaddleLeftY = PaddleLeftY,
                PaddleRightY = PaddleRightY,
                ScoreLeft = ScoreLeft,
                ScoreRight = ScoreRight,
                TimestampMs = TimestampMs,
                GameOver = GameOver,
                Winner = Winner
            };

            if (Balls != null)
            {
                clone.Balls = new BallState[Balls.Length];
                Array.Copy(Balls, clone.Balls, Balls.Length);
            }

            return clone;
        }
    }

    public static class Protocol
    {
        public static string Join(string playerName)
        {
            return "JOIN:" + Sanitize(playerName);
        }

        public static string Input(InputDirection direction)
        {
            return "INPUT:" + direction;
        }

        public static string Assign(PlayerSide side)
        {
            return "ASSIGN:" + side;
        }

        public static string State(GameState state)
        {
            if (state == null)
            {
                return "STATE:";
            }

            var ballsPart = string.Empty;
            if (state.Balls != null)
            {
                var parts = new string[state.Balls.Length];
                for (var i = 0; i < state.Balls.Length; i++)
                {
                    var b = state.Balls[i];
                    parts[i] = string.Format(CultureInfo.InvariantCulture,
                        "{0}|{1}|{2}|{3}", b.X, b.Y, b.Vx, b.Vy);
                }

                ballsPart = string.Join(";", parts);
            }

            return string.Format(CultureInfo.InvariantCulture,
                "STATE:{0},{1},{2},{3},{4},{5},{6},{7},{8}",
                ballsPart,
                state.PaddleLeftY,
                state.PaddleRightY,
                state.ScoreLeft,
                state.ScoreRight,
                state.TimestampMs,
                state.GameOver ? 1 : 0,
                Sanitize(state.Winner ?? string.Empty));
        }

        public static bool TryParseJoin(string line, out string playerName)
        {
            playerName = null;
            if (line == null || !line.StartsWith("JOIN:", StringComparison.Ordinal))
            {
                return false;
            }

            playerName = line.Substring(5);
            return playerName.Length > 0;
        }

        public static bool TryParseInput(string line, out InputDirection direction)
        {
            direction = InputDirection.Stop;
            if (line == null || !line.StartsWith("INPUT:", StringComparison.Ordinal))
            {
                return false;
            }

            return Enum.TryParse(line.Substring(6), out direction);
        }

        public static bool TryParseAssign(string line, out PlayerSide side)
        {
            side = PlayerSide.None;
            if (line == null || !line.StartsWith("ASSIGN:", StringComparison.Ordinal))
            {
                return false;
            }

            return Enum.TryParse(line.Substring(7), out side);
        }

        public static bool TryParseState(string line, out GameState state)
        {
            state = null;
            if (line == null || !line.StartsWith("STATE:", StringComparison.Ordinal))
            {
                return false;
            }

            var payload = line.Substring(6);
            var parts = payload.Split(',');
            if (parts.Length < 8)
            {
                return false;
            }

            var balls = new BallState[0];
            if (!string.IsNullOrEmpty(parts[0]))
            {
                var ballStrings = parts[0].Split(';');
                balls = new BallState[ballStrings.Length];
                for (var i = 0; i < ballStrings.Length; i++)
                {
                    var bp = ballStrings[i].Split('|');
                    if (bp.Length != 4)
                    {
                        return false;
                    }

                    balls[i] = new BallState(
                        float.Parse(bp[0], CultureInfo.InvariantCulture),
                        float.Parse(bp[1], CultureInfo.InvariantCulture),
                        float.Parse(bp[2], CultureInfo.InvariantCulture),
                        float.Parse(bp[3], CultureInfo.InvariantCulture));
                }
            }

            state = new GameState
            {
                Balls = balls,
                PaddleLeftY = float.Parse(parts[1], CultureInfo.InvariantCulture),
                PaddleRightY = float.Parse(parts[2], CultureInfo.InvariantCulture),
                ScoreLeft = int.Parse(parts[3], CultureInfo.InvariantCulture),
                ScoreRight = int.Parse(parts[4], CultureInfo.InvariantCulture),
                TimestampMs = long.Parse(parts[5], CultureInfo.InvariantCulture),
                GameOver = parts[6] == "1",
                Winner = parts[7]
            };

            return true;
        }

        private static string Sanitize(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            return value.Replace(",", "_").Replace(":", "_").Replace("\r", "_").Replace("\n", "_");
        }
    }
}
