using System.Net.Sockets;
using System.Text;

namespace Chat.Server;

public class TcpClientConnection : IClientConnection
{
    private readonly TcpClient _client;
    private readonly StreamReader _reader;
    private readonly StreamWriter _writer;
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    public string RemoteEndpoint { get; }

    public TcpClientConnection(TcpClient client)
    {
        _client = client;
        RemoteEndpoint = client.Client.RemoteEndPoint?.ToString() ?? "unknown";
        var stream = client.GetStream();
        _reader = new StreamReader(stream, Encoding.UTF8);
        _writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };
    }

    public async Task<string?> ReadLineAsync(CancellationToken cancellationToken = default)
    {
        return await _reader.ReadLineAsync(cancellationToken);
    }

    public async Task SendLineAsync(string line)
    {
        await _writeLock.WaitAsync();
        try
        {
            await _writer.WriteLineAsync(line);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public void Close()
    {
        _client.Close();
    }
}
