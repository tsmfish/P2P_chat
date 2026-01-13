using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace P2PChat
{
    public partial class MainWindow : Window
    {
        private TcpListener? _listener;
        private TcpClient? _client;
        private NetworkStream? _stream;
        private StreamReader? _reader;
        private StreamWriter? _writer;

        public MainWindow()
        {
            InitializeComponent();
            LocalIpLabel.Text = GetLocalIPAddress();
            this.Closing += (s, e) => CloseConnections();
        }

        private async void StartListening_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(PortInput.Text, out int port)) return;

            try
            {
                _listener = new TcpListener(IPAddress.Any, port);
                _listener.Start();
                UpdateStatus($"Очікування на порту {port}...", Brushes.Orange);

                _client = await _listener.AcceptTcpClientAsync();
                InitStream();
            }
            catch (Exception ex) { MessageBox.Show($"Помилка сервера: {ex.Message}"); }
        }

        private async void Connect_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _client = new TcpClient();
                await _client.ConnectAsync(IpInput.Text, int.Parse(PortInput.Text));
                InitStream();
            }
            catch (Exception ex) { MessageBox.Show($"Помилка підключення: {ex.Message}"); }
        }

        private void InitStream()
        {
            if (_client == null) return;
            _stream = _client.GetStream();
            _reader = new StreamReader(_stream, Encoding.UTF8);
            _writer = new StreamWriter(_stream, Encoding.UTF8) { AutoFlush = true };

            UpdateStatus("Підключено ✅", Brushes.Green);
            SendBtn.IsEnabled = true;
            Task.Run(ReceiveLoop);
        }

        private async Task ReceiveLoop()
        {
            try
            {
                while (_reader != null)
                {
                    string? msg = await _reader.ReadLineAsync();
                    if (msg == null) break;

                    Dispatcher.Invoke(() => ChatDisplay.AppendText($"[Співрозмовник]: {msg}\n"));
                }
            }
            catch (IOException) { }
            catch (ObjectDisposedException) { }
            finally { HandleDisconnect(); }
        }

        private async void Send_Click(object sender, RoutedEventArgs e)
        {
            if (_writer != null && !string.IsNullOrWhiteSpace(MsgInput.Text))
            {
                try
                {
                    await _writer.WriteLineAsync(MsgInput.Text);
                    ChatDisplay.AppendText($"[Ви]: {MsgInput.Text}\n");
                    MsgInput.Clear();
                }
                catch { HandleDisconnect(); }
            }
        }

        private void HandleDisconnect()
        {
            Dispatcher.Invoke(() =>
            {
                UpdateStatus("Відключено 🔴", Brushes.Red);
                SendBtn.IsEnabled = false;
            });
            CloseConnections();
        }

        private void CloseConnections()
        {
            _writer?.Close();
            _reader?.Close();
            _stream?.Close();
            _client?.Close();
            _listener?.Stop();
        }

        private void UpdateStatus(string text, Brush color)
        {
            StatusLabel.Text = $"Статус: {text}";
            StatusLabel.Foreground = color;
        }

        private void MsgInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) Send_Click(this, new RoutedEventArgs());
        }

        private static string GetLocalIPAddress()
        {
            String ip = "127.0.0.1";
            try
            {
                using Socket socket = new(AddressFamily.InterNetwork, SocketType.Dgram, 0);
                socket.Connect("8.8.8.8", 65530);
                if (socket.LocalEndPoint is IPEndPoint endPoint)
                {
                    ip = endPoint.Address.ToString();
                }
            }
            catch
            {
                // Fallback method
                try
                {
                    var host = Dns.GetHostEntry(Dns.GetHostName());
                    foreach (var addr in host.AddressList)
                    {
                        if (addr.AddressFamily == AddressFamily.InterNetwork)
                        {
                            return addr.ToString();
                        }
                    }
                }
                catch { }
            }
            return ip;
        }
    }
}