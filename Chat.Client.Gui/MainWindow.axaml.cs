using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Chat.Client;
using Chat.Protocol;

namespace Chat.Client.Gui;

public partial class MainWindow : Window
{
    private readonly ChatClient _client;
    private bool _isClosed;

    public MainWindow()
    {
        InitializeComponent();

        var serializer = new JsonMessageSerializer(MessageTypeRegistry.CreateDefault());
        _client = new ChatClient(serializer, () => new TcpServerConnection());

        _client.ChatReceived += message => RunOnUi(() => AddChatLine(message));
        _client.SystemReceived += message => RunOnUi(() => AddSystemLine(message.Text, message.Time));
        _client.UserListReceived += users => RunOnUi(() => ShowUsers(users));
        _client.Disconnected += reason => RunOnUi(() => OnDisconnected(reason));

        Closed += (_, _) =>
        {
            _isClosed = true;
            _client.Dispose();
        };

        SetConnected(false);
        ShowStatus("Не подключено", false);
    }

    private async void ConnectButton_Click(object? sender, RoutedEventArgs e)
    {
        var host = HostBox.Text?.Trim();
        if (string.IsNullOrEmpty(host))
        {
            ShowStatus("Введите IP-адрес сервера.", true);
            return;
        }

        if (!int.TryParse(PortBox.Text?.Trim(), out var port) || port < 1 || port > 65535)
        {
            ShowStatus("Введите корректный порт (от 1 до 65535).", true);
            return;
        }

        var name = NameBox.Text?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            ShowStatus("Введите имя пользователя.", true);
            return;
        }

        ConnectButton.IsEnabled = false;
        ShowStatus("Подключение...", false);
        MessagesPanel.Children.Clear();
        UsersList.ItemsSource = null;
        UsersHeader.Text = "Участники";

        var result = await _client.ConnectAsync(host, port, name);

        if (!result.Success)
        {
            ConnectButton.IsEnabled = true;
            ShowStatus(result.Error ?? "Не удалось подключиться.", true);
            return;
        }

        SetConnected(true);
        ShowStatus($"Подключено как {name}", false);
        MessageInput.Focus();
    }

    private async void DisconnectButton_Click(object? sender, RoutedEventArgs e)
    {
        await _client.DisconnectAsync();
    }

    private async void SendButton_Click(object? sender, RoutedEventArgs e)
    {
        await SendCurrentMessageAsync();
    }

    private async void MessageInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        e.Handled = true;
        await SendCurrentMessageAsync();
    }

    private async Task SendCurrentMessageAsync()
    {
        var text = MessageInput.Text;
        if (string.IsNullOrWhiteSpace(text))
            return;

        MessageInput.Text = string.Empty;
        await _client.SendAsync(text);
        MessageInput.Focus();
    }

    private void OnDisconnected(string? reason)
    {
        SetConnected(false);
        UsersList.ItemsSource = null;
        UsersHeader.Text = "Участники";

        if (reason == null)
        {
            ShowStatus("Отключено", false);
            return;
        }

        ShowStatus(reason, true);
        AddSystemLine(reason, DateTime.Now);
    }

    private void SetConnected(bool connected)
    {
        HostBox.IsEnabled = !connected;
        PortBox.IsEnabled = !connected;
        NameBox.IsEnabled = !connected;
        ConnectButton.IsEnabled = !connected;
        DisconnectButton.IsEnabled = connected;
        MessageInput.IsEnabled = connected;
        SendButton.IsEnabled = connected;
    }

    private void ShowStatus(string text, bool isError)
    {
        StatusText.Text = text;
        StatusText.Foreground = isError ? Brushes.IndianRed : Brushes.Gray;
    }

    private void AddChatLine(BroadcastChatMessage message)
    {
        AddLine(new TextBlock
        {
            Text = $"[{message.Time:HH:mm:ss}] {message.Sender}: {message.Text}",
            TextWrapping = TextWrapping.Wrap
        });
    }

    private void AddSystemLine(string text, DateTime time)
    {
        AddLine(new TextBlock
        {
            Text = $"[{time:HH:mm:ss}] * {text}",
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.Gray,
            FontStyle = FontStyle.Italic
        });
    }

    private void AddLine(TextBlock line)
    {
        MessagesPanel.Children.Add(line);
        Dispatcher.UIThread.Post(() => Scroller.ScrollToEnd(), DispatcherPriority.Background);
    }

    private void ShowUsers(string[] users)
    {
        UsersList.ItemsSource = users.OrderBy(user => user).ToList();
        UsersHeader.Text = $"Участники ({users.Length})";
    }

    private void RunOnUi(Action action)
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (!_isClosed)
                action();
        });
    }
}
