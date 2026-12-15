using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;

namespace DataCommander.Api;

public interface IQueryForm
{
    void ShowMessage(Exception exception);
    Task ShowDataSet(DataSet dataSet);
    void SetStatusbarPanelText(string text);
    void ShowText(string text);
    void SetClipboardText(string text);
    void EditRows(string query);

    ICancelableOperationForm CreateCancelableOperationForm(
        CancellationTokenSource cancellationTokenSource,
        TimeSpan showDialogDelay,
        string formText,
        string textBoxText);
}