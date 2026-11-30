using System.Net.Sockets;

namespace ChatServer;

public class ClientHandler
{
    private readonly TcpClient _tcp;
    private readonly StreamReader _reader;
    private readonly StreamWriter _writer;
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    public string UserName { get; private set; } = "?";
    public string Address { get; }
    public DateTime ConnectedAt { get; } = DateTime.Now;

    public ClientHandler(TcpClient tcp)
    {
        _tcp = tcp;
        Address = tcp.Client.RemoteEndPoint?.ToString() ?? "?";

        NetworkStream stream = tcp.GetStream();
        _reader = new StreamReader(stream);
        _writer = new StreamWriter(stream) { AutoFlush = true };
    }

    // İstemcinin ilk satırı "JOIN|kullanıcıadı" olmalıdır
    public async Task<bool> ReadJoinAsync()
    {
        string? line = await _reader.ReadLineAsync();
        if (line == null || !line.StartsWith("JOIN|"))
        {
            return false;
        }

        string name = line[5..].Replace("|", "").Trim();
        if (name.Length == 0)
        {
            return false;
        }

        UserName = name;
        return true;
    }

    public Task<string?> ReadLineAsync() => _reader.ReadLineAsync();

    // Aynı anda iki mesaj yazılıp birbirine karışmasın diye kilit kullanılır
    public async Task SendAsync(string line)
    {
        await _writeLock.WaitAsync();
        try
        {
            await _writer.WriteLineAsync(line);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public void Close()
    {
        try
        {
            _tcp.Close();
        }
        catch
        {
            // zaten kapalı
        }
    }
}