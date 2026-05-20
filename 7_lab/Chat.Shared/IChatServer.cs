using System;

namespace Chat.Shared
{
    public interface IChatServer
    {
        void Join(string name, IChatClientCallback callback);
        void SendMessage(string name, string text);
        void Leave(string name);
    }
}
