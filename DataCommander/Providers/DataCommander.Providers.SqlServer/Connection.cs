using System;
using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using DataCommander.Api.Connection;
using Foundation.Core;
using Foundation.Core.ClockAggregate;
using Foundation.Data;
using Foundation.Data.SqlClient;
using Foundation.Log;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using ILogger = Foundation.Log.ILogger;

namespace DataCommander.Providers.SqlServer;

internal sealed class Connection : ConnectionBase
{
    private static readonly ILogger Logger = LogFactory.Instance.GetCurrentTypeLog();
    private readonly ConnectionStringAndCredential _connectionStringAndCredential;
    private SqlConnection? _sqlConnection;

    public Connection(ConnectionStringAndCredential connectionStringAndCredential)
    {
        _connectionStringAndCredential = connectionStringAndCredential;
        CreateConnection();
    }

    public override string DataSource => _sqlConnection!.DataSource!;
    public override string ServerVersion => _sqlConnection!.ServerVersion!;

    public override async Task<string?> GetConnectionInformation(CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(_sqlConnection);
        var executor = _sqlConnection.CreateCommandAsyncExecutor();
        var commandText = @"select
    @@version,
    suser_sname()";
        string? version = null;
        string? userName = null;
        await executor.ExecuteReaderAsync(
            new ExecuteReaderRequest(commandText),
            async (dataReader, cancellationToken) =>
            {
                while (await dataReader.ReadAsync(cancellationToken))
                {
                    version = dataReader.GetString(0);
                    userName = dataReader.GetString(1);
                }
            },
            cancellationToken);

        var serverVersion = _sqlConnection.ServerVersion;
        var contains = SqlServerVersionInfoRepository.TryGetByVersion(serverVersion, out var sqlServerVersionInfo);
        var description = contains ? sqlServerVersionInfo!.Name : "(not found)";

        var stringBuilder = new StringBuilder();

        var sqlConnectionStringBuilder = new SqlConnectionStringBuilder(_connectionStringAndCredential.ConnectionString);
        if (sqlConnectionStringBuilder.IntegratedSecurity)
            stringBuilder.AppendLine($"User name:           {userName}");

        stringBuilder.AppendLine($"Description:         {description}");
        stringBuilder.AppendLine($"ServerProcessId:     {_sqlConnection.ServerProcessId}");

        stringBuilder.AppendLine(version);
        return stringBuilder.ToString();
    }

    public override async Task<int> GetTransactionCountAsync(CancellationToken cancellationToken)
    {
        var executor = _sqlConnection!.CreateCommandAsyncExecutor();
        var scalar = await executor.ExecuteScalarAsync(new CreateCommandRequest("select @@trancount"), cancellationToken);
        var transactionCount = (int)scalar!;
        return transactionCount;
    }

    private void CreateConnection()
    {
        _sqlConnection = ConnectionFactory.CreateConnection(_connectionStringAndCredential);
        SetConnection(_sqlConnection);
        _sqlConnection.FireInfoMessageEventOnUserErrors = true;
        _sqlConnection.InfoMessage += OnInfoMessage;
        _sqlConnection.StateChange += OnStateChange;
    }

    private void OnStateChange(object? sender, StateChangeEventArgs e)
    {
        var text = $"Connection.State changed. OriginalState: {e.OriginalState}, CurrentState: {e.CurrentState}";
        InvokeInfoMessage(
        [
            InfoMessageFactory.Create(InfoMessageSeverity.Information, null, text)
        ]);
    }

    public override async Task OpenAsync(CancellationToken cancellationToken)
    {
        var start = Stopwatch.GetTimestamp();
        ArgumentNullException.ThrowIfNull(_sqlConnection);
        await _sqlConnection.OpenAsync(cancellationToken);
        var elapsed = Stopwatch.GetTimestamp() - start;
        Logger.LogTrace(CallerInformation.Create(), $"Elapsed time: {StopwatchTimeSpanFormat.Format(elapsed, 3)}");
    }

    private long _createCommandTimestamp;

    private void OnInfoMessage(object? sender, SqlInfoMessageEventArgs e)
    {
        var clock = ClockAggregateRepository.Singleton.Get();
        var localTime = clock.GetLocalDateTimeOffsetFromCurrentEnvironmentTickCount64();
        var infoMessages = SqlServerProvider.ToInfoMessages(e.Errors, localTime);

        if (e.Errors.Count > 0)
        {
            var error = e.Errors[0];
            if (error.Number == SqlErrorNumber.PercentProcessed)
            {
                var elapsed = Stopwatch.GetTimestamp() - _createCommandTimestamp;
                var index = error.Message.IndexOf(' ');
                var percentString = error.Message[..index];
                var percent = int.Parse(percentString);
                var remainingPercent = 100 - percent;
                var estimated = (long)Math.Round(100.0 / percent * elapsed);
                var estimatedRemaining = remainingPercent * elapsed / percent;
                var infoMessage = new InfoMessage(localTime, InfoMessageSeverity.Verbose, null,
                    $"Estimated time: {StopwatchTimeSpanFormat.Format(estimated, 0)} remaining time: {StopwatchTimeSpanFormat.Format(estimatedRemaining, 0)}, finishes at: {LocalTime.Default.Now.AddSeconds(estimatedRemaining * StopwatchConstants.SecondsPerTick)}");
                infoMessages.Add(infoMessage);
            }
        }

        InvokeInfoMessage(infoMessages);
    }

    public override DbCommand CreateCommand()
    {
        _createCommandTimestamp = Stopwatch.GetTimestamp();
        return _sqlConnection!.CreateCommand();
    }
}