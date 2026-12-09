using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using DataCommander.Api.Connection;

namespace DataCommander.Api;

public interface IObjectExplorer
{
    bool Sortable { get; }
    void SetConnectionStringAndCredential(string? connectionName, ConnectionStringAndCredential connectionStringAndCredential);

    Task<IEnumerable<ITreeNode>> GetChildren(DbConnection connection, IReadOnlyList<FilterCriterion> filterCriteria, bool refresh,
        CancellationToken cancellationToken);

    void InitializeCommand(IDbCommand command);
}