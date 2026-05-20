using System;
using System.Runtime.Remoting.Lifetime;
using Chat.Shared;

namespace Chat.Client
{
    public class ClientCallback : MarshalByRefObject, IChatClientCallback
    {
        public event Action<ChatMessage> MessageReceived;
        public event Action<string> UserJoined;
        public event Action<string> UserLeft;

        public override object InitializeLifetimeService()
        {
            return null;
        }

        public void OnMessage(ChatMessage message)
        {
            var handler = MessageReceived;
            if (handler != null)
            {
                handler(message);
            }
        }

        public void OnUserJoined(string name)
        {
            var handler = UserJoined;
            if (handler != null)
            {
                handler(name);
            }
        }

        public void OnUserLeft(string name)
        {
            var handler = UserLeft;
            if (handler != null)
            {
                handler(name);
            }
        }

        public void Ping()
        {
        }
    }
}
