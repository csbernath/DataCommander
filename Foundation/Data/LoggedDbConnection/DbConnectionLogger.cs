using System;
using System.Data.Common;
using Foundation.Core;
using Foundation.Log;

namespace Foundation.Data.LoggedDbConnection;

internal sealed class DbConnectionLogger
{
    private static readonly ILogger Logger = LogFactory.Instance.GetTypeLog(typeof(DbConnectionLogger));
    private readonly LoggedDbConnection _connection;
    private BeforeOpenDbConnectionEventArgs? _beforeOpen;
    private BeforeExecuteCommandEventArgs? _beforeExecuteReader;

    public DbConnectionLogger(LoggedDbConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);

        _connection = connection;

        connection.BeforeOpen += ConnectionBeforeOpen;
        connection.AfterOpen += ConnectionAfterOpen;
        connection.BeforeExecuteReader += ConnectionBeforeExecuteReader;
        connection.AfterExecuteReader += ConnectionAfterExecuteReader;
        connection.AfterRead += ConnectionAfterRead;
    }

    private void ConnectionBeforeOpen(object? sender, BeforeOpenDbConnectionEventArgs e)
    {
        var dbConnectionStringBuilder = new DbConnectionStringBuilder { ConnectionString = e.ConnectionString };

        if (dbConnectionStringBuilder.ContainsKey("Password"))
        {
            dbConnectionStringBuilder["Password"] = "<not logged here>";
        }

        Logger.LogTrace("Opening connection {0}...", dbConnectionStringBuilder.ConnectionString);

        _beforeOpen = e;
    }

    private void ConnectionAfterOpen(object? sender, AfterOpenDbConnectionEventArgs e)
    {
        var duration = e.Timestamp - _beforeOpen!.Timestamp;
        if (e.Exception != null)
            Logger.Write(LogLevel.Error, "Opening connection finished in {0} seconds. Exception:\r\n{1}", StopwatchTimeSpanFormat.Format(duration, 3),
                e.Exception.ToLogString());
        else
            Logger.LogTrace("Opening connection finished in {0} seconds.", StopwatchTimeSpanFormat.Format(duration, 3));

        _beforeOpen = null;
    }

    private void ConnectionBeforeExecuteReader(object? sender, BeforeExecuteCommandEventArgs e) => _beforeExecuteReader = e;

    private static string ToString(LoggedDbCommandInfo command, long duration) =>
        $"Executing command started in {StopwatchTimeSpanFormat.Format(duration, 3)} seconds.\r\ncommandId: {command.CommandId},connectionState: {command.ConnectionState},database: {command.Database},executionType: {command.ExecutionType},commandType: {command.CommandType},commandTimeout: {command.CommandTimeout}\r\ncommandText: {command.CommandText}\r\nparameters:\r\n{command.Parameters}";

    private void ConnectionAfterExecuteReader(object? sender, AfterExecuteCommandEventArgs e)
    {
        var duration = e.Timestamp - _beforeExecuteReader!.Timestamp;
        if (e.Exception != null)
        {
            Logger.Write(LogLevel.Error, "{0}\r\nException:\r\n{1}", ToString(e.Command, duration), e.Exception.ToLogString());
            _beforeExecuteReader = null;
        }
        else
            Logger.LogTrace("{0}", ToString(e.Command, duration));
    }

    private void ConnectionAfterRead(object? sender, AfterReadEventArgs e)
    {
        var duration = e.Timestamp - _beforeExecuteReader!.Timestamp;
        Logger.LogTrace("{0} row(s) read in {1} seconds.", e.RowCount, StopwatchTimeSpanFormat.Format(duration, 3));
    }
}