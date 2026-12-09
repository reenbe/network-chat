namespace Chat.Client;

public interface IServerConnection
{
    Task ConnectAsync(string host, int port, CancellationToken cancellationToken);
    Task<string?> ReadLineAsync(CancellationToken cancellationToken);
    Task SendLineAsync(string line);
    void Close();
}