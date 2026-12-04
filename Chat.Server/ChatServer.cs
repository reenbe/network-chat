using Chat.Protocol;

namespace Chat.Server;

public class ChatServer
{
    private readonly IMessageSerializer _serializer;
    private readonly UserRegistry _users;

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

            string? line;
            while ((line = await connection.ReadLineAsync()) != null)
            {
                Console.WriteLine($"{name}: {line}");
            }
        }
        catch (IOException)
        {
        }
        finally
        {
            if (name != null)
            {
                _users.Remove(name);
                Console.WriteLine($"{name} вышел из чата");
            }
            connection.Close();
        }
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

    private async Task<string?> RejectAsync(IClientConnection connection, string error)
    {
        await SendAsync(connection, new JoinResultMessage(false, error));
        return null;
    }

    private Task SendAsync(IClientConnection connection, Message message)
        => connection.SendLineAsync(_serializer.Serialize(message));
}
