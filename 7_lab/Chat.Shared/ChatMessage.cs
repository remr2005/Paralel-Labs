using System;

namespace Chat.Shared
{
    [Serializable]
    public class ChatMessage
    {
        public string From { get; set; }
        public string Text { get; set; }
        public DateTime SentAt { get; set; }

        public ChatMessage()
        {
        }

        public ChatMessage(string from, string text, DateTime sentAt)
        {
            From = from;
            Text = text;
            SentAt = sentAt;
        }

        public override string ToString()
        {
            return string.Format("[{0:HH:mm:ss}] {1}: {2}", SentAt, From, Text);
        }
    }
}
