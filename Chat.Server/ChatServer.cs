using Chat.Protocol;

namespace Chat.Server;

public class ChatServer
{
    private readonly IMessageSerializer _serializer;
    private readonly UserRegistry _users;
    private long _lastMessageId;

    public ChatServer(IMessageSerializer serializer, UserRegistry users)
    {
        _serializer = serializer;
        _users = users;
    }

    public async Task HandleClientAsync(IClientConnection connection)
    {
        string? name = null;
        try
        {
            name = await JoinAsync(connection);
            if (name == null) return;

            Console.WriteLine($"{name} вошёл в чат");
            await AnnounceAsync($"{name} вошёл в чат");
            await SendUserListAsync();

            string? line;
            while ((line = await connection.ReadLineAsync()) != null)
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

                if (message is LeaveMessage)
                    break;

                if (message is ChatMessage chat && !string.IsNullOrWhiteSpace(chat.Text))
                {
                    var id = Interlocked.Increment(ref _lastMessageId);
                    var broadcast = new BroadcastChatMessage(id, name, chat.Text.Trim(), DateTime.Now);
                    Console.WriteLine($"{name}: {broadcast.Text}");
                    await BroadcastAsync(broadcast);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException)
        {
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка при работе с клиентом {name ?? connection.RemoteEndpoint}: {ex.Message}");
        }
        finally
        {
            if (name != null)
                _users.Remove(name);

            connection.Close();

            if (name != null)
            {
                Console.WriteLine($"{name} вышел из чата");
                await AnnounceAsync($"{name} вышел из чата");
                await SendUserListAsync();
            }
        }
    }

    public async Task ShutdownAsync()
    {
        await AnnounceAsync("Сервер остановлен");
        foreach (var connection in _users.Connections)
            connection.Close();
    }

    private async Task<string?> JoinAsync(IClientConnection connection)
    {
        var line = await connection.ReadLineAsync();
        if (line == null) return null;

        Message message;
        try
        {
            message = _serializer.Deserialize(line);
        }
        catch (ProtocolException ex)
        {
            return await RejectAsync(connection, ex.Message);
        }

        if (message is not JoinMessage join)
            return await RejectAsync(connection, "Первым сообщением должно быть join.");

        var name = join.Name?.Trim();

        if (string.IsNullOrEmpty(name))
            return await RejectAsync(connection, "Имя не может быть пустым.");

        if (!_users.TryAdd(name, connection))
            return await RejectAsync(connection, "Это имя уже занято.");

        try
        {
            await SendAsync(connection, new JoinResultMessage(true, null));
        }
        catch
        {
            _users.Remove(name);
            throw;
        }

        return name;
    }

    private Task AnnounceAsync(string text)
        => BroadcastAsync(new SystemMessage(text, DateTime.Now));

    private Task SendUserListAsync()
        => BroadcastAsync(new UserListMessage(_users.Names));

    private async Task BroadcastAsync(Message message)
    {
        var line = _serializer.Serialize(message);
        foreach (var connection in _users.Connections)
        {
            try
            {
                await connection.SendLineAsync(line);
            }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException)
            {
            }
        }
    }

    private async Task<string?> RejectAsync(IClientConnection connection, string error)
    {
        await SendAsync(connection, new JoinResultMessage(false, error));
        return null;
    }

    private Task SendAsync(IClientConnection connection, Message message)
        => connection.SendLineAsync(_serializer.Serialize(message));
}