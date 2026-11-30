using System.Net;
using System.Net.Sockets;

namespace ChatServer;

public class ChatServerCore
{
    private TcpListener? _listener;
    private CancellationTokenSource? _cts;
    private readonly List<ClientHandler> _clients = new();
    private readonly object _lock = new();

    public bool IsRunning { get; private set; }

    public event Action<string>? LogReceived;
    public event Action? ClientsChanged;

    public List<ClientHandler> GetClients()
    {
        lock (_lock)
        {
            return _clients.ToList();
        }
    }

    public void Start(int port)
    {
        if (IsRunning)
        {
            return;
        }

        _listener = new TcpListener(IPAddress.Any, port);
        _listener.Start();   // Port kullanımdaysa SocketException fırlatır

        _cts = new CancellationTokenSource();
        IsRunning = true;
        Log($"Sunucu {port} portunda başlatıldı.");

        _ = AcceptLoopAsync(_cts.Token);
    }

    public void Stop()
    {
        if (!IsRunning)
        {
            return;
        }

        IsRunning = false;
        _cts?.Cancel();
        _listener?.Stop();

        List<ClientHandler> copy;
        lock (_lock)
        {
            copy = _clients.ToList();
            _clients.Clear();
        }

        foreach (ClientHandler client in copy)
        {
            client.Close();
        }

        ClientsChanged?.Invoke();
        Log("Sunucu durduruldu.");
    }

    // Yeni bağlantıları sürekli kabul eder
    private async Task AcceptLoopAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                TcpClient tcp = await _listener!.AcceptTcpClientAsync(token);
                _ = HandleClientAsync(new ClientHandler(tcp));
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (SocketException ex)
            {
                if (!IsRunning)
                {
                    break;
                }

                Log($"Bağlantı kabul hatası: {ex.Message}");
                await Task.Delay(200);
            }
        }
    }

    // Tek bir istemcinin mesajlarını dinler
    private async Task HandleClientAsync(ClientHandler client)
    {
        try
        {
            if (!await client.ReadJoinAsync())
            {
                client.Close();
                return;
            }

            lock (_lock)
            {
                _clients.Add(client);
            }

            ClientsChanged?.Invoke();
            Log($"{client.UserName} bağlandı ({client.Address}).");
            await BroadcastAsync(new ChatMessage("Sunucu", $"{client.UserName} sohbete katıldı.", true));

            string? line;
            while ((line = await client.ReadLineAsync()) != null)
            {
                if (!line.StartsWith("MSG|"))
                {
                    continue;
                }

                string text = line[4..].Trim();
                if (text.Length == 0)
                {
                    continue;
                }

                Log($"{client.UserName}: {text}");
                await BroadcastAsync(new ChatMessage(client.UserName, text));
            }
        }
        catch (IOException)
        {
            // istemci bağlantıyı aniden kesti
        }
        catch (ObjectDisposedException)
        {
            // bağlantı zaten kapatıldı
        }
        catch (Exception ex)
        {
            Log($"İstemci hatası: {ex.Message}");
        }
        finally
        {
            bool removed;
            lock (_lock)
            {
                removed = _clients.Remove(client);
            }

            client.Close();

            if (removed)
            {
                ClientsChanged?.Invoke();
                Log($"{client.UserName} ayrıldı.");

                if (IsRunning)
                {
                    await BroadcastAsync(new ChatMessage("Sunucu", $"{client.UserName} sohbetten ayrıldı.", true));
                }
            }
        }
    }

    // Mesajı bağlı tüm istemcilere gönderir (aynı odada birden fazla istemci)
    private async Task BroadcastAsync(ChatMessage message)
    {
        string line = message.ToWireString();

        foreach (ClientHandler client in GetClients())
        {
            try
            {
                await client.SendAsync(line);
            }
            catch
            {
                // Bağlantısı kopan istemci kendi döngüsünde listeden çıkarılır
            }
        }
    }

    private void Log(string text)
    {
        LogReceived?.Invoke($"[{DateTime.Now:HH:mm:ss}] {text}");
    }
}