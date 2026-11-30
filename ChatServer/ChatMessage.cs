namespace ChatServer;

public class ChatMessage
{
    public string Sender { get; }
    public string Text { get; }
    public DateTime Time { get; }
    public bool IsSystem { get; }

    public ChatMessage(string sender, string text, bool isSystem = false)
    {
        Sender = sender;
        Text = text;
        IsSystem = isSystem;
        Time = DateTime.Now;
    }

    // Ağ üzerinde giden satır biçimi: TÜR|gönderen|saat|metin
    public string ToWireString()
    {
        string type = IsSystem ? "SYS" : "MSG";
        return $"{type}|{Sender}|{Time:HH:mm:ss}|{Text}";
    }
}