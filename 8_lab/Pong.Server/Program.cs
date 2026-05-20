using System;
using Pong.Shared;

namespace Pong.Server
{
    internal static class Program
    {
        private static NetworkHost _host;

        private static void Main()
        {
            Console.WriteLine("=== Pong Server (TCP + параллелизм) ===");
            Console.WriteLine("Порт: {0}", GameConstants.ServerPort);
            Console.WriteLine("Мячей: {0}, победа до {1} очков", GameConstants.BallCount, GameConstants.WinScore);

            var engine = new GameEngine();
            _host = new NetworkHost(engine);
            _host.Start();

            Console.WriteLine("Сервер запущен. Нажмите Enter для остановки.");
            Console.ReadLine();
            _host.Stop();
            Console.WriteLine("Сервер остановлен.");
        }
    }
}
