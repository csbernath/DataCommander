using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using DataCommander.Api;
using DataCommander.Api.Connection;

namespace DataCommander.Providers.OleDb;

internal sealed class ObjectExplorer(IProvider provider) : IObjectExplorer
{
    private readonly IProvider _provider = provider;

    public bool Sortable => false;

    private ConnectionStringAndCredential _connectionStringAndCredential;

    void IObjectExplorer.SetConnectionStringAndCredential(string? connectionName, ConnectionStringAndCredential? connectionStringAndCredential) =>
        _connectionStringAndCredential = connectionStringAndCredential;

    public Task<IEnumerable<ITreeNode>> GetChildren(DbConnection connection, IReadOnlyList<FilterCriterion> filterCriteria, bool refresh,
        CancellationToken cancellationToken)
    {
        var treeNodes = new ITreeNode[]
        {
            new CatalogsNode(_connectionStringAndCredential)
        };
        return Task.FromResult<IEnumerable<ITreeNode>>(treeNodes);
    }

    public void InitializeCommand(IDbCommand command)
    {
        throw new NotImplementedException();
    }
}