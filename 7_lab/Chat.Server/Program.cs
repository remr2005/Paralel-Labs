using System;
using System.Runtime.Remoting;
using System.Runtime.Remoting.Channels;
using System.Runtime.Remoting.Channels.Tcp;
using System.Threading;
using Chat.Shared;

namespace Chat.Server
{
    internal static class Program
    {
        private static volatile bool _running = true;

        private static void Main()
        {
            Console.WriteLine("=== Chat Server (.NET Remoting) ===");
            Console.WriteLine("Порт: {0}", RemotingConfig.Port);

            var channel = new TcpChannel(RemotingConfig.Port);
            ChannelServices.RegisterChannel(channel, false);

            var service = new ChatService();
            RemotingServices.Marshal(service, RemotingConfig.ServiceUri, typeof(IChatServer));

            var pingThread = new Thread(PingLoop)
            {
                IsBackground = true,
                Name = "ClientPingThread"
            };
            pingThread.Start();

            Console.WriteLine("Сервер запущен. Нажмите Enter для остановки.");
            Console.ReadLine();
            _running = false;
            pingThread.Join(2000);
            Console.WriteLine("Сервер остановлен.");
        }

        private static void PingLoop()
        {
            while (_running)
            {
                Thread.Sleep(30000);
                if (!_running || ChatService.Instance == null)
                {
                    continue;
                }

                try
                {
                    ChatService.Instance.PingClients();
                }
                catch (Exception ex)
                {
                    Console.WriteLine("[WARN] Ping failed: {0}", ex.Message);
                }
            }
        }
    }
}
