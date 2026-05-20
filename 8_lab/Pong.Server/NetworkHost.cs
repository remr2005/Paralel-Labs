using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Pong.Shared;

namespace Pong.Server
{
    public class NetworkHost
    {
        private readonly TcpListener _listener;
        private readonly GameEngine _engine;
        private readonly List<ClientSession> _sessions = new List<ClientSession>();
        private readonly object _sessionsLock = new object();
        private volatile bool _running;

        public NetworkHost(GameEngine engine)
        {
            _engine = engine;
            _listener = new TcpListener(IPAddress.Any, GameConstants.ServerPort);
        }

        public void Start()
        {
            _running = true;
            _listener.Start();
            _engine.Start();

            var acceptThread = new Thread(AcceptLoop)
            {
                IsBackground = true,
                Name = "AcceptThread"
            };
            acceptThread.Start();

            var inputThread = new Thread(InputLoop)
            {
                IsBackground = true,
                Name = "InputLoopThread"
            };
            inputThread.Start();

            var broadcastThread = new Thread(BroadcastLoop)
            {
                IsBackground = true,
                Name = "BroadcastThread"
            };
            broadcastThread.Start();
        }

        public void Stop()
        {
            _running = false;
            _engine.Stop();
            try
            {
                _listener.Stop();
            }
            catch
            {
            }

            lock (_sessionsLock)
            {
                foreach (var session in _sessions)
                {
                    session.Close();
                }

                _sessions.Clear();
            }
        }

        private void AcceptLoop()
        {
            while (_running)
            {
                try
                {
                    var client = _listener.AcceptTcpClient();
                    var session = new ClientSession(client, OnClientJoin, OnClientDisconnect);
                    lock (_sessionsLock)
                    {
                        _sessions.Add(session);
                    }

                    Console.WriteLine("[NET] Новое TCP-подключение");
                }
                catch (SocketException)
                {
                    if (!_running)
                    {
                        break;
                    }
                }
            }
        }

        private void OnClientJoin(ClientSession session, string playerName)
        {
            PlayerSide side;
            lock (_sessionsLock)
            {
                var hasLeft = _sessions.Any(s => s.Side == PlayerSide.Left);
                var hasRight = _sessions.Any(s => s.Side == PlayerSide.Right);
                if (!hasLeft)
                {
                    side = PlayerSide.Left;
                }
                else if (!hasRight)
                {
                    side = PlayerSide.Right;
                }
                else
                {
                    side = PlayerSide.None;
                }

                session.Side = side;
            }

            session.SendLine(Protocol.Assign(side));
            Console.WriteLine("[JOIN] {0} -> {1}", playerName, side);
        }

        private void OnClientDisconnect(ClientSession session)
        {
            lock (_sessionsLock)
            {
                _sessions.Remove(session);
            }

            Console.WriteLine("[LEAVE] {0}", session.PlayerName ?? "unknown");
        }

        private void InputLoop()
        {
            while (_running)
            {
                ClientSession[] snapshot;
                lock (_sessionsLock)
                {
                    snapshot = _sessions.Where(s => s.Connected).ToArray();
                }

                foreach (var session in snapshot)
                {
                    InputDirection direction;
                    while (session.TryDequeueInput(out direction))
                    {
                        if (session.Side != PlayerSide.None)
                        {
                            _engine.ApplyInput(session.Side, direction);
                        }
                    }
                }

                Thread.Sleep(5);
            }
        }

        private void BroadcastLoop()
        {
            while (_running)
            {
                var state = _engine.GetSnapshot();
                var line = Protocol.State(state);

                ClientSession[] snapshot;
                lock (_sessionsLock)
                {
                    snapshot = _sessions.Where(s => s.Connected).ToArray();
                }

                Parallel.ForEach(snapshot, session =>
                {
                    try
                    {
                        session.SendLine(line);
                    }
                    catch
                    {
                        session.Close();
                    }
                });

                Thread.Sleep(16);
            }
        }
    }
}
