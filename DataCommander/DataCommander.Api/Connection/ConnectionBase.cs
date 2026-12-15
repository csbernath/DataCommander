using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

namespace DataCommander.Api.Connection;

public abstract class ConnectionBase : IDisposable, IAsyncDisposable
{
    private DbConnection? _connection;

    public DbConnection? Connection => _connection!;
    protected void SetConnection(DbConnection connection) => _connection = connection;
    
    public abstract Task OpenAsync(CancellationToken cancellationToken);

    public abstract DbCommand CreateCommand();
    public abstract string DataSource { get; }

    public string? Database => _connection?.Database;

    public abstract string ServerVersion { get; }

    public abstract Task<string?> GetConnectionInformation(CancellationToken cancellationToken);

    public ConnectionState? State => Connection?.State;

    public abstract Task<int> GetTransactionCountAsync(CancellationToken cancellationToken);
    protected void InvokeInfoMessage(IReadOnlyCollection<InfoMessage> messages) => InfoMessage?.Invoke(messages);
    public event InfoMessageEventHandler? InfoMessage;
    public event EventHandler<DatabaseChangedEventArgs>? DatabaseChanged;

    public void Dispose() => Connection?.Dispose();

    public async ValueTask DisposeAsync() => await Connection!.DisposeAsync();
}