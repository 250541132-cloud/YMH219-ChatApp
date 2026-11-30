using System.Net.Sockets;

namespace ChatClient;

public class ChatConnection : IDisposable
{
    private TcpClient? _tcp;
    private StreamWriter? _writer;
    private CancellationTokenSource? _cts;

    public bool IsConnected { get; private set; }

    // Parametreler: gönderen, saat, metin, sistem mesajı mı
    public event Action<string, string, string, bool>? MessageReceived;
    public event Action<string>? Disconnected;

    public async Task ConnectAsync(string host, int port, string userName)
    {
        if (IsConnected)
        {
            return;
        }

        var tcp = new TcpClient();

        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await tcp.ConnectAsync(host, port, timeout.Token);
        }
        catch (OperationCanceledException)
        {
            tcp.Dispose();
            throw new TimeoutException("Sunucuya 5 saniye içinde bağlanılamadı.");
        }
        catch
        {
            tcp.Dispose();
            throw;
        }

        _tcp = tcp;
        NetworkStream stream = tcp.GetStream();
        _writer = new StreamWriter(stream) { AutoFlush = true };

        await _writer.WriteLineAsync($"JOIN|{userName.Replace("|", "")}");

        IsConnected = true;
        _cts = new CancellationTokenSource();
        _ = ReceiveLoopAsync(new StreamReader(stream), _cts.Token);
    }

    public async Task SendAsync(string text)
    {
        if (!IsConnected || _writer == null)
        {
            throw new InvalidOperationException("Sunucuya bağlı değilsiniz.");
        }

        string clean = text.Replace("\r", " ").Replace("\n", " ");
        await _writer.WriteLineAsync($"MSG|{clean}");
    }

    // Sunucudan gelen satırları sürekli dinler
    private async Task ReceiveLoopAsync(StreamReader reader, CancellationToken token)
    {
        string reason = "Sunucu bağlantıyı kapattı.";

        try
        {
            string? line;
            while ((line = await reader.ReadLineAsync(token)) != null)
            {
                string[] parts = line.Split('|', 4);
                if (parts.Length == 4)
                {
                    MessageReceived?.Invoke(parts[1], parts[2], parts[3], parts[0] == "SYS");
                }
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (ObjectDisposedException)
        {
            return;
        }
        catch (IOException ex)
        {
            reason = $"Bağlantı koptu: {ex.Message}";
        }

        // Kullanıcı kendisi kesmediyse, sunucu tarafı kapanmıştır
        if (IsConnected)
        {
            Cleanup();
            Disconnected?.Invoke(reason);
        }
    }

    public void Disconnect()
    {
        if (!IsConnected)
        {
            return;
        }

        Cleanup();
    }

    private void Cleanup()
    {
        IsConnected = false;
        _cts?.Cancel();

        try { _writer?.Dispose(); } catch { }
        try { _tcp?.Close(); } catch { }

        _writer = null;
        _tcp = null;
    }

    public void Dispose()
    {
        Disconnect();
    }
}