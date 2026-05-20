using System;

namespace Chat.Shared
{
    public interface IChatClientCallback
    {
        void OnMessage(ChatMessage message);
        void OnUserJoined(string name);
        void OnUserLeft(string name);
        void Ping();
    }
}
