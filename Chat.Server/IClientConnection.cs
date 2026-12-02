namespace Chat.Server;

public interface IClientConnection
{
    string RemoteEndpoint { get; }
    Task<string?> ReadLineAsync(CancellationToken cancellationToken = default);
    Task SendLineAsync(string line);
    void Close();
}
