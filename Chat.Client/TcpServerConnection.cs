using System.Net.Sockets;
using System.Text;

namespace Chat.Client;

public class TcpServerConnection : IServerConnection
{
    private readonly TcpClient _client = new();
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private StreamReader? _reader;
    private StreamWriter? _writer;

    public async Task ConnectAsync(string host, int port, CancellationToken cancellationToken)
    {
        await _client.ConnectAsync(host, port, cancellationToken);
        var stream = _client.GetStream();
        _reader = new StreamReader(stream, Encoding.UTF8);
        _writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };
    }

    public async Task<string?> ReadLineAsync(CancellationToken cancellationToken)
    {
        if (_reader == null)
            throw new InvalidOperationException("Нет подключения к серверу.");

        return await _reader.ReadLineAsync(cancellationToken);
    }

    public async Task SendLineAsync(string line)
    {
        if (_writer == null)
            throw new InvalidOperationException("Нет подключения к серверу.");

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