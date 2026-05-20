using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Remoting;
using System.Runtime.Remoting.Channels;
using System.Runtime.Remoting.Channels.Tcp;
using System.Runtime.Remoting.Lifetime;
using System.Threading;
using System.Threading.Tasks;
using Chat.Shared;

namespace Chat.Server
{
    public class ChatService : MarshalByRefObject, IChatServer
    {
        private readonly ConcurrentDictionary<string, IChatClientCallback> _clients =
            new ConcurrentDictionary<string, IChatClientCallback>();

        public static ChatService Instance { get; private set; }

        public ChatService()
        {
            Instance = this;
        }

        public override object InitializeLifetimeService()
        {
            return null;
        }

        public void Join(string name, IChatClientCallback callback)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Имя не может быть пустым.");
            }

            if (callback == null)
            {
                throw new ArgumentNullException("callback");
            }

            if (!_clients.TryAdd(name, callback))
            {
                throw new InvalidOperationException("Пользователь с таким именем уже подключён.");
            }

            Console.WriteLine("[JOIN] {0}", name);
            BroadcastUserEvent(name, true);
        }

        public void SendMessage(string name, string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            if (!_clients.ContainsKey(name))
            {
                throw new InvalidOperationException("Клиент не зарегистрирован.");
            }

            var message = new ChatMessage(name, text.Trim(), DateTime.Now);
            Console.WriteLine("[MSG] {0}", message);
            BroadcastMessage(message);
        }

        public void Leave(string name)
        {
            IChatClientCallback removed;
            if (_clients.TryRemove(name, out removed))
            {
                Console.WriteLine("[LEAVE] {0}", name);
                BroadcastUserEvent(name, false);
            }
        }

        private void BroadcastMessage(ChatMessage message)
        {
            var snapshot = _clients.ToArray();
            var failed = new ConcurrentBag<string>();

            Parallel.ForEach(snapshot, pair =>
            {
                try
                {
                    pair.Value.OnMessage(message);
                }
                catch (Exception ex)
                {
                    Console.WriteLine("[WARN] Не удалось доставить сообщение клиенту {0}: {1}", pair.Key, ex.Message);
                    failed.Add(pair.Key);
                }
            });

            foreach (var name in failed)
            {
                IChatClientCallback removed;
                _clients.TryRemove(name, out removed);
            }
        }

        private void BroadcastUserEvent(string name, bool joined)
        {
            var snapshot = _clients.ToArray();
            var failed = new ConcurrentBag<string>();

            Parallel.ForEach(snapshot, pair =>
            {
                if (pair.Key == name)
                {
                    return;
                }

                try
                {
                    if (joined)
                    {
                        pair.Value.OnUserJoined(name);
                    }
                    else
                    {
                        pair.Value.OnUserLeft(name);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("[WARN] Не удалось уведомить клиента {0}: {1}", pair.Key, ex.Message);
                    failed.Add(pair.Key);
                }
            });

            foreach (var failedName in failed)
            {
                IChatClientCallback removed;
                _clients.TryRemove(failedName, out removed);
            }
        }

        public void PingClients()
        {
            var snapshot = _clients.ToArray();
            var failed = new List<string>();

            foreach (var pair in snapshot)
            {
                try
                {
                    pair.Value.Ping();
                }
                catch
                {
                    failed.Add(pair.Key);
                }
            }

            foreach (var name in failed)
            {
                IChatClientCallback removed;
                if (_clients.TryRemove(name, out removed))
                {
                    Console.WriteLine("[TIMEOUT] {0}", name);
                    BroadcastUserEvent(name, false);
                }
            }
        }
    }
}
