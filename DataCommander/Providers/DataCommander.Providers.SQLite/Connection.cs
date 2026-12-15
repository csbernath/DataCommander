using System.Data.Common;
using Microsoft.Data.Sqlite;
using System.Threading;
using System.Threading.Tasks;
using DataCommander.Api.Connection;
using Foundation.Log;

namespace DataCommander.Providers.SQLite;

internal sealed class Connection : ConnectionBase
{
    private static readonly ILogger Logger = LogFactory.Instance.GetCurrentTypeLog();
    private readonly SqliteConnection _sqliteConnection;

    public Connection(ConnectionStringAndCredential connectionStringAndCredential)
    {
        _sqliteConnection = new SqliteConnection(connectionStringAndCredential.ConnectionString);
        // this.sqliteConnection.Flags = SQLiteConnectionFlags.LogAll;
        // this.sqliteConnection.Trace += this.sqliteConnection_Trace;
        SetConnection(_sqliteConnection);
    }

    public override Task OpenAsync(CancellationToken cancellationToken) => _sqliteConnection.OpenAsync(cancellationToken);

    public override DbCommand CreateCommand() => _sqliteConnection.CreateCommand();

    public override string DataSource => _sqliteConnection.DataSource;

    public override string ServerVersion => _sqliteConnection.ServerVersion;

    public override Task<string?> GetConnectionInformation(CancellationToken cancellationToken)
    {
        return Task.FromResult<string?>(null);
    }

    public override Task<int> GetTransactionCountAsync(CancellationToken cancellationToken) => Task.FromResult(0);
}