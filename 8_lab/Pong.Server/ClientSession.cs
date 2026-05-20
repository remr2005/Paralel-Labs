using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Pong.Shared;

namespace Pong.Server
{
    public class ClientSession
    {
        private readonly TcpClient _client;
        private readonly StreamWriter _writer;
        private readonly Thread _readThread;
        private readonly ConcurrentQueue<InputDirection> _inputQueue = new ConcurrentQueue<InputDirection>();

        public string PlayerName { get; private set; }
        public PlayerSide Side { get; set; }
        public bool Connected { get; private set; }

        public ClientSession(TcpClient client, Action<ClientSession, string> onJoin, Action<ClientSession> onDisconnect)
        {
            _client = client;
            var stream = client.GetStream();
            _writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

            _readThread = new Thread(() => ReadLoop(onJoin, onDisconnect))
            {
                IsBackground = true,
                Name = "ClientReadThread"
            };
            _readThread.Start();
            Connected = true;
        }

        public bool TryDequeueInput(out InputDirection direction)
        {
            return _inputQueue.TryDequeue(out direction);
        }

        public void SendLine(string line)
        {
            if (!Connected)
            {
                return;
            }

            lock (_writer)
            {
                _writer.WriteLine(line);
            }
        }

        private void ReadLoop(Action<ClientSession, string> onJoin, Action<ClientSession> onDisconnect)
        {
            try
            {
                var stream = _client.GetStream();
                using (var reader = new StreamReader(stream, Encoding.UTF8, false, 1024, true))
                {
                    string line;
                    while (Connected && (line = reader.ReadLine()) != null)
                    {
                        string playerName;
                        if (Protocol.TryParseJoin(line, out playerName))
                        {
                            PlayerName = playerName;
                            onJoin(this, playerName);
                            continue;
                        }

                        InputDirection direction;
                        if (Protocol.TryParseInput(line, out direction))
                        {
                            _inputQueue.Enqueue(direction);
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
                Connected = false;
                onDisconnect(this);
                try
                {
                    _client.Close();
                }
                catch
                {
                }
            }
        }

        public void Close()
        {
            Connected = false;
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
