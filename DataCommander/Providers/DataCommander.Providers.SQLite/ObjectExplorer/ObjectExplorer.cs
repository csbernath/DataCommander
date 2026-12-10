using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using DataCommander.Api;
using DataCommander.Api.Connection;

namespace DataCommander.Providers.SQLite.ObjectExplorer;

internal sealed class ObjectExplorer : IObjectExplorer
{
    private ConnectionStringAndCredential? _connectionStringAndCredential;

    public void SetConnectionStringAndCredential(string? connectionName, ConnectionStringAndCredential connectionStringAndCredential) =>
        _connectionStringAndCredential = connectionStringAndCredential;

    public async IAsyncEnumerable<ITreeNode> GetChildren(DbConnection connection, IReadOnlyList<FilterCriterion> filterCriteria, bool refresh,
        CancellationToken cancellationToken)
    {
        yield return new DatabaseCollectionNode(_connectionStringAndCredential!);
    }

    public void InitializeCommand(IDbCommand command)
    {
        throw new System.NotImplementedException();
    }

    bool IObjectExplorer.Sortable => false;
}