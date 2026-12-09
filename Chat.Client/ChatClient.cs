using System.Net.Sockets;
using Chat.Protocol;

namespace Chat.Client;

public record ConnectResult(bool Success, string? Error);

public class ChatClient : IDisposable
{
    private readonly IMessageSerializer _serializer;
    private readonly Func<IServerConnection> _connectionFactory;
    private IServerConnection? _connection;
    private CancellationTokenSource? _cts;
    private Task? _readTask;
    private int _closed = 1;
    private volatile bool _userRequestedDisconnect;

    public event Action<BroadcastChatMessage>? ChatReceived;
    public event Action<SystemMessage>? SystemReceived;
    public event Action<string[]>? UserListReceived;
    public event Action<string?>? Disconnected;

    public ChatClient(IMessageSerializer serializer, Func<IServerConnection> connectionFactory)
    {
        _serializer = serializer;
        _connectionFactory = connectionFactory;
    }

    public bool IsConnected => _connection != null && Volatile.Read(ref _closed) == 0;

    public async Task<ConnectResult> ConnectAsync(string host, int port, string name)
    {
        if (IsConnected)
            return new ConnectResult(false, "Подключение уже установлено.");

        var connection = _connectionFactory();
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));

            await connection.ConnectAsync(host, port, timeout.Token);
            await connection.SendLineAsync(_serializer.Serialize(new JoinMessage(name)));

            var line = await connection.ReadLineAsync(timeout.Token);
            if (line == null)
                return Fail(connection, "Сервер закрыл соединение.");

            var message = _serializer.Deserialize(line);
            if (message is not JoinResultMessage result)
                return Fail(connection, "Сервер прислал неожиданный ответ.");

            if (!result.Success)
                return Fail(connection, result.Error ?? "Сервер отклонил подключение.");
        }
        catch (OperationCanceledException)
        {
            return Fail(connection, "Превышено время ожидания ответа сервера.");
        }
        catch (Exception ex) when (ex is IOException or SocketException or ProtocolException or ObjectDisposedException)
        {
            return Fail(connection, $"Не удалось подключиться к серверу: {ex.Message}");
        }

        _connection = connection;
        _cts = new CancellationTokenSource();
        _userRequestedDisconnect = false;
        Volatile.Write(ref _closed, 0);
        var token = _cts.Token;
        _readTask = Task.Run(() => ReadLoopAsync(connection, token));
        return new ConnectResult(true, null);
    }

    public async Task<bool> SendAsync(string text)
    {
        var connection = _connection;
        if (connection == null || !IsConnected || string.IsNullOrWhiteSpace(text))
            return false;

        try
        {
            await connection.SendLineAsync(_serializer.Serialize(new ChatMessage(text)));
            return true;
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException)
        {
            RaiseDisconnected("Соединение с сервером потеряно.", connection);
            return false;
        }
    }

    public async Task DisconnectAsync()
    {
        var connection = _connection;
        if (connection == null || !IsConnected)
            return;

        _userRequestedDisconnect = true;

        try
        {
            await connection.SendLineAsync(_serializer.Serialize(new LeaveMessage()));
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException)
        {
        }

        _cts?.Cancel();
        RaiseDisconnected(null, connection);

        if (_readTask != null)
            await _readTask;
    }

    public void Dispose()
    {
        _userRequestedDisconnect = true;
        _cts?.Cancel();
        _connection?.Close();
        _cts?.Dispose();
    }

    private async Task ReadLoopAsync(IServerConnection connection, CancellationToken token)
    {
        string? reason = "Соединение с сервером потеряно.";
        try
        {
            string? line;
            while ((line = await connection.ReadLineAsync(token)) != null)
            {
                Message message;
                try
                {
                    message = _serializer.Deserialize(line);
                }
                catch (ProtocolException)
                {
                    continue;
                }

                Dispatch(message);
            }

            reason = "Сервер закрыл соединение.";
        }
        catch (OperationCanceledException)
        {
            reason = null;
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException)
        {
        }
        finally
        {
            if (_userRequestedDisconnect)
                reason = null;

            RaiseDisconnected(reason, connection);
        }
    }

    private void Dispatch(Message message)
    {
        switch (message)
        {
            case BroadcastChatMessage chat:
                ChatReceived?.Invoke(chat);
                break;
            case SystemMessage system:
                SystemReceived?.Invoke(system);
                break;
            case UserListMessage list:
                UserListReceived?.Invoke(list.Users);
                break;
        }
    }

    private void RaiseDisconnected(string? reason, IServerConnection connection)
    {
        if (Interlocked.Exchange(ref _closed, 1) != 0)
            return;

        connection.Close();
        Disconnected?.Invoke(reason);
    }

    private static ConnectResult Fail(IServerConnection connection, string error)
    {
        connection.Close();
        return new ConnectResult(false, error);
    }
}