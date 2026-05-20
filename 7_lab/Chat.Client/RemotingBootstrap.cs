using System;
using System.Runtime.Remoting;
using System.Runtime.Remoting.Channels;
using System.Runtime.Remoting.Channels.Tcp;
using Chat.Shared;

namespace Chat.Client
{
    public static class RemotingBootstrap
    {
        private static bool _channelRegistered;

        public static IChatServer Connect(string serverUrl, out ClientCallback callback)
        {
            EnsureClientChannel();

            callback = new ClientCallback();
            RemotingServices.Marshal(callback);

            var server = (IChatServer)Activator.GetObject(typeof(IChatServer), serverUrl);
            if (server == null)
            {
                throw new InvalidOperationException("Не удалось получить прокси сервера.");
            }

            return server;
        }

        private static void EnsureClientChannel()
        {
            if (_channelRegistered)
            {
                return;
            }

            var channel = new TcpChannel();
            ChannelServices.RegisterChannel(channel, false);
            _channelRegistered = true;
        }
    }
}
