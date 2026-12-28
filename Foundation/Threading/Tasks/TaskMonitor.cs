using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Foundation.Core;
using Foundation.Log;
using Foundation.Text;

namespace Foundation.Threading.Tasks;

public static class TaskMonitor
{
    private static readonly ILogger Logger = LogFactory.Instance.GetCurrentTypeLog();
    private static readonly HashSet<TaskInfo> Tasks = [];
    private static Lock TasksLock = new();

    private static readonly StringTableColumnInfo<TaskInfo>[] Columns =
    [
        StringTableColumnInfoFactory.Create<TaskInfo, int>("Id", StringTableColumnAlign.Right, s => s.Id),
        new("Name", StringTableColumnAlign.Left, s => s.Name),
        StringTableColumnInfoFactory.Create<TaskInfo, int?>("ManagedThreadId", StringTableColumnAlign.Right, s => s.ManagedThreadId),
        StringTableColumnInfoFactory.Create<TaskInfo, bool?>("IsThreadPoolThread", StringTableColumnAlign.Left, s => s.IsThreadPoolThread),
        new("CreationTime", StringTableColumnAlign.Left, s => ToString(s.CreationTime)),
        new("StartTime", StringTableColumnAlign.Left, s => ToString(s.StartTime)),
        new("CompletedTime", StringTableColumnAlign.Left, s => ToString(s.CompletedTime)),
        StringTableColumnInfoFactory.Create<TaskInfo, TimeSpan?>("CompletedTimeSpan", StringTableColumnAlign.Left, s => s.CompletedTimeSpan),
        StringTableColumnInfoFactory.Create<TaskInfo, bool>("IsAlive", StringTableColumnAlign.Left, s => s.IsAlive),
        StringTableColumnInfoFactory.Create<TaskInfo, bool>("IsCompleted", StringTableColumnAlign.Left, s => s.IsCompleted)
    ];

    public static int Count => Tasks.Count;

    public static CreateTaskResponse CreateTask(
        Action<object> action,
        object state,
        TaskCreationOptions taskCreationOptions,
        string name,
        CancellationToken cancellationToken)
    {
        var monitoredTaskState = new MonitoredTaskActionState
        {
            Action = action,
            State = state
        };

        var task = new Task(ExecuteAction, monitoredTaskState, cancellationToken, taskCreationOptions);
        var taskInfo = new TaskInfo(task, name);
        monitoredTaskState.TaskInfo = taskInfo;

        using (TasksLock.EnterScope())
            Tasks.Add(taskInfo);        

        return new CreateTaskResponse(task, taskInfo);
    }

    public static CreateTaskResponse<TResult> CreateTask<TResult>(
        Func<object, TResult> function,
        object state,
        TaskCreationOptions taskCreationOptions,
        string name,
        CancellationToken cancellationToken)
    {
        var monitoredTaskState = new MonitoredTaskFunctionState<TResult>
        {
            Function = function,
            State = state
        };

        var task = new Task<TResult>(ExecuteFunction<TResult>, monitoredTaskState, cancellationToken, taskCreationOptions);
        var taskInfo = new TaskInfo(task, name);
        monitoredTaskState.TaskInfo = taskInfo;

        using (TasksLock.EnterScope())
            Tasks.Add(taskInfo);        

        return new CreateTaskResponse<TResult>(task, taskInfo);
    }

    public static string ToStringTableString()
    {
        string stringTableString;

        using (TasksLock.EnterScope())        
            stringTableString = Tasks.ToString(Columns);

        return stringTableString;
    }

    public static int RemoveGarbageCollectedTasks()
    {
        int count;

        using (TasksLock.EnterScope())        
            count = Tasks.RemoveWhere(s => !s.IsAlive);        

        return count;
    }

    private static void ExecuteAction(object? state)
    {
        var monitoredTaskState = (MonitoredTaskActionState)state!;
        var taskInfo = monitoredTaskState.TaskInfo!;
        taskInfo.StartTime = LocalTime.Default.Now;
        var thread = Thread.CurrentThread;
        taskInfo.ManagedThreadId = thread.ManagedThreadId;
        taskInfo.IsThreadPoolThread = thread.IsThreadPoolThread;

        try
        {
            monitoredTaskState.Action!(monitoredTaskState.State!);
        }
        finally
        {
            taskInfo.IsCompleted = true;
            taskInfo.CompletedTime = LocalTime.Default.Now;
        }
    }

    private static TResult ExecuteFunction<TResult>(object? state)
    {
        var monitoredTaskState = (MonitoredTaskFunctionState<TResult>)state!;
        var taskInfo = monitoredTaskState.TaskInfo!;
        taskInfo.StartTime = LocalTime.Default.Now;
        var thread = Thread.CurrentThread;
        taskInfo.ManagedThreadId = thread.ManagedThreadId;
        taskInfo.IsThreadPoolThread = thread.IsThreadPoolThread;

        TResult result;

        try
        {
            result = monitoredTaskState.Function!(monitoredTaskState.State!);
        }
        finally
        {
            taskInfo.IsCompleted = true;
            taskInfo.CompletedTime = LocalTime.Default.Now;
        }

        return result;
    }

    private static string ToString(DateTime dateTime) => dateTime.ToString("HH:mm:ss.fff");

    private static string? ToString(DateTime? dateTime)
    {
        var s = dateTime != null
            ? ToString(dateTime.Value)
            : null;
        return s;
    }
}