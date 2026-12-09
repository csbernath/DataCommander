using System.Data.Common;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Foundation.Log;
using Microsoft.Data.SqlClient;

namespace DataCommander.Providers.SqlServer.ObjectExplorer;

internal static class ConnectionNameProvider
{
    private static readonly ILogger Logger = LogFactory.Instance.GetCurrentTypeLog();
    
    public static async Task<string> GetConnectionName(string? connectionName, string? userId, DbConnection connection, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var sqlConnectionStringBuilder = new SqlConnectionStringBuilder(connection.ConnectionString);

        if (string.IsNullOrEmpty(connectionName))
            connectionName = sqlConnectionStringBuilder.DataSource;

        string? serverVersion = null;
        var integratedSecurity = sqlConnectionStringBuilder.IntegratedSecurity;
        if (integratedSecurity)
        {
            const string commandText = @"select
    serverproperty('ProductVersion'),
    suser_sname()";
            using (var command = connection.CreateCommand())
            {
                command.CommandText = commandText;
                await using (var dataReader = await command.ExecuteReaderAsync(cancellationToken))
                {
                    while (await dataReader.ReadAsync(cancellationToken))
                    {
                        serverVersion = dataReader.GetString(0);
                        userId = dataReader.GetString(1);
                    }
                }
            }
        }
        
        stopwatch.Stop();
        Logger.LogTrace(CallerInformation.Create(), $"ELapsed: {stopwatch.ElapsedMilliseconds} ms");    

        return $"{connectionName} (SQL Server {serverVersion} - {userId})";
    }
}