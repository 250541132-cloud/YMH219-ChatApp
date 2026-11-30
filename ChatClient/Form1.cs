namespace ChatClient;

public partial class Form1 : Form
{
    private readonly ChatConnection _connection = new();
    private string _userName = "";

    private readonly TextBox txtHost = new();
    private readonly TextBox txtPort = new();
    private readonly TextBox txtUser = new();
    private readonly Button btnConnect = new();
    private readonly Button btnDisconnect = new();
    private readonly Label lblStatus = new();
    private readonly ListBox lstMessages = new();
    private readonly TextBox txtMessage = new();
    private readonly Button btnSend = new();

    public Form1()
    {
        InitializeComponent();
        BuildUi();

        _connection.MessageReceived += (sender, time, text, isSystem) =>
            RunOnUi(() => AddMessage(sender, time, text, isSystem));

        _connection.Disconnected += reason =>
            RunOnUi(() =>
            {
                AddInfo(reason);
                UpdateUi();
            });

        FormClosing += (s, e) => _connection.Dispose();

        UpdateUi();
    }

    // Arayüzü kodla oluşturur
    private void BuildUi()
    {
        Text = "Chat İstemcisi";
        ClientSize = new Size(760, 520);
        MinimumSize = new Size(640, 420);
        StartPosition = FormStartPosition.CenterScreen;

        var topPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 90,
            Padding = new Padding(8)
        };

        txtHost.Text = "127.0.0.1";
        txtHost.Width = 120;
        txtPort.Text = "5000";
        txtPort.Width = 60;
        txtUser.Width = 120;

        topPanel.Controls.Add(MakeLabel("Sunucu IP:"));
        topPanel.Controls.Add(txtHost);
        topPanel.Controls.Add(MakeLabel("Port:"));
        topPanel.Controls.Add(txtPort);
        topPanel.Controls.Add(MakeLabel("Kullanıcı adı:"));
        topPanel.Controls.Add(txtUser);
        topPanel.SetFlowBreak(txtUser, true);

        ConfigureButton(btnConnect, "Bağlan", BtnConnect_Click);
        ConfigureButton(btnDisconnect, "Bağlantıyı Kes", BtnDisconnect_Click);
        btnDisconnect.Width = 130;

        lblStatus.AutoSize = false;
        lblStatus.Size = new Size(200, 32);
        lblStatus.TextAlign = ContentAlignment.MiddleCenter;
        lblStatus.ForeColor = Color.White;
        lblStatus.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        lblStatus.Margin = new Padding(20, 3, 0, 0);

        topPanel.Controls.AddRange(new Control[] { btnConnect, btnDisconnect, lblStatus });

        lstMessages.Dock = DockStyle.Fill;
        lstMessages.HorizontalScrollbar = true;
        lstMessages.Font = new Font("Consolas", 10);
        lstMessages.TabStop = false;

        var bottomPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 44,
            Padding = new Padding(8)
        };

        txtMessage.Dock = DockStyle.Fill;
        txtMessage.Font = new Font("Segoe UI", 11);
        txtMessage.KeyDown += async (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await SendCurrentMessageAsync();
            }
        };

        btnSend.Text = "Mesaj Gönder";
        btnSend.Dock = DockStyle.Right;
        btnSend.Width = 120;
        btnSend.TabStop = false;
        btnSend.Click += async (s, e) => await SendCurrentMessageAsync();

        // Sıra önemli: önce Fill, sonra Right
        bottomPanel.Controls.Add(txtMessage);
        bottomPanel.Controls.Add(btnSend);

        // Sıra önemli: önce Fill, sonra Bottom, en son Top
        Controls.Add(lstMessages);
        Controls.Add(bottomPanel);
        Controls.Add(topPanel);
    }

    private static Label MakeLabel(string text)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            Margin = new Padding(6, 8, 2, 0)
        };
    }

    private void ConfigureButton(Button button, string text, EventHandler onClick)
    {
        button.Text = text;
        button.Size = new Size(110, 32);
        button.TabStop = false;
        button.Click += onClick;
    }

    // Arka plan olaylarını arayüz iş parçacığına taşır
    private void RunOnUi(Action action)
    {
        if (IsDisposed || !IsHandleCreated)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(action);
        }
        else
        {
            action();
        }
    }

    private async void BtnConnect_Click(object? sender, EventArgs e)
    {
        string name = txtUser.Text.Trim();
        if (name.Length == 0)
        {
            MessageBox.Show("Lütfen bir kullanıcı adı girin.", "Uyarı",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!int.TryParse(txtPort.Text, out int port) || port < 1 || port > 65535)
        {
            MessageBox.Show("Port 1 ile 65535 arasında bir sayı olmalıdır.", "Uyarı",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        btnConnect.Enabled = false;
        lblStatus.Text = "● BAĞLANIYOR...";
        lblStatus.BackColor = Color.DarkOrange;

        try
        {
            _userName = name.Replace("|", "");
            await _connection.ConnectAsync(txtHost.Text.Trim(), port, name);
            AddInfo("Sunucuya bağlanıldı.");
            txtMessage.Focus();
        }
        catch (Exception ex)
        {
            // Hata uygulamayı kapatmaz, kullanıcıya bildirilir
            MessageBox.Show($"Sunucuya bağlanılamadı.\n\n{ex.Message}", "Bağlantı Hatası",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        UpdateUi();
    }

    private void BtnDisconnect_Click(object? sender, EventArgs e)
    {
        _connection.Disconnect();
        AddInfo("Bağlantı kesildi.");
        UpdateUi();
    }

    private async Task SendCurrentMessageAsync()
    {
        string text = txtMessage.Text.Trim();
        if (text.Length == 0)
        {
            return;
        }

        try
        {
            await _connection.SendAsync(text);
            txtMessage.Clear();
        }
        catch (Exception ex)
        {
            AddInfo($"Mesaj gönderilemedi: {ex.Message}");
            UpdateUi();
        }
    }

    // Gönderilen ve alınan mesajlar saat bilgisiyle listelenir
    private void AddMessage(string sender, string time, string text, bool isSystem)
    {
        string line = isSystem
            ? $"[{time}] * {text}"
            : $"[{time}] {(sender == _userName ? "Ben" : sender)}: {text}";

        lstMessages.Items.Add(line);
        lstMessages.TopIndex = lstMessages.Items.Count - 1;
    }

    private void AddInfo(string text)
    {
        AddMessage("Sistem", DateTime.Now.ToString("HH:mm:ss"), text, true);
    }

    private void UpdateUi()
    {
        bool connected = _connection.IsConnected;

        btnConnect.Enabled = !connected;
        btnDisconnect.Enabled = connected;
        txtHost.Enabled = !connected;
        txtPort.Enabled = !connected;
        txtUser.Enabled = !connected;
        txtMessage.Enabled = connected;
        btnSend.Enabled = connected;

        lblStatus.Text = connected ? "● BAĞLI" : "● BAĞLI DEĞİL";
        lblStatus.BackColor = connected ? Color.SeaGreen : Color.Firebrick;
    }
}