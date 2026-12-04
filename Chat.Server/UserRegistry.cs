using System.Collections.Concurrent;

namespace Chat.Server;

public class UserRegistry
{
    private readonly ConcurrentDictionary<string, IClientConnection> _users =
        new(StringComparer.OrdinalIgnoreCase);

    public bool TryAdd(string name, IClientConnection connection)
        => _users.TryAdd(name, connection);

    public void Remove(string name)
        => _users.TryRemove(name, out _);

    public string[] Names => _users.Keys.ToArray();

    public IClientConnection[] Connections => _users.Values.ToArray();
}
