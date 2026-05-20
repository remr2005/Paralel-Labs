using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Pong.Shared;

namespace Pong.Client
{
    public class GameClient : IDisposable
    {
        private readonly TcpClient _client;
        private readonly StreamWriter _writer;
        private readonly Thread _readThread;
        private volatile bool _connected;

        public PlayerSide Side { get; private set; }
        public bool Connected { get { return _connected; } }

        public event Action<GameState> StateReceived;
        public event Action<PlayerSide> SideAssigned;
        public event Action<string> Disconnected;

        public GameClient(string host, int port)
        {
            _client = new TcpClient();
            _client.Connect(host, port);
            var stream = _client.GetStream();
            _writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };
            _connected = true;

            _readThread = new Thread(ReadLoop)
            {
                IsBackground = true,
                Name = "ReceiveThread"
            };
            _readThread.Start();
        }

        public void Join(string playerName)
        {
            SendLine(Protocol.Join(playerName));
        }

        public void SendInput(InputDirection direction)
        {
            SendLine(Protocol.Input(direction));
        }

        private void SendLine(string line)
        {
            if (!_connected)
            {
                return;
            }

            lock (_writer)
            {
                _writer.WriteLine(line);
            }
        }

        private void ReadLoop()
        {
            try
            {
                var stream = _client.GetStream();
                using (var reader = new StreamReader(stream, Encoding.UTF8, false, 1024, true))
                {
                    string line;
                    while (_connected && (line = reader.ReadLine()) != null)
                    {
                        GameState state;
                        if (Protocol.TryParseState(line, out state))
                        {
                            var handler = StateReceived;
                            if (handler != null)
                            {
                                handler(state);
                            }

                            continue;
                        }

                        PlayerSide side;
                        if (Protocol.TryParseAssign(line, out side))
                        {
                            Side = side;
                            var assignHandler = SideAssigned;
                            if (assignHandler != null)
                            {
                                assignHandler(side);
                            }
                        }
                    }
                }
            }
            catch (IOException)
            {
            }
            catch (SocketException)
            {
            }
            finally
            {
                _connected = false;
                var handler = Disconnected;
                if (handler != null)
                {
                    handler("Соединение с сервером потеряно.");
                }
            }
        }

        public void Dispose()
        {
            _connected = false;
            try
            {
                _client.Close();
            }
            catch
            {
            }
        }
    }
}
