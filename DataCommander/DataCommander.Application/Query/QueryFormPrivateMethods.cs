using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Data.OleDb;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using DataCommander.Api;
using DataCommander.Api.Connection;
using DataCommander.Api.Query;
using DataCommander.Application.ResultWriter;
using Foundation.Core;
using Foundation.Data;
using Foundation.Log;
using Foundation.Text;
using Foundation.Threading;
using ContextMenu = DataCommander.Api.ContextMenu;
using MenuItem = DataCommander.Api.MenuItem;

namespace DataCommander.Application.Query;

public sealed partial class QueryForm
{
    private static void CloseResultTabPage(TabPage tabPage)
    {
        foreach (Control control in tabPage.Controls)
            control.Dispose();

        tabPage.Controls.Clear();
    }

    private void CloseResultSetTabPage(TabPage tabPage)
    {
        _resultsTabControl.TabPages.Remove(tabPage);
        var control = tabPage.Controls[0];
        if (control is TabControl tabControl)
        {
            var tabPages = tabControl.TabPages.Cast<TabPage>().ToList();
            foreach (var subTabPage in tabPages)
            {
                tabControl.TabPages.Remove(subTabPage);
                CloseResultTabPage(subTabPage);
            }
        }
        else
            CloseResultTabPage(tabPage);
    }

    private bool SaveTextOnFormClosing()
    {
        var cancel = false;
        var length = QueryTextBox.Text.Length;
        if (length > 0)
        {
            var caption = MessageBoxCaption.Value;
            var text = $"The text in {Text} has been changed.\r\nDo you want to save the changes?";
            var result = DataCommanderMessageBox.MessageBox.Show(this, text, caption, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Exclamation);
            switch (result)
            {
                case DialogResult.Yes:
                    if (_fileName != null)
                        Save(_fileName);
                    else
                        ShowSaveFileDialog();

                    break;

                case DialogResult.No:
                    break;

                case DialogResult.Cancel:
                    cancel = true;
                    break;
            }
        }

        return cancel;
    }

    private bool CancelQueryOnFormClosing()
    {
        var cancel = false;
        if (_dataAdapter != null)
        {
            var caption = MessageBoxCaption.Value;            
            var text = "Are you sure you wish to cancel this query?";
            var result = DataCommanderMessageBox.MessageBox.Show(this, text, caption, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Exclamation);
            if (result == DialogResult.Yes)
            {
                CancelCommandQuery();
                _timer.Enabled = false;
            }
            else
                cancel = true;
        }

        return cancel;
    }

    private bool AskUserToCommitTransactions()
    {
        var cancel = false;
        const string text = "There are uncommitted transaction(s). Do you wish to commit these transaction(s) before closing the window?";
        var result = DataCommanderMessageBox.MessageBox.Show(this, text, MessageBoxCaption.Value, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button1);
        switch (result)
        {
            case DialogResult.Yes:
            case DialogResult.Cancel:
                cancel = true;
                break;

            case DialogResult.No:
                break;
        }

        return cancel;
    }

    private bool CommitTransactionOnFormClosing()
    {
        var cancel = false;
        if (Connection is { State: ConnectionState.Open })
        {
            try
            {
                var cancellationTokenSource = new CancellationTokenSource();
                var cancellationToken = cancellationTokenSource.Token;
                var cancelableOperationForm = new CancelableOperationForm(this, cancellationTokenSource, TimeSpan.FromSeconds(1),
                    MessageBoxCaption.Value, "Getting transaction count...", _colorTheme);
                var transactionCount = cancelableOperationForm.Execute(new Task<int>(() => Connection.GetTransactionCountAsync(cancellationToken).Result));
                var hasTransactions = transactionCount > 0;
                if (hasTransactions)
                    cancel = AskUserToCommitTransactions();
            }
            catch (Exception exception)
            {
                AddInfoMessage(InfoMessageFactory.Create(InfoMessageSeverity.Error, null, exception.ToString()));
                var caption = MessageBoxCaption.Value;                
                var text = @$"Getting transaction count failed. Close window?

{exception.Message}";
                if (DataCommanderMessageBox.MessageBox.Show(this, text, caption, MessageBoxButtons.YesNo, MessageBoxIcon.Error) == DialogResult.No)
                    cancel = true;
            }
        }

        return cancel;
    }

    private void CloseConnectionOnFormClosing()
    {
        _cancellationTokenSource.Cancel();

        if (Connection != null)
        {
            var dbConnection = Connection.Connection;
            if (dbConnection != null)
            {
                var dataSource = Connection.DataSource;
                _parentStatusBar.Items[0].Text = $"Closing connection to data source {dataSource}'....";

                dbConnection.Close();

                _parentStatusBar.Items[0].Text = $"Connection to data source {dataSource} closed.";
                dbConnection.Dispose();
            }

            Connection = null;
        }

        if (_toolStrip != null)
        {
            _toolStrip.Dispose();
            _toolStrip = null;
        }
    }

    private void SetResultWriterType(ResultWriterType tableStyle)
    {
        TableStyle = tableStyle;
        _sbPanelTableStyle.Text = tableStyle.ToString();
    }

    private void AddTable(OleDbConnection oleDbConnection, DataSet dataSet, Guid guid, string name)
    {
        try
        {
            var dataTable = oleDbConnection.GetOleDbSchemaTable(guid, null)!;
            dataTable.TableName = name;
            dataSet.Tables.Add(dataTable);
        }
        catch (Exception e)
        {
            _messagesTextBox.Text += e.ToString();
        }
    }

    private void CloseResultSetTabPages()
    {
        var tabPages = _resultsTabControl.TabPages.Cast<TabPage>().ToArray();

        foreach (var tabPage in tabPages)
            CloseResultSetTabPage(tabPage);

        ResultSetCount = 0;
    }

    private void CancelCommandQuery()
    {
        Logger.LogTrace(ThreadMonitor.ToStringTableString());
        const string message = "Canceling query...";
        AddInfoMessage(InfoMessageFactory.Create(InfoMessageSeverity.Information, null, message));
        SetStatusbarPanelText(message);
        _cancel = true;
        SetGui(CommandState.None);
        
        _dataAdapterCancellationTokenSource!.Cancel();
        _dataAdapter!.Cancel();
    }

    private void WriteRowCount(long rowCount, int scale)
    {
        var ticks = _stopwatch.ElapsedTicks;
        _sbPanelTimer.Text = StopwatchTimeSpanFormat.Format(ticks, scale);
        var text = $"{rowCount:N0} rows";
        if (rowCount > 0)
        {
            var seconds = (double)ticks / Stopwatch.Frequency;
            var rowsPerSecond = Math.Round(rowCount / seconds, 0);
            text += $" ({rowsPerSecond:N0} rows/sec)";
        }

        _sbPanelRows.Text = text;
    }

    private void ShowTimer()
    {
        if (_dataAdapter != null)
        {
            var rowCount = _dataAdapter.RowCount;
            WriteRowCount(rowCount, 0);
        }
    }

    private ContextMenuStrip? GetContextMenu(ITreeNode treeNode)
    {
        var contextMenu = treeNode.GetContextMenu();
        var contextMenuStrip = contextMenu != null
            ? ToContextMenuStrip(contextMenu)
            : null;
        return contextMenuStrip;
    }

    private ContextMenuStrip ToContextMenuStrip(ContextMenu contextMenu)
    {
        ToolStripItem[] menuItems = [.. contextMenu.MenuItems.Select(ToToolStripMenuItem)];

        var contextMenuStrip = new ContextMenuStrip();
        contextMenuStrip.Items.AddRange(menuItems);

        return contextMenuStrip;
    }

    private ToolStripMenuItem ToToolStripMenuItem(MenuItem source)
    {
        var item = new ToolStripMenuItem(source.Text, null, (_, args) =>
        {
            try
            {
                source.OnClick!(this, args);
            }
            catch (Exception exception)
            {
                DataCommanderMessageBox.MessageBox.Show(this, exception.Message, MessageBoxCaption.Value, MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        });
        var dropdownItems = source.DropDownItems
            .Select(ToToolStripMenuItem)
            .Cast<ToolStripItem>()
            .ToArray();
        item.DropDownItems.AddRange(dropdownItems);
        return item;
    }

    private static TreeNode? FindTreeNode(TreeNode parent, IStringMatcher matcher)
    {
        TreeNode? found = null;

        if (matcher.IsMatch(parent.Text))
            found = parent;
        else
        {
            foreach (TreeNode child in parent.Nodes)
            {
                found = FindTreeNode(child, matcher);

                if (found != null)
                    break;
            }
        }

        return found;
    }

    private void FindText(string text)
    {
        var found = false;
        var control = ActiveControl!;

        try
        {
            Cursor = Cursors.WaitCursor;
            SetStatusbarPanelText($"Finding {text}...");
            var options = _findTextForm.RichTextBoxFinds;
            var comparison = options switch
            {
                RichTextBoxFinds.None => StringComparison.InvariantCultureIgnoreCase,
                RichTextBoxFinds.MatchCase => StringComparison.InvariantCulture,
                RichTextBoxFinds.WholeWord => throw new NotImplementedException(),// TODO
                _ => throw new NotImplementedException(),
            };
            IStringMatcher matcher = new StringMatcher(text, comparison);

            if (control is TreeView treeView)
            {
                var treeNode2 = treeView.SelectedNode!.FirstNode;

                if (treeNode2 == null || treeNode2.Tag == null)
                    treeNode2 = treeView.SelectedNode.NextNode;

                var treeNode = treeNode2;

                while (treeNode != null)
                {
                    treeNode2 = FindTreeNode(treeNode, matcher);

                    if (treeNode2 != null)
                    {
                        treeView.SelectedNode = treeNode2;
                        found = true;
                        break;
                    }
                    else
                        treeNode = treeNode.NextNode;
                }
            }
            else
            {
                var dataTableEditor = control as DataTableEditor;

                if (dataTableEditor == null)
                    dataTableEditor = control.Parent as DataTableEditor;

                if (dataTableEditor != null)
                {
                    var dataTable = dataTableEditor.DataTable;

                    if (dataTable != null)
                    {
                        if (text.StartsWith("RowFilter="))
                        {
                            var rowFilter = text[5..];
                            var dataView = dataTable.DefaultView;
                            dataView.RowFilter = rowFilter;
                            var count = dataView.Count;
                            found = count > 0;
                            SetStatusbarPanelText($"{count} rows found. RowFilter: {rowFilter}");
                        }
                        else if (text.StartsWith("Sort="))
                        {
                            var sort = text[5..];
                            var dataView = dataTable.DefaultView;
                            dataView.Sort = sort;
                            SetStatusbarPanelText($"Rows sorted by {sort}.");
                        }
                        else
                        {
                            var dataGrid = dataTableEditor.DataGrid;
                            var cell = dataGrid.CurrentCell;
                            var rowIndex = cell!.RowIndex;
                            var columnIndex = cell.ColumnIndex;
                            found = QueryFormStaticMethods.FindText(dataTable.DefaultView, matcher, ref rowIndex, ref columnIndex);

                            if (found)
                            {
                                dataGrid.CurrentCell = dataGrid[columnIndex, rowIndex];
                            }
                        }
                    }
                    else
                        found = false;
                }
                else
                {
                    if (control is not RichTextBox richTextBox)
                    {
                        richTextBox = QueryTextBox.RichTextBox;
                    }

                    var start = richTextBox.SelectionStart + richTextBox.SelectionLength;
                    var location = richTextBox.Find(text, start, options);
                    found = location >= 0;
                }
            }
        }
        finally
        {
            SetStatusbarPanelText(null);
            Cursor = Cursors.Default;
        }

        if (!found)
        {
            var message = $"The specified text was not found.\r\n\r\nText: {text}\r\nControl: {control.Name}";
            DataCommanderMessageBox.MessageBox.Show(this, message, MessageBoxCaption.Value);
        }
    }

    private void Save(string fileName)
    {
        Cursor = Cursors.WaitCursor;

        try
        {
            SetStatusbarPanelText($"Saving file {fileName}...");
            const RichTextBoxStreamType type = RichTextBoxStreamType.UnicodePlainText;
            var encoding = Encoding.Unicode;

            using (var stream = File.Create(fileName))
            {
                var preamble = encoding.GetPreamble();
                stream.Write(preamble, 0, preamble.Length);
                QueryTextBox.RichTextBox.SaveFile(stream, type);
            }

            _fileName = fileName;
            SetText();
            SetStatusbarPanelText($"File {fileName} saved successfully.");
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void ShowSaveFileDialog()
    {
        var saveFileDialog = new SaveFileDialog
        {
            Title = "Save Query",
            Filter = "Query Files (*.sql)|*.sql",
            AddExtension = true,
            OverwritePrompt = true,
            DefaultExt = "sql"
        };

        if (saveFileDialog.ShowDialog() == DialogResult.OK)
        {
            var fileName = saveFileDialog.FileName;
            Save(fileName);
        }
    }

    private GetCompletionResult GetCompletion()
    {
        var textBox = QueryTextBox.RichTextBox;
        var text = textBox.Text;
        var position = textBox.SelectionStart;
        var cancellationTokenSource = new CancellationTokenSource();
        var showDialogDelay = TimeSpan.FromSeconds(1);
        const string textBoxText = @"Getting completion result...

Please wait...";
        var cancelableOperationForm =
            new CancelableOperationForm(this, cancellationTokenSource, showDialogDelay, MessageBoxCaption.Value, textBoxText, _colorTheme);
        var startTimestamp = Stopwatch.GetTimestamp();
        var response = cancelableOperationForm.Execute(new Task<GetCompletionResult>(() =>
            Provider.GetCompletion(Connection!, _transaction, text, position, cancellationTokenSource.Token).Result));
        var elapsed = Stopwatch.GetTimestamp() - startTimestamp;
        var from = response.FromCache ? "cache" : "data source";
        var count = response.Items != null ? response.Items.Count : 0;
        SetStatusbarPanelText($"GetCompletion returned {count} items from {from} in {StopwatchTimeSpanFormat.Format(elapsed, 3)} seconds.");
        return response;
    }

    private async Task ExecuteReader(CommandBehavior commandBehavior, CancellationToken cancellationToken)
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            _sqlStatement = new SqlParser(Query);
            _command = _sqlStatement.CreateCommand(Provider, Connection, _commandType, _commandTimeout);
            _objectExplorer?.InitializeCommand(_command);

            if (_command != null)
            {
                DbDataReader? dataReader = null;

                try
                {
                    while (true)
                    {
                        try
                        {
                            dataReader = await _command.ExecuteReaderAsync(commandBehavior, cancellationToken);
                            break;
                        }
                        catch
                        {
                            if (Connection.Connection == null || (Connection.Connection != null && Connection.Connection.State == ConnectionState.Open))
                            {
                                throw;
                            }
                            else
                            {
                                AddInfoMessage(InfoMessageFactory.Create(InfoMessageSeverity.Information, null, "Opening connection..."));
                                await Connection.OpenAsync(CancellationToken.None);
                                AddInfoMessage(InfoMessageFactory.Create(InfoMessageSeverity.Information, null, "Connection opened successfully."));
                            }
                        }
                    }

                    DataSet? dataSet = null;
                    var i = 1;

                    do
                    {
                        var dataTable = await Provider.GetSchemaTable(dataReader, cancellationToken);

                        if (dataTable != null)
                        {
                            if (dataSet == null)
                                dataSet = new DataSet();

                            dataTable.TableName = "SchemaTable" + i;
                            dataSet.Tables.Add(dataTable);
                            i++;
                        }
                    } while (dataReader.NextResult());

                    ShowDataSet(dataSet!);
                    _tabControl.SelectedTab = _resultsTabPage;
                }
                finally
                {
                    if (dataReader != null)
                        dataReader.Close();
                }
            }

            Cursor = Cursors.Default;
        }
        catch (Exception ex)
        {
            Cursor = Cursors.Default;
            ShowMessage(ex);
        }
    }

    private async Task ExecuteQuerySingleRow(CancellationToken cancellationToken)
    {
        try
        {
            _sqlStatement = new SqlParser(Query);
            _command = _sqlStatement.CreateCommand(Provider, Connection!, _commandType, _commandTimeout);
            var dataSet = new DataSet();
            using (var dataReader = _command.ExecuteReader())
            {
                var tableIndex = 0;

                while (true)
                {
                    var schemaTable = await Provider.GetSchemaTable(dataReader, cancellationToken);
                    var dataReaderHelper = Provider.CreateDataReaderHelper(dataReader);
                    var rowIndex = 0;

                    while (dataReader.Read())
                    {
                        var values = new object[dataReader.FieldCount];
                        dataReaderHelper.GetValues(values);

                        var dataTable = new DataTable($"Table[{tableIndex}].Rows[{rowIndex}]");
                        dataTable.Columns.Add(" ", typeof(int));
                        dataTable.Columns.Add("Name", typeof(string));
                        dataTable.Columns.Add("Value");
                        var count = schemaTable!.Rows.Count;

                        for (var i = 0; i < count; ++i)
                        {
                            var schemaRow = schemaTable.Rows[i];
                            var columnName = schemaRow["Name"].ToString();

                            var dataRow = dataTable.NewRow();
                            dataRow[0] = i + 1;
                            dataRow[1] = columnName;
                            dataRow[2] = values[i];
                            dataTable.Rows.Add(dataRow);
                        }

                        dataSet.Tables.Add(dataTable);

                        if (rowIndex == 100)
                            break;

                        ++rowIndex;
                    }

                    if (!dataReader.NextResult())
                        break;

                    ++tableIndex;
                }
            }

            ShowDataSet(dataSet);
            _tabControl.SelectedTab = _resultsTabPage;
        }
        catch (Exception ex)
        {
            ShowMessage(ex);
        }
    }

    private void SetTransaction(DbTransaction transaction)
    {
        if (_transaction == null && transaction != null)
        {
            _transaction = transaction;
            AddInfoMessage(InfoMessageFactory.Create(InfoMessageSeverity.Information, null, "Transaction created successfully."));
            _tabControl.SelectedTab = _messagesTabPage;
            _beginTransactionToolStripMenuItem.Enabled = false;
            _commitTransactionToolStripMenuItem.Enabled = true;
            _rollbackTransactionToolStripMenuItem.Enabled = true;
        }
    }

    private void InvokeSetTransaction(DbTransaction transaction) => Invoke(() => SetTransaction(transaction));

    internal void ScriptQueryAsCreateTable()
    {
        var sqlStatement = new SqlParser(Query);
        var command = sqlStatement.CreateCommand(Provider, Connection, _commandType, _commandTimeout);

        var forms = DataCommanderApplication.Instance.MainForm!.MdiChildren;
        var index = Array.IndexOf(forms, this);
        IProvider destinationProvider;

        if (index < forms.Length - 1)
        {
            var nextQueryForm = (QueryForm)forms[index + 1];
            destinationProvider = nextQueryForm.Provider;
        }
        else
            destinationProvider = Provider;

        DataTable schemaTable;
        string[] dataTypeNames;

        using (var dataReader = command.ExecuteReader(CommandBehavior.SchemaOnly))
        {
            schemaTable = dataReader.GetSchemaTable()!;
            dataTypeNames = new string[dataReader.FieldCount];

            for (var i = 0; i < dataReader.FieldCount; i++)
                dataTypeNames[i] = dataReader.GetDataTypeName(i);
        }

        var tableName = command.CommandType == CommandType.StoredProcedure ? command.CommandText : sqlStatement.FindTableName();
        var createTable = new StringBuilder();
        createTable.Append($"create table [{tableName}]\r\n(\r\n");
        var stringTable = new StringTable(3);
        var last = schemaTable!.Rows.Count - 1;

        for (var i = 0; i <= last; i++)
        {
            var dataRow = schemaTable.Rows[i];
            var schemaRow = FoundationDbColumnFactory.Create(dataRow);
            var row = stringTable.NewRow();
            var typeName = destinationProvider.GetColumnTypeName(Provider, dataRow, dataTypeNames[i]);
            row[1] = schemaRow.ColumnName;
            row[2] = typeName;
            var allowDbNull = schemaRow.AllowDbNull;

            if (allowDbNull == false)
                row[2] += " not null";

            if (i < last)
                row[2] += ',';

            stringTable.Rows.Add(row);
        }

        createTable.Append(stringTable.ToString(4));
        createTable.Append(')');
        var commandText = createTable.ToString();

        AddInfoMessage(InfoMessageFactory.Create(InfoMessageSeverity.Information, null, "\r\n" + commandText));
    }

    internal void CopyTable()
    {
        var forms = DataCommanderApplication.Instance.MainForm!.MdiChildren;
        var index = Array.IndexOf(forms, this);
        if (index < forms.Length - 1)
        {
            var nextQueryForm = (QueryForm)forms[index + 1];
            var destinationProvider = nextQueryForm.Provider;
            var destinationConnection = nextQueryForm.Connection;
            var sqlStatement = new SqlParser(Query);
            _command = sqlStatement.CreateCommand(Provider, Connection!, _commandType, _commandTimeout);
            var tableName = _command.CommandType == CommandType.StoredProcedure
                ? _command.CommandText
                : sqlStatement.FindTableName()!;
            if (tableName[0] == '[' && destinationProvider.Identifier == "System.Data.OracleClient")
                tableName = tableName[1..^1];
            IResultWriter resultWriter = new CopyResultWriter(AddInfoMessage, destinationProvider, destinationConnection, tableName,
                nextQueryForm.InvokeSetTransaction, CancellationToken.None);
            var maxRecords = int.MaxValue;
            var rowBlockSize = 10000;
            AddInfoMessage(InfoMessageFactory.Create(InfoMessageSeverity.Verbose, null, "Copying table..."));
            SetStatusbarPanelText("Copying table...");
            SetGui(CommandState.Cancel);
            _errorCount = 0;
            _stopwatch.Start();
            _timer.Start();
            _dataAdapter = new AsyncDataAdapter(Provider, maxRecords, rowBlockSize, resultWriter, EndFillInvoker, WriteEndInvoker);
            _dataAdapterCancellationTokenSource = new CancellationTokenSource();
            _dataAdapter.Start([new AsyncDataAdapterCommand(null, 0, _command, null, null, null)], _dataAdapterCancellationTokenSource.Token);
        }
        else
            AddInfoMessage(InfoMessageFactory.Create(InfoMessageSeverity.Information, null, "Please open a destination connection."));
    }

    private void redoToolStripMenuItem_Click(object? sender, EventArgs e) =>
        //var canRedo = _queryTextBox.RichTextBox.CanRedo;
        //if (canRedo)
        //{
        //    var actionName = _queryTextBox.RichTextBox.RedoActionName;
        //    Trace.WriteLine($"RedoActionName:{actionName}");
        //    _queryTextBox.RichTextBox.Redo();
        //}
        QueryTextBox.Redo();

    private void RefreshTreeNode(TreeNode treeNodeV, IReadOnlyCollection<FilterCriterion> filterCriteria)
    {
        try
        {
            var treeNode = (ITreeNode)treeNodeV.Tag!;
            treeNodeV.Nodes.Clear();

            var startTimestamp = Stopwatch.GetTimestamp();
            var cancellationTokenSource = new CancellationTokenSource();
            var cancellationToken = cancellationTokenSource.Token;
            const string textBoxText = @"Getting tree node children...

Please wait...";
            var cancelableOperationForm = new CancelableOperationForm(this, cancellationTokenSource, TimeSpan.FromSeconds(1), MessageBoxCaption.Value,
                textBoxText, _colorTheme);
            var children = cancelableOperationForm.Execute(new Task<ITreeNode[]>(() =>
                treeNode.GetChildren(filterCriteria, true, cancellationToken).ToArrayAsync(cancellationToken).Result));
            AddNodes(treeNodeV, treeNodeV.Nodes, children, treeNode.Sortable, startTimestamp);
        }
        catch (Exception exception)
        {
            ShowMessage(exception);
        }
    }
}