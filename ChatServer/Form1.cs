using System.Net.Sockets;

namespace ChatServer;

public partial class Form1 : Form
{
    private readonly ChatServerCore _server = new();

    private readonly TextBox txtPort = new();
    private readonly Button btnStart = new();
    private readonly Button btnStop = new();
    private readonly Label lblStatus = new();
    private readonly ListBox lstClients = new();
    private readonly ListBox lstLog = new();

    public Form1()
    {
        InitializeComponent();
        BuildUi();

        _server.LogReceived += text => RunOnUi(() => AddLog(text));
        _server.ClientsChanged += () => RunOnUi(RefreshClients);
        FormClosing += (s, e) => _server.Stop();

        UpdateUi();
    }

    // Arayüzü kodla oluşturur
    private void BuildUi()
    {
        Text = "Chat Sunucusu";
        ClientSize = new Size(820, 480);
        MinimumSize = new Size(700, 400);
        StartPosition = FormStartPosition.CenterScreen;

        var topPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 50,
            Padding = new Padding(8)
        };

        var lblPort = new Label
        {
            Text = "Port:",
            AutoSize = true,
            Margin = new Padding(0, 8, 4, 0)
        };

        txtPort.Text = "5000";
        txtPort.Width = 70;
        txtPort.Margin = new Padding(0, 5, 10, 0);

        ConfigureButton(btnStart, "Sunucuyu Başlat", BtnStart_Click);
        ConfigureButton(btnStop, "Sunucuyu Durdur", BtnStop_Click);
        btnStart.Width = 140;
        btnStop.Width = 140;

        lblStatus.AutoSize = false;
        lblStatus.Size = new Size(200, 32);
        lblStatus.TextAlign = ContentAlignment.MiddleCenter;
        lblStatus.ForeColor = Color.White;
        lblStatus.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        lblStatus.Margin = new Padding(20, 3, 0, 0);

        topPanel.Controls.AddRange(new Control[] { lblPort, txtPort, btnStart, btnStop, lblStatus });

        lstClients.Dock = DockStyle.Fill;
        lstClients.HorizontalScrollbar = true;
        lstClients.Font = new Font("Consolas", 10);

        lstLog.Dock = DockStyle.Fill;
        lstLog.HorizontalScrollbar = true;
        lstLog.Font = new Font("Consolas", 10);

        var grpClients = new GroupBox { Text = "Bağlı İstemciler", Dock = DockStyle.Fill };
        grpClients.Controls.Add(lstClients);

        var grpLog = new GroupBox { Text = "Sunucu Kayıtları", Dock = DockStyle.Fill };
        grpLog.Controls.Add(lstLog);

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        table.Controls.Add(grpClients, 0, 0);
        table.Controls.Add(grpLog, 1, 0);

        // Sıra önemli: önce Fill, sonra Top
        Controls.Add(table);
        Controls.Add(topPanel);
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

    private void BtnStart_Click(object? sender, EventArgs e)
    {
        if (!int.TryParse(txtPort.Text, out int port) || port < 1 || port > 65535)
        {
            MessageBox.Show("Port 1 ile 65535 arasında bir sayı olmalıdır.", "Uyarı",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            _server.Start(port);
        }
        catch (SocketException ex)
        {
            MessageBox.Show($"Sunucu başlatılamadı (port kullanımda olabilir): {ex.Message}", "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        UpdateUi();
    }

    private void BtnStop_Click(object? sender, EventArgs e)
    {
        _server.Stop();
        UpdateUi();
    }

    private void AddLog(string text)
    {
        lstLog.Items.Add(text);
        lstLog.TopIndex = lstLog.Items.Count - 1;
    }

    // Bağlı istemcilerin temel bilgilerini listeler
    private void RefreshClients()
    {
        lstClients.Items.Clear();

        foreach (ClientHandler client in _server.GetClients())
        {
            lstClients.Items.Add($"{client.UserName}  |  {client.Address}  |  {client.ConnectedAt:HH:mm:ss}");
        }
    }

    private void UpdateUi()
    {
        bool running = _server.IsRunning;

        btnStart.Enabled = !running;
        btnStop.Enabled = running;
        txtPort.Enabled = !running;

        lblStatus.Text = running ? "● SUNUCU ÇALIŞIYOR" : "● SUNUCU KAPALI";
        lblStatus.BackColor = running ? Color.SeaGreen : Color.Firebrick;
    }
}