using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DataCommander.Api;
using DataCommander.Api.Connection;
using MongoDB.Driver;

namespace DataCommander.Providers.MongoDB.ObjectExplorer;

public class MongoObjectExplorer : IObjectExplorer
{
    private ConnectionStringAndCredential _connectionStringAndCredential;
    private string? _currentDatabaseName;
    private string?_currentCollectionName;

    public ConnectionStringAndCredential ConnectionStringAndCredential => _connectionStringAndCredential;

    public void SetCurrentDatabaseAndCollectionName(string currentDatabaseName, string currentCollectionName)
    {
        _currentDatabaseName = currentDatabaseName;
        _currentCollectionName = currentCollectionName;
    }

    public bool Sortable => false;

    public void SetConnectionStringAndCredential(string? connectionName, ConnectionStringAndCredential connectionStringAndCredential)
    {
        _connectionStringAndCredential = connectionStringAndCredential;
    }

    public async IAsyncEnumerable<ITreeNode> GetChildren(DbConnection connection, IReadOnlyList<FilterCriterion> filterCriteria, bool refresh,
        CancellationToken cancellationToken)
    {
        var connectionString = MongoConnectionStringFactory.Create(ConnectionStringAndCredential);
        using var mongoClient = new MongoClient(connectionString);
        var listDatabasesAsyncCursor = await mongoClient.ListDatabasesAsync(cancellationToken);
        var listDatabasesAsyncEnumerable = listDatabasesAsyncCursor.ToAsyncEnumerable();
        var databases = listDatabasesAsyncEnumerable.Select(database =>
        {
            var name = database["name"].AsString;
            return new DatabaseTreeNode(this, name);
        });
        await foreach (var database in databases)
            yield return database;
    }

    public void InitializeCommand(IDbCommand command)
    {
        if (_currentDatabaseName != null && _currentCollectionName != null)
        {
            var mongoDbCommand = (MongoCommand)command;
            mongoDbCommand.SetDatabaseAndCollectionName(_currentDatabaseName, _currentCollectionName);
        }
    }
}