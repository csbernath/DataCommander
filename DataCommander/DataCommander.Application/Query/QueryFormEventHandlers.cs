using ADODB;
using DataCommander.Api;
using DataCommander.Api.Connection;
using DataCommander.Api.Query;
using DataCommander.Application.ResultWriter;
using Foundation.Core;
using Foundation.Data;
using Foundation.Diagnostics;
using Foundation.Windows.Forms;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.Common;
using System.Data.OleDb;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;

namespace DataCommander.Application.Query;

public sealed partial class QueryForm
{
    private void CloseResultSetTabPage_Click(object? sender, EventArgs e)
    {
        var toolStripMenuItem = (ToolStripMenuItem)sender!;
        var tabPage = (TabPage)toolStripMenuItem.Tag!;
        CloseResultSetTabPage(tabPage);
        toolStripMenuItem.Tag = null;
    }

    private void EditRows_Click(object? sender, EventArgs e) => EditRows(Query);
    private void Timer_Tick(object o, EventArgs e) => Invoke(ShowTimer);

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        using (new CursorManager(Cursors.WaitCursor))
        {
            base.OnFormClosing(e);
            var cancel = SaveTextOnFormClosing();
            if (!cancel)
            {
                cancel = CancelQueryOnFormClosing();
                if (!cancel)
                {
                    cancel = CommitTransactionOnFormClosing();
                    if (!cancel)
                        CloseConnectionOnFormClosing();
                }
            }

            if (cancel)
                e.Cancel = cancel;
        }
    }

    private void MnuText_Click(object? sender, EventArgs e) => SetResultWriterType(ResultWriterType.Text);
    private void MnuDataGrid_Click(object? sender, EventArgs e) => SetResultWriterType(ResultWriterType.DataGrid);
    private void MnuHtml_Click(object? sender, EventArgs e) => SetResultWriterType(ResultWriterType.Html);
    private void MnuRtf_Click(object? sender, EventArgs e) => SetResultWriterType(ResultWriterType.Rtf);
    private void MnuListView_Click(object? sender, EventArgs e) => SetResultWriterType(ResultWriterType.ListView);
    private void MnuExcel_Click(object? sender, EventArgs e) => SetResultWriterType(ResultWriterType.Excel);
    private void MenuResultModeFile_Click(object? sender, EventArgs e) => SetResultWriterType(ResultWriterType.File);

    private void MnuCommandTypeText_Click(object? sender, EventArgs e)
    {
        _mnuCommandTypeText.Checked = true;
        _mnuCommandTypeStoredProcedure.Checked = false;
        _commandType = CommandType.Text;
    }

    private void MnuCommandTypeStoredProcedure_Click(object? sender, EventArgs e)
    {
        _mnuCommandTypeText.Checked = false;
        _mnuCommandTypeStoredProcedure.Checked = true;
        _commandType = CommandType.StoredProcedure;
    }

    private void MenuObjectExplorer_Click(object? sender, EventArgs e)
    {
        var visible = !_tvObjectExplorer.Visible;
        _tvObjectExplorer.Visible = visible;
        _splitterObjectExplorer.Visible = visible;
    }

    private void TvObjectBrowser_BeforeExpand(object? sender, TreeViewCancelEventArgs e)
    {
        var treeNode = e.Node!;

        if (treeNode.Nodes.Count > 0)
        {
            var treeNode2 = (ITreeNode)treeNode.Nodes[0].Tag!;

            if (treeNode2 == null)
            {
                Cursor = Cursors.WaitCursor;

                try
                {
                    try
                    {
                        var startTimestamp = Stopwatch.GetTimestamp();
                        var cancellationTokenSource = new CancellationTokenSource();
                        var cancellationToken = cancellationTokenSource.Token;
                        treeNode2 = (ITreeNode)treeNode.Tag!;
                        var filterCriteria = treeNode2.GetFilterCriteria();                  
                        var textBoxText = $@"Getting tree node children...

Parent node type: {treeNode2.GetType().Name}
Parent node name: {treeNode2.Name}
Please wait...";
                        var cancelableOperationForm = new CancelableOperationForm(this, cancellationTokenSource, TimeSpan.FromSeconds(1),
                            MessageBoxCaption.Value, textBoxText, _colorTheme);
                        var children = cancelableOperationForm.Execute(new Task<ITreeNode[]>(() =>
                            treeNode2.GetChildren(filterCriteria, false, cancellationToken).ToArrayAsync(cancellationToken).Result));
                        treeNode.Nodes.Clear();
                        AddNodes(treeNode, treeNode.Nodes, children, treeNode2.Sortable, startTimestamp);
                    }
                    catch (Exception ex)
                    {
                        ShowMessage(ex);
                    }
                }
                finally
                {
                    Cursor = Cursors.Default;
                }
            }
            else
            {
                var count = treeNode.GetNodeCount(false);
                SetStatusbarPanelText(treeNode.Text + " node has " + count + " children.");
            }
        }
    }

    private void TvObjectBrowser_MouseDown(object? sender, MouseEventArgs e)
    {
        switch (e.Button)
        {
            case MouseButtons.Left:
            case MouseButtons.Right:
                var treeNode = _tvObjectExplorer.GetNodeAt(e.X, e.Y);
                if (treeNode != null)
                {
                    var treeNode2 = (ITreeNode)treeNode.Tag!;

                    if (e.Button != MouseButtons.Left)
                        _tvObjectExplorer.SelectedNode = treeNode;

                    var text = treeNode.Text;
                }

                break;

            default:
                break;
        }
    }

    private void MnuRefresh_Click(object? sender, EventArgs e)
    {
        var treeNodeV = _tvObjectExplorer.SelectedNode;
        if (treeNodeV != null)
        {
            var treeNode = (ITreeNode)treeNodeV.Tag!;
            RefreshTreeNode(treeNodeV, treeNode.GetFilterCriteria());
        }
    }

    private void HandleRefreshObjectExplorerMenuItemClicked(object? sender, EventArgs e)
    {
        try
        {
            var objectExplorer = Provider.CreateObjectExplorer();
            if (objectExplorer != null)
            {
                using (new CursorManager(Cursors.WaitCursor))
                {
                    var startTimestamp = Stopwatch.GetTimestamp();
                    objectExplorer.SetConnectionStringAndCredential(_connectionInfo.ConnectionName, _connectionInfo.ConnectionStringAndCredential);
                    var cancellationTokenSource = new CancellationTokenSource();
                    const string textBoxText = @"Getting children...

Please wait...";
                    var cancelableOperationForm = new CancelableOperationForm(this, cancellationTokenSource, TimeSpan.FromSeconds(1), MessageBoxCaption.Value,
                        textBoxText, _colorTheme);
                    var cancellationToken = cancellationTokenSource.Token;
                    var children = cancelableOperationForm.Execute(
                        new Task<IEnumerable<ITreeNode>>(() =>
                            objectExplorer.GetChildren(Connection!.Connection!, [], true, cancellationToken).ToArrayAsync(cancellationToken).Result));
                    var rootNodes = _tvObjectExplorer.Nodes;
                    rootNodes.Clear();
                    AddNodes(null, _tvObjectExplorer.Nodes, children, objectExplorer.Sortable, startTimestamp);
                }
            }
        }
        catch (Exception exception)
        {
            ShowMessage(exception);
        }
    }

    private void tvObjectExplorer_MouseUp(object? sender, MouseEventArgs e)
    {
        try
        {
            if (e.Button == MouseButtons.Right)
            {
                var treeNodeV = _tvObjectExplorer.SelectedNode;
                if (treeNodeV != null)
                {
                    var treeNode = (ITreeNode)treeNodeV.Tag!;
                    var contextMenu = GetContextMenu(treeNode);

                    if (!treeNode.IsLeaf)
                    {
                        if (contextMenu == null)
                            contextMenu = new ContextMenuStrip(components);

                        if (treeNode.GetFilterableProperties().Count > 0)
                        {
                            var filterCriteria = treeNode.GetFilterCriteria();
                            if (filterCriteria.Count > 0)
                                contextMenu.Items.Add(new ToolStripMenuItem("Remove Filter", null, RemoveFilterClicked));

                            contextMenu.Items.Add(new ToolStripMenuItem("Filter Settings", null, FilterSettingsClicked));
                        }

                        contextMenu.Items.Add(new ToolStripMenuItem("Refresh", null, MnuRefresh_Click));
                    }

                    if (contextMenu != null)
                    {
                        if (_colorTheme != null)
                        {
                            contextMenu.ForeColor = _colorTheme.ForeColor.Value;
                            contextMenu.BackColor = _colorTheme.BackColor.Value;
                        }

                        var contains = components.Components.Cast<IComponent>().Contains(contextMenu);
                        if (!contains)
                        {
                            components.Add(contextMenu);
                            GarbageMonitor.Default.Add("contextMenu", contextMenu);
                        }

                        var pos = new Point(e.X, e.Y);
                        contextMenu.Show(_tvObjectExplorer, pos);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            DataCommanderMessageBox.MessageBox.Show(this, ex.ToString(), MessageBoxCaption.Value, MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void RemoveFilterClicked(object? sender, EventArgs e)
    {
        var selectedNode = _tvObjectExplorer.SelectedNode!;
        RefreshTreeNode(selectedNode, []);
    }

    private void FilterSettingsClicked(object? sender, EventArgs e)
    {
        var selectedNode = _tvObjectExplorer.SelectedNode!;
        var treeNode = (ITreeNode)selectedNode.Tag!;
        var filterableProperties = treeNode.GetFilterableProperties();
        var filterCriteria = treeNode.GetFilterCriteria();

        var form = new FilterSettingsForm(_colorTheme, filterableProperties, filterCriteria);
        var dialogResult = form.ShowDialog();
        if (dialogResult == DialogResult.OK)
            RefreshTreeNode(selectedNode, form.FilterCriteria);
    }

    private void MnuPaste_Click(object? sender, EventArgs e) => QueryTextBox.Paste();

    private void MnuGoTo_Click(object? sender, EventArgs e)
    {
        var control = ActiveControl;
        if (control is not RichTextBox richTextBox)
            richTextBox = QueryTextBox.RichTextBox;

        var charIndex = richTextBox.SelectionStart;
        var currentLineNumber = richTextBox.GetLineFromCharIndex(charIndex) + 1;
        var form = new GotoLineForm();
        var maxLineNumber = richTextBox.Lines.Length;
        form.Init(currentLineNumber, maxLineNumber);

        if (form.ShowDialog(this) == DialogResult.OK)
        {
            var lineNumber = form.LineNumber;
            charIndex = NativeMethods.SendMessage(richTextBox.Handle.ToInt32(), (int)NativeMethods.Message.EditBox.LineIndex, lineNumber - 1, 0);
            richTextBox.SelectionStart = charIndex;
        }
    }

    private void MnuFind_Click(object? sender, EventArgs e)
    {
        try
        {
            if (_findTextForm == null)
                _findTextForm = new FindTextForm();

            var control = ActiveControl!;
            var dataTableViewer = control as DataTableEditor;

            if (dataTableViewer == null)
            {
                control = control.Parent;
                dataTableViewer = control as DataTableEditor;
            }

            if (dataTableViewer != null)
            {
                var dataTable = dataTableViewer.DataTable;
                var name = dataTable.TableName;
                _findTextForm.Text = $"Find (DataTable: {name})";
            }
            else
                _findTextForm.Text = "Find";

            if (_findTextForm.ShowDialog() == DialogResult.OK)
                FindText(_findTextForm.FindText);
        }
        catch (Exception ex)
        {
            ShowMessage(ex);
        }
    }

    private void MnuFindNext_Click(object? sender, EventArgs e)
    {
        if (_findTextForm != null)
        {
            var text = _findTextForm.FindText;
            if (text != null)
                FindText(text);
        }
    }

    private void MnuSave_Click(object? sender, EventArgs e) => Save();

    private void MnuSaveAs_Click(object? sender, EventArgs e) => ShowSaveFileDialog();

    private void MnuGotoQueryEditor_Click(object? sender, EventArgs e) => QueryTextBox.Select();

    private void MnuGotoMessageTabPage_Click(object? sender, EventArgs e) => _tabControl.SelectedTab = _messagesTabPage;

    private void MnuListMembers_Click(object? sender, EventArgs e)
    {
        if (QueryTextBox.KeyboardHandler == null)
        {
            using (new CursorManager(Cursors.WaitCursor))
            {
                var response = GetCompletion();
                if (response.Items != null)
                {
                    var completionForm = new CompletionForm(this);
                    completionForm.Initialize(QueryTextBox, response, _colorTheme);
                    completionForm.ItemSelected += CompletionForm_ItemSelected;
                    completionForm.Show(this);
                    QueryTextBox.RichTextBox.Focus();
                }
            }
        }
    }

    private void CompletionForm_ItemSelected(object? sender, ItemSelectedEventArgs e)
    {
        var textBox = QueryTextBox;

        var intPtr = textBox.RichTextBox.Handle;
        var hWnd = intPtr.ToInt32();
        NativeMethods.SendMessage(hWnd, (int)NativeMethods.Message.Gdi.SetRedraw, 0, 0);

        var objectName = e.ObjectName.QuotedName;

        textBox.RichTextBox.SelectionStart = e.StartIndex;
        textBox.RichTextBox.SelectionLength = e.Length;
        textBox.RichTextBox.SelectedText = objectName;
        textBox.RichTextBox.SelectionStart = e.StartIndex + objectName.Length;

        NativeMethods.SendMessage(hWnd, (int)NativeMethods.Message.Gdi.SetRedraw, 1, 0);
    }

    private void MnuClearCache_Click(object? sender, EventArgs e) => Provider.ClearCompletionCache();

    private async void MnuResultSchema_Click(object? sender, EventArgs e) => await ExecuteReader(CommandBehavior.SchemaOnly, CancellationToken.None);

    private async void MnuKeyInfo_Click(object? sender, EventArgs e) => await ExecuteReader(CommandBehavior.KeyInfo, CancellationToken.None);

    private async void MnuSingleRow_Click(object? sender, EventArgs e)
    {
        await ExecuteQuerySingleRow(CancellationToken.None);
    }

    private void MnuShowShemaTable_Click(object? sender, EventArgs e)
    {
        _mnuShowShemaTable!.Checked = !_mnuShowShemaTable.Checked;
        _showSchemaTable = !_showSchemaTable;
    }

    private void MnuXml_Click(object? sender, EventArgs e)
    {
        try
        {
            _sqlStatement = new SqlParser(Query);
            _command = _sqlStatement.CreateCommand(Provider, Connection, _commandType, _commandTimeout);

            using var dataReader = _command.ExecuteReader();
            while (true)
            {
                var writer = new StringWriter();
                var read = false;

                while (dataReader.Read())
                {
                    if (!read)
                    {
                        read = true;
                    }

                    var fragment = (string)dataReader[0];
                    writer.Write(fragment);
                }

                if (read)
                {
                    var xml = writer.ToString();
                    var xmlDocument = new XmlDocument();
                    var path = Path.GetRandomFileName() + ".xml";

                    try
                    {
                        xmlDocument.LoadXml(xml);
                        xmlDocument.Save(path);
                    }
                    catch
                    {
                        var xmlWriter = new XmlTextWriter(path, Encoding.UTF8);
                        xmlWriter.WriteStartElement("DataCommanderRoot");
                        xmlWriter.WriteRaw(xml);
                        xmlWriter.WriteEndElement();
                        xmlWriter.Close();
                    }

                    var resultSetTabPage = new TabPage("Xml");
                    _resultsTabControl.TabPages.Add(resultSetTabPage);

                    var htmlTextBox = new HtmlTextBox
                    {
                        Dock = DockStyle.Fill
                    };

                    resultSetTabPage.Controls.Add(htmlTextBox);

                    htmlTextBox.Navigate(path);
                    _resultsTabControl.SelectedTab = resultSetTabPage;
                    _tabControl.SelectedTab = _resultsTabPage;
                }

                if (!dataReader.NextResult())
                {
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            ShowMessage(ex);
        }
    }

    private void MnuCreateInsert_Click(object? sender, EventArgs e)
    {
        try
        {
            var sqlReservedWords = SqlReservedWordsRepository.Get();
            var providerKeyWords = Provider.KeyWords;
            var keyWordHashSet = sqlReservedWords.Concat(providerKeyWords)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            _sqlStatement = new SqlParser(Query);
            _command = _sqlStatement.CreateCommand(Provider, Connection, CommandType.Text, _commandTimeout);
            var tableName = _sqlStatement.FindTableName();
            var tableIndex = 0;

            using (var dataReader = _command.ExecuteReader())
            {
                while (true)
                {
                    if (tableIndex > 0)
                    {
                        tableName = $"Table{tableIndex}";
                    }

                    var dataReaderHelper = Provider.CreateDataReaderHelper(dataReader);
                    var schemaTable = dataReader.GetSchemaTable();
                    var stringBuilder = new StringBuilder();

                    if (schemaTable != null)
                    {
                        if (tableName != null)
                            schemaTable.TableName = tableName;
                        else
                            tableName = schemaTable.TableName;

                        _standardOutput.WriteLine(InsertScriptFileWriter.GetCreateTableStatement(schemaTable));
                        var schemaRows = schemaTable.Rows;
                        var columnCount = schemaRows.Count;
                        stringBuilder.AppendFormat("insert into {0}(", tableName);

                        for (var i = 0; i < columnCount; i++)
                        {
                            if (i > 0)
                                stringBuilder.Append(',');

                            var schemaRow = schemaRows[i];
                            var columnName = (string)schemaRow[SchemaTableColumn.ColumnName];

                            if (keyWordHashSet.Contains((columnName.ToUpper())))
                                columnName = new SqlCommandBuilder().QuoteIdentifier(columnName);

                            stringBuilder.Append(columnName);
                        }
                    }

                    stringBuilder.Append(") values(");
                    var insertInto = stringBuilder.ToString();
                    var fieldCount = dataReader.FieldCount;
                    stringBuilder.Length = 0;
                    var statementCount = 0;

                    while (dataReader.Read())
                    {
                        var values = new object[fieldCount];
                        dataReaderHelper.GetValues(values);
                        stringBuilder.Append(insertInto);

                        for (var i = 0; i < fieldCount; i++)
                        {
                            if (i > 0)
                                stringBuilder.Append(',');

                            var s = InsertScriptFileWriter.ToString(values[i]);
                            stringBuilder.Append(s);
                        }

                        stringBuilder.AppendLine(");");
                        ++statementCount;

                        if (statementCount % 100 == 0)
                        {
                            _standardOutput.Write(stringBuilder);
                            stringBuilder.Length = 0;
                        }
                    }

                    if (statementCount % 100 != 0)
                        _standardOutput.Write(stringBuilder);

                    if (!dataReader.NextResult())
                    {
                        break;
                    }

                    tableIndex++;
                }
            }

            _tabControl.SelectedTab = _messagesTabPage;
        }
        catch (Exception ex)
        {
            ShowMessage(ex);
        }
    }

    private void MnuCreateInsertSelect_Click(object? sender, EventArgs e)
    {
        try
        {
            _sqlStatement = new SqlParser(Query);
            _command = _sqlStatement.CreateCommand(Provider, Connection, CommandType.Text, _commandTimeout);
            var tableName = _sqlStatement.FindTableName();

            if (tableName != null)
            {
                using var dataReader = _command.ExecuteReader();
                var dataReaderHelper = Provider.CreateDataReaderHelper(dataReader);
                var schemaTable = dataReader.GetSchemaTable()!;
                var schemaRows = schemaTable.Rows;
                var columnCount = schemaRows.Count;
                var stringBuilder = new StringBuilder();
                stringBuilder.AppendFormat("insert into {0}(", tableName);

                for (var i = 0; i < columnCount; ++i)
                {
                    if (i > 0)
                        stringBuilder.Append(',');

                    var schemaRow = schemaRows[i];
                    var columnName = (string)schemaRow[SchemaTableColumn.ColumnName];
                    stringBuilder.Append(columnName);
                }

                stringBuilder.Append(")\r\nselect\r\n");
                var insertInto = stringBuilder.ToString();
                var fieldCount = dataReader.FieldCount;

                while (dataReader.Read())
                {
                    var values = new object[fieldCount];
                    dataReaderHelper.GetValues(values);
                    stringBuilder = new StringBuilder();
                    stringBuilder.Append(insertInto);

                    for (var i = 0; i < fieldCount; i++)
                    {
                        if (i > 0)
                            stringBuilder.Append(",\r\n");

                        var s = InsertScriptFileWriter.ToString(values[i]);
                        stringBuilder.AppendFormat("    {0} as {1}", s, dataReader.GetName(i));
                    }

                    _standardOutput.WriteLine(stringBuilder);
                }
            }
        }
        catch (Exception ex)
        {
            ShowMessage(ex);
        }
    }

    private void TvObjectBrowser_ItemDrag(object? sender, ItemDragEventArgs e)
    {
        var treeNode = (TreeNode)e.Item!;
        var text = treeNode.Text;
        _tvObjectExplorer.DoDragDrop(text, DragDropEffects.All);
    }

    private async void MnuDuplicateConnection_Click(object? sender, EventArgs e)
    {
        var mainForm = DataCommanderApplication.Instance.MainForm!;
        var index = mainForm.MdiChildren.Length;

        var connection = Provider.CreateConnection(_connectionInfo.ConnectionStringAndCredential);
        //connection.ConnectionName = Connection.ConnectionName;
        var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;
        var cancelableOperationForm = new CancelableOperationForm(this, cancellationTokenSource, TimeSpan.FromSeconds(1), MessageBoxCaption.Value,
            "Opening connection...", _colorTheme);
        var stopwatch = Stopwatch.StartNew();
        cancelableOperationForm.Execute(new Task(() => connection.OpenAsync(cancellationToken).Wait(cancellationToken)));
        var elapsedTicks = stopwatch.ElapsedTicks;

        var database = Connection!.Database;

        if (connection.Database != Connection.Database)
            connection.Connection!.ChangeDatabase(database);

        var queryForm = new QueryForm(_mainForm, _providerInfo, Provider, _connectionInfo, connection, mainForm.StatusBar, _colorTheme);

        if (mainForm.SelectedFont != null)
            queryForm.Font = mainForm.SelectedFont;

        queryForm.MdiParent = mainForm;
        queryForm.WindowState = WindowState;
        queryForm.Show();

        var providerInfo = ProviderInfoRepository.GetProviderInfos().First(i => i.Identifier == _connectionInfo.ProviderIdentifier);
        var connectionStringBuilder = Provider.CreateConnectionStringBuilder();
        await QueryFormStaticMethods.AddConnectionOpenedInfoMessageToQueryForm(queryForm, elapsedTicks, _connectionInfo, providerInfo.Name,
            connectionStringBuilder, connection, cancellationToken);
    }

    private void SQLiteDatabaseToolStripMenuItem_Click(object? sender, EventArgs e) => SetResultWriterType(ResultWriterType.SqLite);

    private void CreateSqlCeDatabaseToolStripMenuItem_Click(object? sender, EventArgs e)
    {
        var sqlStatement = new SqlParser(Query);
        _command = sqlStatement.CreateCommand(Provider, Connection, _commandType, _commandTimeout);
        var maxRecords = int.MaxValue;
        var tableName = sqlStatement.FindTableName();
        var sqlCeResultWriter = new SqlCeResultWriter(_textBoxWriter, tableName);
        var asyncDataAdapter = new AsyncDataAdapter(Provider, maxRecords, _rowBlockSize, sqlCeResultWriter, EndFillInvoker, WriteEndInvoker);
        var cancellationTokenSource = new CancellationTokenSource();
        asyncDataAdapter.Start([new AsyncDataAdapterCommand(null, 0, _command, null, null, null)], cancellationTokenSource.Token);
    }

    private void BeginTransactionToolStripMenuItem_Click(object? sender, EventArgs e)
    {
        if (_transaction == null)
        {
            var transaction = Connection!.Connection!.BeginTransaction();
            SetTransaction(transaction);
        }
    }

    private void CommitTransactionToolStripMenuItem_Click(object? sender, EventArgs e)
    {
        if (_transaction != null)
        {
            _transaction.Commit();
            _transaction.Dispose();
            _transaction = null;

            AddInfoMessage(InfoMessageFactory.Create(InfoMessageSeverity.Information, null, "Transaction commited successfully."));

            _tabControl.SelectedTab = _messagesTabPage;
            _beginTransactionToolStripMenuItem.Enabled = true;
            _commitTransactionToolStripMenuItem.Enabled = false;
            _rollbackTransactionToolStripMenuItem.Enabled = false;
        }
    }

    private void RollbackTransactionToolStripMenuItem_Click(object? sender, EventArgs e)
    {
        if (_transaction != null)
        {
            try
            {
                _transaction.Rollback();
                _transaction.Dispose();
                AddInfoMessage(InfoMessageFactory.Create(InfoMessageSeverity.Information, null, "Transaction rolled back successfully."));
            }
            catch (Exception ex)
            {
                var message = $"Rollback failed. Exception:\r\n{ex.ToLogString()}";
                AddInfoMessage(InfoMessageFactory.Create(InfoMessageSeverity.Error, null, message));
            }

            _transaction = null;
            _tabControl.SelectedTab = _messagesTabPage;
            _beginTransactionToolStripMenuItem.Enabled = true;
            _commitTransactionToolStripMenuItem.Enabled = false;
            _rollbackTransactionToolStripMenuItem.Enabled = false;
        }
    }

    private void InsertScriptFileToolStripMenuItem_Click(object? sender, EventArgs e) => SetResultWriterType(ResultWriterType.InsertScriptFile);

    private void DataTableTabControl_MouseUp(object? sender, MouseEventArgs e)
    {
        if (sender != null && e.Button == MouseButtons.Middle)
        {
            var tabControl = (TabControl)sender;
            var hitTestInfo = new Tchittestinfo(e.X, e.Y);
            var index = SendMessage(tabControl.Handle, TcmHittest, IntPtr.Zero, ref hitTestInfo);
            if (index >= 0)
            {
                tabControl.TabPages.RemoveAt(index);

                if (tabControl.TabPages.Count == 0)
                {
                    var tabPage = (TabPage)tabControl.Parent!;
                    tabControl = (TabControl)tabPage.Parent!;
                    tabControl.TabPages.Remove(tabPage);
                }
            }
        }
    }

    private void Connection_InfoMessage(IReadOnlyCollection<InfoMessage> messages) => AddInfoMessages(messages);

    private void sbPanelTableStyle_MouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right)
        {
            var contextMenu = new ContextMenuStrip(components);
            var values = Enum.GetValues<ResultWriterType>();

            for (var i = 0; i < values.Length; i++)
            {
                var tableStyle = values[i];
                var item = new ToolStripMenuItem
                {
                    Text = tableStyle.ToString(),
                    Tag = tableStyle
                };
                item.Click += TableStyleMenuItem_Click;
                contextMenu.Items.Add(item);
            }

            var bounds = _sbPanelTableStyle.Bounds;
            var location = e.Location;
            contextMenu.Show(_statusBar, bounds.X + location.X, bounds.Y + location.Y);
        }
    }

    private async void bToolStripMenuItem_Click(object? sender, EventArgs e)
    {
        await ExecuteQuerySingleRow(CancellationToken.None);
    }

    private void textBox_SelectionChanged(object? sender, EventArgs e)
    {
        var richTextBox = (RichTextBox)sender!;
        var charIndex = richTextBox.SelectionStart;
        var line = richTextBox.GetLineFromCharIndex(charIndex) + 1;
        var lineIndex = QueryTextBox.GetLineIndex(richTextBox, -1);
        var col = charIndex - lineIndex + 1;
        _sbPanelCaretPosition!.Text = "Ln " + line + " Col " + col;
    }

    private void MnuDescribeParameters_Click(object? sender, EventArgs e)
    {
        try
        {
            Cursor = Cursors.WaitCursor;

            if (Connection!.Connection is OleDbConnection oleDbConnection && string.IsNullOrEmpty(Query))
            {
                var dataSet = new DataSet();
                AddTable(oleDbConnection, dataSet, OleDbSchemaGuid.Provider_Types, "Provider Types");
                AddTable(oleDbConnection, dataSet, OleDbSchemaGuid.DbInfoLiterals, "DbInfoLiterals");

                var adoDbConnection = new ConnectionClass();
                adoDbConnection.Open(_connectionInfo.ConnectionStringAndCredential.ConnectionString, null, null, 0);
                var rs = adoDbConnection.OpenSchema(SchemaEnum.adSchemaDBInfoKeywords, Type.Missing, Type.Missing);
                var dataTable = OleDbHelper.Convert(rs);
                adoDbConnection.Close();
                dataSet.Tables.Add(dataTable);

                AddTable(oleDbConnection, dataSet, OleDbSchemaGuid.Sql_Languages, "Sql Languages");
                ShowDataSet(dataSet);
            }
            else
            {
                _sqlStatement = new SqlParser(Query);
                _command = _sqlStatement.CreateCommand(Provider, Connection, _commandType, _commandTimeout);

                if (_command != null)
                {
                    AddInfoMessage(InfoMessageFactory.Create(InfoMessageSeverity.Information, null, _command.ToLogString()));
                    var dataTable = Provider.GetParameterTable(_command.Parameters);

                    if (dataTable != null)
                    {
                        dataTable.TableName = "Parameters";

                        foreach (DataRow row in dataTable.Rows)
                        {
                            var value = row["Value"];
                            var type = value.GetType();
                            var typeCode = Type.GetTypeCode(type);

                            switch (typeCode)
                            {
                                case TypeCode.DateTime:
                                    var dateTime = (DateTime)value;
                                    var ticks = dateTime.Ticks;

                                    if (ticks % StopwatchConstants.TicksPerDay == 0)
                                        row["Value"] = dateTime.ToString("yyyy-MM-dd");
                                    else
                                        row["Value"] = dateTime.ToString("yyyy-MM-dd HH:mm:ss.fff");

                                    break;
                            }
                        }

                        var dataSet = new DataSet();
                        dataSet.Tables.Add(dataTable);
                        ShowDataSet(dataSet);
                    }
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

    private void MnuCloseTabPage_Click(object? sender, EventArgs e)
    {
        var tabPage = _tabControl.SelectedTab;

        if (tabPage != null && tabPage != _messagesTabPage && tabPage != _resultsTabPage)
            CloseResultSetTabPage(tabPage);
    }

    private void MnuCloseAllTabPages_Click(object? sender, EventArgs e)
    {
        CloseResultSetTabPages();

        _tabControl.SelectedTab = _messagesTabPage;
        _messagesTextBox.Clear();
        SetStatusbarPanelText(null, null);

        if (_dataAdapter == null)
        {
            _sbPanelRows.Text = null;
            _sbPanelTimer.Text = null;
        }

        Invoke(() => FocusControl(QueryTextBox));
    }

    private void MnuCancel_Click(object? sender, EventArgs e) => CancelCommandQuery();

    private void TvObjectBrowser_DoubleClick(object? sender, EventArgs e)
    {
        try
        {
            var selectedNode = _tvObjectExplorer.SelectedNode;
            if (selectedNode != null)
            {
                var treeNode = (ITreeNode)selectedNode.Tag!;
                var cancellationTokenSource = new CancellationTokenSource();
                const string textBoxText = @"Getting query...

Please wait...";
                var cancelableOperationForm = new CancelableOperationForm(this, cancellationTokenSource,
                    TimeSpan.FromSeconds(1), MessageBoxCaption.Value,
                    textBoxText, _colorTheme);
                var cancellationToken = cancellationTokenSource.Token;
                var query = cancelableOperationForm.Execute(new Task<string?>(() =>
                    treeNode.GetQuery(cancellationToken).Result));
                if (query != null)
                {
                    var text0 = QueryTextBox.Text;
                    string? append = null;
                    var selectionStart = QueryTextBox.RichTextBox.TextLength;

                    if (!string.IsNullOrEmpty(text0))
                    {
                        append = Environment.NewLine + Environment.NewLine;
                        selectionStart += 2;
                    }

                    append += query;

                    QueryTextBox.RichTextBox.AppendText(append);
                    QueryTextBox.RichTextBox.SelectionStart = selectionStart;
                    QueryTextBox.RichTextBox.SelectionLength = query.Length;

                    QueryTextBox.Focus();
                }
            }
        }
        catch (Exception exception)
        {
            var caption = MessageBoxCaption.Value;
            var text = $@"Operation failed.

{exception.Message}";
            DataCommanderMessageBox.MessageBox.Show(this, text, caption, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void TableStyleMenuItem_Click(object? sender, EventArgs e)
    {
        var item = (ToolStripMenuItem)sender!;
        var tableStyle = (ResultWriterType)item.Tag!;
        SetResultWriterType(tableStyle);
    }

    private void ToolStripSplitButton1_ButtonClick(object? sender, EventArgs e) => ExecuteQuery();
    private void AToolStripMenuItem_Click(object? sender, EventArgs e) => ExecuteQuery();
    private void CancelExecutingQueryButton_Click(object? sender, EventArgs e) => CancelCommandQuery();
    private void ToolStripMenuItem1_Click(object? sender, EventArgs e) => ExecuteQuery();
    private void EditRowsToolStripMenuItem_Click(object? sender, EventArgs e) => EditRows(Query);

    private void ParseToolStripMenuItem_Click(object? sender, EventArgs e)
    {
        var executor = Connection!.Connection!.CreateCommandExecutor();
        var on = false;
        try
        {
            executor.ExecuteNonQuery(new CreateCommandRequest("SET PARSEONLY ON"));
            on = true;
            var query = Query;
            bool succeeded;

            try
            {
                executor.ExecuteNonQuery(new CreateCommandRequest(query));
                succeeded = _infoMessages.IsEmpty;
            }
            catch (Exception exception)
            {
                succeeded = false;
                var infoMessages = Provider.ToInfoMessages(exception);
                AddInfoMessages(infoMessages);
            }

            if (succeeded)
                AddInfoMessage(InfoMessageFactory.Create(InfoMessageSeverity.Information, null, "Command(s) completed successfully."));
        }
        catch (Exception exception)
        {
            var infoMessages = Provider.ToInfoMessages(exception);
            AddInfoMessages(infoMessages);
        }

        if (on)
            executor.ExecuteNonQuery(new CreateCommandRequest("SET PARSEONLY OFF"));
    }

    private void createCCommandQueryToolStripMenuItem_Click(object? sender, EventArgs e)
    {
        const string text = @"/* Query Configuration
{
  ""Using"": ""using Foundation.Assertions;
using Foundation.Collections.ReadOnly;
using Foundation.Data;
using Foundation.Data.SqlClient;"",
  ""Namespace"": ""Company.Product.CommandOrQueryName"",
  ""Name"": ""CommandOrQueryName"",
  ""Results"": [
    ""Result1Item(s)"",
    ""Result2Item(s)"",
  ]
}
*/
declare @int int = 0
declare @date date = getdate()
-- CommandText
select
    @int as [Int],
    @date as [Date]
	
select
    @int as [Int],
    @date as [Date]";

        AppendQueryText(text);
    }

    private void UndoToolStripMenuItem_Click(object? sender, EventArgs e) =>
        //var canUndo = _queryTextBox.RichTextBox.CanUndo;
        //if (canUndo)
        //{
        //    var actionName = _queryTextBox.RichTextBox.UndoActionName;
        //    Trace.WriteLine($"UndoActionName:{actionName}");
        //    _queryTextBox.RichTextBox.Undo();
        //    _queryTextBox.RichTextBox.ClearUndo();
        //}

        QueryTextBox.Undo();
}