using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Chat.Shared;

namespace Chat.Client
{
    public class ChatForm : Form
    {
        private readonly TextBox nameTextBox = new TextBox();
        private readonly TextBox serverTextBox = new TextBox();
        private readonly Button connectButton = new Button();
        private readonly ListBox messagesList = new ListBox();
        private readonly TextBox messageTextBox = new TextBox();
        private readonly Button sendButton = new Button();
        private readonly Label statusLabel = new Label();

        private IChatServer _server;
        private ClientCallback _callback;
        private string _userName;
        private bool _connected;

        public ChatForm()
        {
            Text = "Лаба 7: Чат (.NET Remoting)";
            Width = 720;
            Height = 560;
            MinimumSize = new Size(640, 480);
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;

            BuildUi();
            FormClosing += OnFormClosing;
        }

        private void BuildUi()
        {
            var topPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 88,
                Padding = new Padding(12)
            };
            Controls.Add(topPanel);

            var nameLabel = new Label { Text = "Ник:", Left = 12, Top = 14, Width = 40 };
            topPanel.Controls.Add(nameLabel);

            nameTextBox.Left = 56;
            nameTextBox.Top = 10;
            nameTextBox.Width = 140;
            topPanel.Controls.Add(nameTextBox);

            var serverLabel = new Label { Text = "Сервер:", Left = 210, Top = 14, Width = 56 };
            topPanel.Controls.Add(serverLabel);

            serverTextBox.Left = 270;
            serverTextBox.Top = 10;
            serverTextBox.Width = 280;
            serverTextBox.Text = RemotingConfig.ServiceUrl;
            topPanel.Controls.Add(serverTextBox);

            connectButton.Text = "Подключиться";
            connectButton.Left = 560;
            connectButton.Top = 8;
            connectButton.Width = 130;
            connectButton.Click += OnConnectClick;
            topPanel.Controls.Add(connectButton);

            statusLabel.Left = 12;
            statusLabel.Top = 48;
            statusLabel.Width = 680;
            statusLabel.Text = "Не подключено";
            topPanel.Controls.Add(statusLabel);

            messagesList.Dock = DockStyle.Fill;
            messagesList.HorizontalScrollbar = true;
            Controls.Add(messagesList);

            var bottomPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 52,
                Padding = new Padding(12)
            };
            Controls.Add(bottomPanel);

            messageTextBox.Left = 12;
            messageTextBox.Top = 12;
            messageTextBox.Width = 560;
            messageTextBox.Enabled = false;
            messageTextBox.KeyDown += OnMessageKeyDown;
            bottomPanel.Controls.Add(messageTextBox);

            sendButton.Text = "Отправить";
            sendButton.Left = 580;
            sendButton.Top = 10;
            sendButton.Width = 110;
            sendButton.Enabled = false;
            sendButton.Click += OnSendClick;
            bottomPanel.Controls.Add(sendButton);
        }

        private void OnConnectClick(object sender, EventArgs e)
        {
            if (_connected)
            {
                Disconnect();
                return;
            }

            var name = nameTextBox.Text.Trim();
            var serverUrl = serverTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Введите ник.");
                return;
            }

            if (string.IsNullOrWhiteSpace(serverUrl))
            {
                MessageBox.Show("Введите адрес сервера.");
                return;
            }

            connectButton.Enabled = false;
            statusLabel.Text = "Подключение...";

            Task.Run(() =>
            {
                try
                {
                    ClientCallback callback;
                    var server = RemotingBootstrap.Connect(serverUrl, out callback);
                    server.Join(name, callback);

                    BeginInvoke(new Action(() =>
                    {
                        _server = server;
                        _callback = callback;
                        _userName = name;
                        _connected = true;

                        _callback.MessageReceived += OnMessageReceived;
                        _callback.UserJoined += OnUserJoined;
                        _callback.UserLeft += OnUserLeft;

                        nameTextBox.Enabled = false;
                        serverTextBox.Enabled = false;
                        messageTextBox.Enabled = true;
                        sendButton.Enabled = true;
                        connectButton.Text = "Отключиться";
                        connectButton.Enabled = true;
                        statusLabel.Text = "Подключено как " + name;
                        AppendSystemMessage("Вы подключились к серверу.");
                    }));
                }
                catch (Exception ex)
                {
                    BeginInvoke(new Action(() =>
                    {
                        connectButton.Enabled = true;
                        statusLabel.Text = "Ошибка подключения";
                        MessageBox.Show("Не удалось подключиться: " + ex.Message);
                    }));
                }
            });
        }

        private void OnSendClick(object sender, EventArgs e)
        {
            SendCurrentMessage();
        }

        private void OnMessageKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                SendCurrentMessage();
            }
        }

        private void SendCurrentMessage()
        {
            if (!_connected || _server == null)
            {
                return;
            }

            var text = messageTextBox.Text.Trim();
            if (text.Length == 0)
            {
                return;
            }

            messageTextBox.Clear();
            Task.Run(() =>
            {
                try
                {
                    _server.SendMessage(_userName, text);
                }
                catch (Exception ex)
                {
                    BeginInvoke(new Action(() =>
                    {
                        AppendSystemMessage("Ошибка отправки: " + ex.Message);
                    }));
                }
            });
        }

        private void OnMessageReceived(ChatMessage message)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<ChatMessage>(OnMessageReceived), message);
                return;
            }

            messagesList.Items.Add(message.ToString());
            messagesList.TopIndex = messagesList.Items.Count - 1;
        }

        private void OnUserJoined(string name)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(OnUserJoined), name);
                return;
            }

            AppendSystemMessage(name + " вошёл в чат.");
        }

        private void OnUserLeft(string name)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(OnUserLeft), name);
                return;
            }

            AppendSystemMessage(name + " вышел из чата.");
        }

        private void AppendSystemMessage(string text)
        {
            messagesList.Items.Add("*** " + text + " ***");
            messagesList.TopIndex = messagesList.Items.Count - 1;
        }

        private void Disconnect()
        {
            if (_server != null && _userName != null)
            {
                try
                {
                    _server.Leave(_userName);
                }
                catch
                {
                }
            }

            if (_callback != null)
            {
                _callback.MessageReceived -= OnMessageReceived;
                _callback.UserJoined -= OnUserJoined;
                _callback.UserLeft -= OnUserLeft;
            }

            _server = null;
            _callback = null;
            _connected = false;

            nameTextBox.Enabled = true;
            serverTextBox.Enabled = true;
            messageTextBox.Enabled = false;
            sendButton.Enabled = false;
            connectButton.Text = "Подключиться";
            connectButton.Enabled = true;
            statusLabel.Text = "Не подключено";
            AppendSystemMessage("Отключено от сервера.");
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (_connected)
            {
                Disconnect();
            }
        }
    }
}
