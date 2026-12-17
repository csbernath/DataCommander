using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;
using DataCommander.Application.Connection;
using DataCommander.Application.Query;
using DataCommander.Api;
using DataCommander.Api.Connection;
using DataCommander.Api.FieldReaders;
using DataCommander.Api.ResultWriter;
using Foundation.Core;
using Foundation.Data;
using Foundation.Data.SqlClient;
using Foundation.Diagnostics;
using Foundation.Linq;
using Foundation.Windows.Forms;
using OfficeOpenXml;

namespace DataCommander.Application.ResultWriter;

internal class DataTableEditor : UserControl
{
    private readonly IQueryForm _queryForm;
    private readonly DbCommandBuilder _commandBuilder;
    private DoubleBufferedDataGridView? _dataGrid;
    private string? _tableName;
    private GetTableSchemaResult _tableSchema;
    private DataTable _dataTable;
    private int _columnIndex;
    private string _columnName;
    private object _cellValue;
    private StringBuilder? _statementStringBuilder;

    /// <summary> 
    /// Required designer variable.
    /// </summary>
    private readonly Container _components = new();

    public DataTableEditor(IQueryForm queryForm, DbCommandBuilder commandBuilder, ColorTheme? colorTheme)
    {
        _queryForm = queryForm;
        _commandBuilder = commandBuilder;

        // This call is required by the Windows.Forms Form Designer.
        InitializeComponent();

        _dataGrid!.Font = new Font("Microsoft Sans Serif", 8);

        // TODO: Add any initialization after the InitForm call
        GarbageMonitor.Default.Add("DataTableEditor", this);

        if (colorTheme != null)
            colorTheme.Apply(_dataGrid);
    }

    public DataGridView DataGrid => _dataGrid!;

    public DataTable DataTable
    {
        get => _dataTable;

        set
        {
            _dataTable = value;

            if (_dataTable != null)
            {
                if (!_dataGrid!.ReadOnly)
                {
                    _dataTable.RowDeleting += HandleDataRowDeleting;
                    _dataTable.RowChanging += HandleDataRowChanging;
                    _dataGrid.DataError += HandleDataGridDataError;
                }

                _dataGrid.CellFormatting += HandleDataGridCellFormatting;

                var graphics = CreateGraphics();
                var font = _dataGrid.Font;

                foreach (DataColumn dataColumn in _dataTable.Columns)
                {
                    var textBoxColumn = new DataGridViewTextBoxColumn
                    {
                        DataPropertyName = dataColumn.ColumnName
                    };

                    string? columnName;
                    if (dataColumn.ExtendedProperties.ContainsKey("ColumnName"))
                    {
                        columnName = (string?)dataColumn.ExtendedProperties["ColumnName"];
                        if (string.IsNullOrEmpty(columnName))
                        {
                            columnName = "(no column name)";
                        }
                    }
                    else
                    {
                        columnName = dataColumn.ColumnName;
                    }

                    textBoxColumn.HeaderText = columnName;
                    var maxWidth = graphics.MeasureString(columnName, font).Width + 6;

                    var type = dataColumn.ExtendedProperties["DataType"] as Type ?? dataColumn.DataType;
                    var typeCode = Type.GetTypeCode(type);

                    switch (typeCode)
                    {
                        case TypeCode.Byte:
                        case TypeCode.SByte:
                        case TypeCode.Int16:
                        case TypeCode.Int32:
                        case TypeCode.Int64:
                        case TypeCode.UInt16:
                        case TypeCode.UInt32:
                        case TypeCode.UInt64:
                        case TypeCode.Decimal:
                        case TypeCode.Single:
                        case TypeCode.Double:
                            textBoxColumn.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                            break;
                        case TypeCode.DateTime:
                            textBoxColumn.DefaultCellStyle.Format = "yyyy.MM.dd HH:mm:ss.fff";
                            break;
                    }

                    if (true)
                    {
                        var rowIndex = 0;

                        foreach (DataRow dataRow in _dataTable.Rows)
                        {
                            var s = dataRow[dataColumn].ToString()!;
                            var length = s.Length;

                            if (length <= 256)
                            {
                                var width = graphics.MeasureString(s, font).Width + 16;
                                if (width > maxWidth)
                                    maxWidth = width;
                            }

                            if (rowIndex == 999)
                                break;

                            rowIndex++;
                        }

                        if (maxWidth > 250)
                            maxWidth = 250;
                    }

                    textBoxColumn.Width = (int)Math.Ceiling(maxWidth) + 5;
                    _dataGrid.Columns.Add(textBoxColumn);
                }

                _dataGrid.DataSource = value;
                _dataGrid.Visible = false;
                _dataGrid.Width = 2000;
                _dataGrid.Visible = true;
            }
            else
            {
                _dataGrid!.DataSource = null;
                _dataGrid.Rows.Clear();
                _dataGrid.Columns.Clear();
                _dataGrid.Dispose();
            }
        }
    }

    public bool ReadOnly
    {
        get => _dataGrid!.ReadOnly;

        set
        {
            _dataGrid!.ReadOnly = value;
            _dataGrid.AllowUserToAddRows = !value;
            _dataGrid.AllowUserToDeleteRows = !value;
        }
    }

    public string? TableName
    {
        set => _tableName = value;
    }

    public GetTableSchemaResult TableSchema
    {
        set
        {
            _tableSchema = value;

            if (_tableSchema != null)
            {
                var uniqueIndexColumns = UniqueIndexColumns.ToArray();
                string message;

                if (uniqueIndexColumns.Length > 0)
                    message = "The table has a primary key/unique index. Columns: " +
                              uniqueIndexColumns.Select(r => r.ColumnName).Aggregate((n1, n2) => $"{n1},{n2}");
                else
                    message = "WARNING: The table has no primary key/unique index.";

                var queryForm = (QueryForm)DataCommanderApplication.Instance.MainForm!.ActiveMdiChild!;
                queryForm.AddInfoMessage(InfoMessageFactory.Create(InfoMessageSeverity.Information, null, message));
            }
        }
    }

    private IEnumerable<Column> UniqueIndexColumns =>
        _tableSchema.UniqueIndexColumns.Select(i =>
        {
            var column = _tableSchema.Columns.First(j => j.ColumnId == i.ColumnId);
            return column;
        });

    /// <summary> 
    /// Clean up any resources being used.
    /// </summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_components != null)
                _components.Dispose();

            if (_dataGrid != null)
            {
                _dataGrid.Dispose();
                _dataGrid = null;
            }
        }

        base.Dispose(disposing);
    }

    /// <summary> 
    /// Required method for Designer support - do not modify 
    /// the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        var dataGridViewCellStyle1 = new DataGridViewCellStyle();
        _dataGrid = new DoubleBufferedDataGridView();
        GarbageMonitor.Default.Add("dataGrid", "DoubleBufferedDataGridView", 0, _dataGrid);
        _dataGrid.PublicDoubleBuffered = true;
        _dataGrid.AllowUserToOrderColumns = true;
        ((ISupportInitialize)(_dataGrid)).BeginInit();
        SuspendLayout();
        // 
        // dataGrid
        // 
        _dataGrid.Dock = DockStyle.Fill;
        _dataGrid.Location = new Point(0, 0);
        _dataGrid.Name = "_dataGrid";
        dataGridViewCellStyle1.NullValue = "NULL";
        _dataGrid.RowsDefaultCellStyle = dataGridViewCellStyle1;
        _dataGrid.Size = new Size(424, 208);
        _dataGrid.TabIndex = 0;
        _dataGrid.MouseDown += new MouseEventHandler(HandleDataGridMouseDown);
        // 
        // DataTableViewer
        // 
        Controls.Add(_dataGrid);
        Name = "DataTableViewer";
        Size = new Size(424, 208);
        ((ISupportInitialize)(_dataGrid)).EndInit();
        ResumeLayout(false);

    }

    private void HandleDataGridDataError(object? sender, DataGridViewDataErrorEventArgs e)
    {
        DataCommanderMessageBox.MessageBox.Show(this, e.Exception!.ToString(), MessageBoxCaption.Value, MessageBoxButtons.OK,
            MessageBoxIcon.Error);
        e.ThrowException = false;
        e.Cancel = true;
    }

    private static string ToString(DataColumn column, object value)
    {
        string? valueString;

        if (value == DBNull.Value)
            valueString = "null";
        else
        {
            var type = (Type?)column.ExtendedProperties["DataType"];

            if (type == null)
                type = column.DataType;

            var typeCode = Type.GetTypeCode(type);

            switch (typeCode)
            {
                case TypeCode.Boolean:
                    var boolValue = (bool)Convert.ChangeType(value, typeof(bool));
                    valueString = boolValue ? "1" : "0";
                    break;

                case TypeCode.DateTime:
                    valueString = (string)value;
                    var succeeded = DateTimeField.TryParse(valueString, out var dateTime);

                    if (succeeded)
                        valueString = dateTime.ToSqlConstant();

                    break;

                case TypeCode.String:
                    var stringValue = (string)value;
                    valueString = stringValue.ToNullableNVarChar();
                    break;

                default:
                    valueString = type == typeof(Guid)
                        ? $"'{value}'"
                        : value.ToString();
                    break;
            }
        }

        return valueString;
    }

    private string GetWhere(DataRow row)
    {
        var columns = _tableSchema.Columns;
        var stringBuilder = new StringBuilder();
        var first = true;
        var uniqueIndexColumns = UniqueIndexColumns.ToArray();
        if (uniqueIndexColumns.Length == 0)
            uniqueIndexColumns = columns.ToArray();

        foreach (var uniqueIndexColumn in uniqueIndexColumns)
        {
            var columnName = uniqueIndexColumn.ColumnName;

            if (first)
            {
                first = false;
                stringBuilder.Append("where ");
            }
            else
                stringBuilder.Append(" and ");

            var contains = row.Table.Columns.Contains(columnName);
            if (contains)
            {
                var dataColumn = _dataTable.Columns[columnName]!;
                var value = row[dataColumn, DataRowVersion.Current];
                var valueString = ToString(dataColumn, value);
                var operatorString = value == DBNull.Value ? "is" : "=";
                var quotedColumnName = _commandBuilder.QuoteIdentifier(columnName);
                stringBuilder.AppendFormat("{0} {1} {2}", quotedColumnName, operatorString, valueString);
            }
            else
                stringBuilder.Append($"/* the column {columnName} is part of the primary key but it is missing from the query. */");
        }

        return stringBuilder.ToString();
    }

    private void HandleDataRowAddAction(DataRow dataRow)
    {
        var stringBuilder = new StringBuilder();
        stringBuilder.AppendLine();
        var valid = true;

        foreach (var column in _tableSchema.Columns)
        {
            var columnName = column.ColumnName;
            var hasDefault = column.DefaultObjectId != 0;
            var isNullable = column.IsNullable == true;
            var isComputed = column.IsComputed;
            var value = dataRow[columnName];

            if (value == DBNull.Value && !isNullable && !hasDefault && !isComputed)
            {
                valid = false;
                stringBuilder.AppendFormat("Column '{0}' is not nullable, has not default, is not computed.\r\n", columnName);
            }
        }

        if (valid)
        {
            stringBuilder = new StringBuilder();
            stringBuilder.AppendFormat("\r\ninsert into {0}(", _tableName);
            var first = true;
            foreach (var column in _tableSchema.Columns)
            {
                if (!column.IsComputed)
                {
                    if (first)
                        first = false;
                    else
                        stringBuilder.Append(',');

                    stringBuilder.Append(column.ColumnName);
                }
            }

            stringBuilder.Append(") values(");
            first = true;

            var sequence = new Sequence();
            foreach (var column in _tableSchema.Columns)
            {
                var columnIndex = sequence.Next();
                if (!column.IsComputed)
                {
                    var hasDeafult = column.DefaultObjectId != 0;

                    if (first)
                        first = false;
                    else
                        stringBuilder.Append(',');

                    var value = dataRow[columnIndex];
                    string valueString;

                    if (value == DBNull.Value && hasDeafult)
                        valueString = "default";
                    else
                    {
                        var dataColumn = _dataTable.Columns[columnIndex];
                        valueString = ToString(dataColumn, value);
                    }

                    stringBuilder.Append(valueString);
                }
            }

            stringBuilder.Append(')');
        }

        var queryForm = (QueryForm)DataCommanderApplication.Instance.MainForm!.ActiveMdiChild!;
        queryForm.AppendQueryText(stringBuilder.ToString());
    }

    private void HandleDataRowChangeAction(DataRow dataRow)
    {
        var stringBuilder = new StringBuilder();
        stringBuilder.Append($"\r\nupdate {_tableName}");
        var first = true;
        var changed = false;

        foreach (DataColumn column in dataRow.Table.Columns)
        {
            var currentValue = dataRow[column, DataRowVersion.Current];
            var proposedValue = dataRow[column, DataRowVersion.Proposed];
            bool equals;

            if (currentValue is IComparable comparable)
            {
                if (proposedValue == DBNull.Value)
                    equals = currentValue == DBNull.Value;
                else
                {
                    var currentType = currentValue.GetType();
                    int c;

                    try
                    {
                        c = comparable.CompareTo(proposedValue);
                    }
                    catch
                    {
                        var convertedValue = Convert.ChangeType(proposedValue, currentType);
                        c = comparable.CompareTo(convertedValue);
                    }

                    equals = c == 0;
                }
            }
            else
                equals = Equals(currentValue, proposedValue);

            if (!equals)
            {
                changed = true;

                if (first)
                {
                    first = false;
                    stringBuilder.Append("\r\nset ");
                }
                else
                    stringBuilder.Append(", ");

                var valueString = ToString(column, proposedValue);
                var quotedColumnName = _commandBuilder.QuoteIdentifier(column.ColumnName);
                stringBuilder.Append($"{quotedColumnName} = {valueString}");
            }
        }

        if (changed)
        {
            var where = GetWhere(dataRow);
            stringBuilder.AppendLine();
            stringBuilder.Append(where);
            var queryForm = (QueryForm)DataCommanderApplication.Instance.MainForm!.ActiveMdiChild!;
            var text = stringBuilder.ToString();
            queryForm.AppendQueryText(text);
        }
    }

    private void HandleDataRowChanging(object? sender, DataRowChangeEventArgs e)
    {
        switch (e.Action)
        {
            case DataRowAction.Add:
                HandleDataRowAddAction(e.Row);
                break;

            case DataRowAction.Change:
                HandleDataRowChangeAction(e.Row);
                break;
        }
    }

    private void HandleDataRowDeleting(object? sender, DataRowChangeEventArgs e)
    {
        if (_statementStringBuilder == null)
            _statementStringBuilder = new StringBuilder();

        _statementStringBuilder.AppendFormat("\r\ndelete from {0}", _tableName);
        var where = GetWhere(e.Row);
        _statementStringBuilder.AppendLine();
        _statementStringBuilder.Append(where);

        if (_dataGrid!.SelectedRows.Count == 1)
        {
            var queryForm = (QueryForm)DataCommanderApplication.Instance.MainForm!.ActiveMdiChild!;
            var text = _statementStringBuilder.ToString();
            _statementStringBuilder = null;
            queryForm.AppendQueryText(text);
        }
    }

    private void CopyColumnNames_Click(object? sender, EventArgs e)
    {
        var columnNames =
            (from c in _dataGrid!.Columns.Cast<DataGridViewColumn>()
                where c.Visible
                orderby c.DisplayIndex
                select c.DataPropertyName);
        var s = string.Join(",", columnNames);
        Clipboard.SetDataObject(s, true, 5, 200);
    }

    private void CopyColumnName_Click(object? sender, EventArgs e) => Clipboard.SetDataObject(_columnName, true, 5, 200);

    private int[] GetColumnIndexes() =>
        (from c in _dataGrid!.Columns.Cast<DataGridViewColumn>()
            where c.Visible
            orderby c.DisplayIndex
            select c.Index).ToArray();

    private void HandleSaveResultAsClicked(object? sender, EventArgs e)
    {
        var saveFileDialog = new SaveFileDialog
        {
            Title = "Save Result",
            Filter =
                "HTML (*.htm)|*.htm|Markdown (*.md)|*.md|Fixed Width Columns (*.txt)|*.txt|Tab Separated Values (*.tsv)|*.tsv|XML Spreadsheet 2007(*.xlsx)|*.xlsx",
            FilterIndex = 6,
            AddExtension = true,
            OverwritePrompt = true
        };

        if (saveFileDialog.ShowDialog() == DialogResult.OK)
        {
            Cursor = Cursors.WaitCursor;

            var path = saveFileDialog.FileName;

            _queryForm.SetStatusbarPanelText("Saving Result...");

            Task.Factory.StartNew(() =>
            {
                var stopwatch = Stopwatch.StartNew();

                try
                {
                    switch (saveFileDialog.FilterIndex)
                    {
                        //case 1:
                        //    var columnIndexes = GetColumnIndexes();
                        //    using (var streamWriter = new StreamWriter(path, false, Encoding.UTF8))
                        //        HtmlFormatter.Write(_dataTable.DefaultView, columnIndexes, streamWriter);
                        //    break;

                        case 2:
                            using (var streamWriter = new StreamWriter(path, false, Encoding.UTF8))
                            {
                                var markdownWriter = new MarkdownWriter(streamWriter);
                                Write(_dataTable.DefaultView, markdownWriter);
                            }
                            break;
                        
                        case 3:
                            using (var streamWriter = new StreamWriter(path, false, Encoding.UTF8))
                                streamWriter.Write(_dataTable.DefaultView.ToStringTableString());
                            break;

                        case 4:
                            using (var streamWriter = new StreamWriter(path, false, Encoding.UTF8))
                                Writer.Write(_dataTable.DefaultView, '\t', "\r\n", streamWriter);
                            break;

                        case 5: // XML Spreadsheet 2007(*.xlsx)
                            SaveResultAsExcel(path);
                            break;

                        default:
                            throw new ArgumentException();
                    }

                    stopwatch.Stop();
                    _queryForm.SetStatusbarPanelText($"Table saved successfully in {StopwatchTimeSpanFormat.Format(stopwatch.ElapsedTicks, 3)} seconds.");
                }
                catch (Exception ex)
                {
                    DataCommanderMessageBox.MessageBox.Show(this, ex.ToString(), MessageBoxCaption.Value, MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
                finally
                {
                    Cursor = Cursors.Default;
                }
            });
        }
    }

    private void SaveResultAsExcel(string path)
    {
        var fileInfo = new FileInfo(path);
        using (var excelPackage = new ExcelPackage(fileInfo))
        {
            var worksheet = excelPackage.Workbook.Worksheets.Add($"Worksheet {LocalTime.Default.Now:yyyy-MM-dd HHmmss}");
            worksheet.View.FreezePanes(2, 1);

            var dataView = _dataTable.DefaultView;
            var rowCount = dataView.Count;
            var columnCount = _dataTable.Columns.Count;

            for (var columnIndex = 0; columnIndex < columnCount; columnIndex++)
            {
                var cell = worksheet.Cells[1, columnIndex + 1];
                cell.Value = _dataTable.Columns[columnIndex].ColumnName;
                cell.Style.Font.Bold = true;
                // cell.Style.Border.Bottom.Style = ExcelBorderStyle.Medium;
            }

            for (var rowIndex = 0; rowIndex < rowCount; rowIndex++)
            {
                var dataRow = dataView[rowIndex];
                for (var columnIndex = 0; columnIndex < columnCount; columnIndex++)
                {
                    var value = dataRow[columnIndex];
                    var cell = worksheet.Cells[rowIndex + 2, columnIndex + 1];
                    cell.Value = value;

                    var type = value.GetType();
                    var typeCode = Type.GetTypeCode(type);
                    switch (typeCode)
                    {
                        case TypeCode.DateTime:
                            cell.Style.Numberformat.Format = "mm-dd-yy";
                            break;

                        default:
                            break;
                    }
                }
            }

            excelPackage.Save();
        }
    }

    private static void Write(DataView dataView, MarkdownWriter markdownWriter)
    {
        var columnNames = dataView.Table!.Columns.Cast<DataColumn>().Select(column => column.ColumnName).ToArray()!;
        var columnCount = dataView.Table.Columns.Count;
        markdownWriter.BeginTable(columnNames);
        for (var rowIndex = 0; rowIndex < dataView.Count; ++rowIndex)
        {
            var row = dataView[rowIndex];
            var values = new string?[columnCount];
            for (var columnIndex = 0; columnIndex < columnCount; ++columnIndex)
            {
                var dataType = dataView.Table.Columns[columnIndex].DataType;
                string value;
                if (dataType == typeof(bool))
                {
                    var boolValue = (bool)row[columnIndex];
                    value = boolValue.ToSqlConstant();
                }
                else
                {
                    value = row[columnIndex].ToString();
                }

                values[columnIndex] = value;
            }

            markdownWriter.WriteRow(values);
        }
    }

    private void CopyTable_Click(object? sender, EventArgs e)
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            var dataObject = new MyDataObject(_dataTable.DefaultView, GetColumnIndexes());
            Clipboard.SetDataObject(dataObject);
            _queryForm.SetStatusbarPanelText("Data copied to clipboard. Data is available in 3 formats: HTML, TAB separated text, FIXED width text.");
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void EditDataViewProperties_Click(object? sender, EventArgs e)
    {
        var dataView = _dataTable.DefaultView;
        var properties = new DataViewProperties(dataView.RowFilter, dataView.Sort);
        var form = new DataViewPropertiesForm(properties);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            dataView.RowFilter = properties.RowFilter;
            dataView.Sort = properties.Sort;
            _queryForm.SetStatusbarPanelText($"RowFilter = \"{properties.RowFilter}\" applied. dataView.Count: {dataView.Count}");
        }
    }

    private void SaveBinaryField_Click(object? sender, EventArgs e)
    {
        var saveFileDialog = new SaveFileDialog
        {
            Title = "Save Binary Field",
            Filter = "Binary Files (*.bin)|*.bin",
            AddExtension = true,
            OverwritePrompt = true,
            DefaultExt = "bin",
            FileName = _columnName
        };

        if (saveFileDialog.ShowDialog() == DialogResult.OK)
        {
            var binaryField = (BinaryField)_cellValue;
            var path = saveFileDialog.FileName;

            using var fileStream = File.Create(path);
            var bytes = binaryField.Value;
            fileStream.Write(bytes, 0, bytes.Length);
        }
    }

    private void HandleOpenAsExcelFileClicked(object? sender, EventArgs e)
    {
        var binaryField = (BinaryField)_cellValue;
        var path = Path.Combine(Path.GetTempPath(), Path.GetTempFileName() + ".zip");
        File.WriteAllBytes(path, binaryField.Value);
        var processStartInfo = new ProcessStartInfo
        {
            FileName = path,
            UseShellExecute = true
        };
        Process.Start(processStartInfo);
    }

    private void HandleSaveStreamFieldClicked(object? sender, EventArgs e)
    {
        var saveFileDialog = new SaveFileDialog
        {
            Title = "Save Binary Field",
            Filter = "Binary Files (*.bin)|*.bin",
            AddExtension = true,
            OverwritePrompt = true,
            DefaultExt = "bin"
        };

        if (saveFileDialog.ShowDialog() == DialogResult.OK)
        {
            var streamField = (StreamField)_cellValue;
            var path = saveFileDialog.FileName;
            var source = streamField.Stream;

            using var target = File.Create(path);
            var buffer = new byte[4096];

            while (true)
            {
                var readCount = source.Read(buffer, 0, buffer.Length);

                if (readCount == 0)
                {
                    break;
                }

                target.Write(buffer, 0, readCount);
            }
        }
    }

    private void HandleCopyStringFieldClicked(object? sender, EventArgs e)
    {
        if (_cellValue is not string s)
        {
            var stringField = (StringField)_cellValue;
            s = stringField.Value;
        }

        Clipboard.SetText(s);
    }

    private void HandleSaveStringFieldClicked(object? sender, EventArgs e)
    {
        var saveFileDialog = new SaveFileDialog
        {
            Title = "Save String Field",
            AddExtension = true,
            OverwritePrompt = true
        };

        string? value = null;
        Encoding? encoding = null;

        if (_cellValue.IfAsNotNull(delegate(StringField stringField)
            {
                var stringReader = new StringReader(stringField.Value);
                var xmlTextReader = new XmlTextReader(stringReader);
                bool isXml;

                try
                {
                    var read = xmlTextReader.Read();
                    isXml = true;
                }
                catch
                {
                    isXml = false;
                }

                if (isXml)
                {
                    saveFileDialog.Filter = "XML files (*.xml)|*.xml";
                    saveFileDialog.DefaultExt = "xml";
                    encoding = xmlTextReader.Encoding;
                }
                else
                {
                    saveFileDialog.Filter = "Text Files (*.txt)|*.txt";
                    saveFileDialog.DefaultExt = "txt";
                    encoding = Encoding.UTF8;
                }

                value = stringField.Value;
            }))
        {
        }

        if (saveFileDialog.ShowDialog() == DialogResult.OK)
        {
            var path = saveFileDialog.FileName;
            using var streamWriter = new StreamWriter(path, false, encoding);
            streamWriter.Write(value);
        }
    }

    private void HandleRemoveRowFilterClicked(object? sender, EventArgs e) => _dataTable.DefaultView.RowFilter = null;

    private void ApplyRowFilter(string? rowFilter)
    {
        try
        {
            var dataView = _dataTable.DefaultView;
            dataView.RowFilter = rowFilter;
            _queryForm.SetStatusbarPanelText($"RowFilter ({rowFilter}) applied. {dataView.Count} row(s) found from {_dataTable.Rows.Count} row(s).");
        }
        catch (Exception ex)
        {
            DataCommanderMessageBox.MessageBox.Show(this, ex.ToString(), MessageBoxCaption.Value, MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void HandleRowFilterClicked(object? sender, EventArgs e)
    {
        var menuItem = (ToolStripMenuItem)sender!;
        var rowFilter = menuItem.Text;
        ApplyRowFilter(rowFilter);
    }

    private void HandleFindClicked(object? sender, EventArgs e)
    {
        var form = new FindTextForm
        {
            Text = "dataView.RowFilter = ...",
            FindText = _columnName
        };

        if (form.ShowDialog() == DialogResult.OK)
        {
            ApplyRowFilter(form.FindText);
        }
    }

    private void HandleCopyArrayFieldClicked(object? sender, EventArgs e)
    {
        var stringBuilder = new StringBuilder();
        var array = (Array)_cellValue;

        for (var i = 0; i < array.Length; i++)
        {
            var obj = array.GetValue(i)!;
            stringBuilder.AppendLine(obj.ToString());
        }

        Clipboard.SetText(stringBuilder.ToString());
    }

    private void HandleHideColumnClicked(object? sender, EventArgs e)
    {
        var column = _dataGrid!.Columns[_columnIndex];
        column.Visible = false;
    }

    private void HandleUnhideAllColumnsClicked(object? sender, EventArgs e)
    {
        foreach (var column in _dataGrid!.Columns.Cast<DataGridViewColumn>().Where(c => !c.Visible))
        {
            column.Visible = true;
        }
    }

    private void HandleCopyTableAsXmlClicked(object? sender, EventArgs e)
    {
        using (new CursorManager(Cursors.WaitCursor))
        {
            _queryForm.SetStatusbarPanelText("Copying table to clipboard as XML...");
            var textWriter = new StringWriter();
            var xmlWriter = new XmlTextWriter(textWriter)
            {
                Formatting = Formatting.Indented,
                Indentation = 2,
                IndentChar = ' '
            };
            xmlWriter.WriteStartElement("table");

            var columns = _dataTable.Columns;
            var columnCount = columns.Count;

            foreach (var row in _dataGrid!.Rows.Cast<DataGridViewRow>().Where(r => r.Visible))
            {
                xmlWriter.WriteStartElement("row");
                for (var columnIndex = 0; columnIndex < columnCount; columnIndex++)
                {
                    if (_dataGrid.Columns[_columnIndex].Visible)
                    {
                        var column = columns[columnIndex];
                        var dataRowView = (DataRowView)row.DataBoundItem!;
                        var value = dataRowView[columnIndex];
                        if (value != DBNull.Value)
                        {
                            xmlWriter.WriteStartElement(column.ColumnName);
                            string valueString;
                            if (value is IConvertible convertible)
                            {
                                valueString = convertible.ToString(null);
                            }
                            else
                            {
                                valueString = value.ToString();
                            }

                            //TypeCode typeCode = Type.GetTypeCode(column.DataType);
                            //switch (typeCode)
                            //{
                            //    case TypeCode.Object:
                            //        if (value is Guid)
                            //        {
                            //            Guid guid = (Guid)value;
                            //            value = guid.ToDecimalMetricString();
                            //        }
                            //        else
                            //        {
                            //            DateTimeField dateTimeField = value as DateTimeField;
                            //            if (dateTimeField != null)
                            //            {
                            //                value = dateTimeField.Value;
                            //            }
                            //            else
                            //            {
                            //                StringField stringField = value as StringField;
                            //                if (stringField != null)
                            //                {
                            //                    value = stringField.Value;
                            //                }
                            //                else
                            //                {
                            //                    BinaryField binaryField o
                            //                    throw new NotImplementedException();
                            //                }
                            //            }
                            //        }
                            //        break;
                            //    default:
                            //        break;
                            //}
                            xmlWriter.WriteValue(valueString);
                            xmlWriter.WriteEndElement();
                        }
                    }
                }

                xmlWriter.WriteEndElement();
            }

            xmlWriter.WriteEndElement();
            xmlWriter.Close();
            var xml = textWriter.ToString();
            Clipboard.SetDataObject(xml, true, 5, 200);
            _queryForm.SetStatusbarPanelText("Table succesfully copied to clipboard as XML.");
        }
    }

    private void HandleHideRowsClicked(object? sender, EventArgs e)
    {
        DataGridViewRow? currentRow = null;

        foreach (DataGridViewRow row in _dataGrid!.SelectedRows)
        {
            if (row == _dataGrid.CurrentRow)
            {
                currentRow = row;
            }
            else
            {
                row.Visible = false;
            }
        }

        if (currentRow != null)
        {
            _dataGrid.CurrentCell = null;
            currentRow.Visible = false;
        }
    }

    private void HandleUnhideAllRowsClicked(object? sender, EventArgs e)
    {
        foreach (var row in _dataGrid!.Rows.Cast<DataGridViewRow>().Where(r => !r.Visible))
            row.Visible = true;
    }

    private void HandleDataGridMouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right)
        {
            var menu = new ContextMenuStrip(_components);
            var rowFilter = _dataTable.DefaultView.RowFilter;
            ToolStripMenuItem menuItem;
            if (!string.IsNullOrEmpty(rowFilter))
            {
                menuItem = new ToolStripMenuItem($"Remove rowFilter: {rowFilter}", null, HandleRemoveRowFilterClicked);
                menu.Items.Add(menuItem);
            }

            var hitTestInfo = _dataGrid!.HitTest(e.X, e.Y);
            switch (hitTestInfo.Type)
            {
                case DataGridViewHitTestType.TopLeftHeader:
                    HandleTopLeftHeaderClicked(menu);
                    break;

                case DataGridViewHitTestType.ColumnHeader:
                    HandleColumnHeaderClicked(hitTestInfo, menu);
                    break;

                case DataGridViewHitTestType.Cell:
                    HandleCellClicked(hitTestInfo, menu);
                    break;

                case DataGridViewHitTestType.RowHeader:
                    menuItem = new ToolStripMenuItem("Hide rows", null, HandleHideRowsClicked);
                    menu.Items.Add(menuItem);
                    break;
            }

            var pos = new Point(e.X, e.Y);
            menu.Show(_dataGrid, pos);
        }
    }

    private void HandleCellClicked(DataGridView.HitTestInfo hitTestInfo, ContextMenuStrip menu)
    {
        string? rowFilter;
        ToolStripMenuItem menuItem;
        rowFilter = null;
        var rowNumber = hitTestInfo.RowIndex;
        var columnNumber = hitTestInfo.ColumnIndex;

        var dataRow = _dataTable.DefaultView[rowNumber].Row;
        _columnName = _dataTable.Columns[columnNumber].ColumnName;

        if (_columnName.Contains('!'))
        {
            _columnName = $"[{_columnName}]";
        }

        menuItem = new ToolStripMenuItem("&Find", null, HandleFindClicked);
        menu.Items.Add(menuItem);

        _cellValue = dataRow[columnNumber];
        var type = _cellValue.GetType();
        var fieldType = FieldTypeDictionary.Instance.GetValueOrDefault(type);

        switch (fieldType)
        {
            case FieldType.StringField:
                var value = ((StringField)_cellValue).Value;
                if (value != null && value.Length < 256)
                    rowFilter = $"[{_columnName}] = '{value}'";
                break;

            case FieldType.DateTimeField:
                rowFilter = null;
                break;

            default:
                if (_cellValue == DBNull.Value)
                    rowFilter = $"[{_columnName}] is null";
                else
                {
                    var typeCode = Type.GetTypeCode(type);
                    string valueStr;

                    switch (typeCode)
                    {
                        case TypeCode.String:
                            valueStr = (string)_cellValue;

                            if (valueStr.Length < 256)
                            {
                                valueStr = $"'{_cellValue}'";
                                rowFilter = $"[{_columnName}] = {valueStr}";
                            }

                            break;

                        case TypeCode.Object:
                            if (type == typeof(Guid))
                            {
                                valueStr = $"'{_cellValue}'";
                            }
                            else
                            {
                                valueStr = _cellValue.ToString()!;
                            }

                            rowFilter = $"[{_columnName}] = {valueStr}";
                            break;

                        default:
                            valueStr = _cellValue.ToString()!;
                            rowFilter = $"[{_columnName}] = {valueStr}";
                            break;
                    }
                }

                break;
        }

        if (rowFilter != null)
        {
            menuItem = new ToolStripMenuItem(rowFilter, null, HandleRowFilterClicked);
            menu.Items.Add(menuItem);
        }

        if (_cellValue != DBNull.Value)
        {
            switch (fieldType)
            {
                case FieldType.BinaryField:
                    menuItem = new ToolStripMenuItem("Save binary field as", null, SaveBinaryField_Click);
                    menu.Items.Add(menuItem);
                    menuItem = new ToolStripMenuItem("Open as Excel file", null, HandleOpenAsExcelFileClicked);
                    menu.Items.Add(menuItem);
                    break;

                case FieldType.StreamField:
                    menuItem = new ToolStripMenuItem("Save stream field as", null, HandleSaveStreamFieldClicked);
                    menu.Items.Add(menuItem);
                    break;

                case FieldType.StringField:
                {
                    var stringField = (StringField)_cellValue;
                    var value = stringField.Value;
                    var length = value != null ? value.Length : 0;
                    menuItem = new ToolStripMenuItem("Copy string field", null, HandleCopyStringFieldClicked);
                    menu.Items.Add(menuItem);

                    menuItem = new ToolStripMenuItem(
                        $"Save string field (length: {length}) as",
                        null,
                        HandleSaveStringFieldClicked);

                    menu.Items.Add(menuItem);
                }
                    break;

                case FieldType.String:
                {
                    var value = (string)_cellValue;
                    var length = value.Length;

                    menuItem = new ToolStripMenuItem("Copy string field", null, HandleCopyStringFieldClicked);
                    menu.Items.Add(menuItem);

                    menuItem = new ToolStripMenuItem(
                        $"Save string field (length: {length}) as",
                        null,
                        HandleSaveStringFieldClicked);

                    menu.Items.Add(menuItem);
                }
                    break;

                case FieldType.StringArray:
                    menuItem = new ToolStripMenuItem("Copy string[] field", null, HandleCopyArrayFieldClicked);
                    menu.Items.Add(menuItem);
                    break;
            }
        }
    }

    private void HandleColumnHeaderClicked(DataGridView.HitTestInfo hitTestInfo, ContextMenuStrip menu)
    {
        ToolStripMenuItem menuItem;
        _columnIndex = hitTestInfo.ColumnIndex;
        _columnName = _dataTable.Columns[_columnIndex].ColumnName;
        menuItem = new ToolStripMenuItem($"Copy column name '{_columnName}'", null, CopyColumnName_Click);
        menu.Items.Add(menuItem);
        menuItem = new ToolStripMenuItem("Hide column", null, HandleHideColumnClicked);
        menu.Items.Add(menuItem);
    }

    private void HandleTopLeftHeaderClicked(ContextMenuStrip menu)
    {
        ToolStripMenuItem menuItem;
        menuItem = new ToolStripMenuItem("Copy column names", null, CopyColumnNames_Click);
        menu.Items.Add(menuItem);

        menuItem = new ToolStripMenuItem("&Save Result As...", null, HandleSaveResultAsClicked);
        menu.Items.Add(menuItem);

        menuItem = new ToolStripMenuItem("&Copy table", null, CopyTable_Click);
        menu.Items.Add(menuItem);

        menuItem = new ToolStripMenuItem("Copy table as XML", null, HandleCopyTableAsXmlClicked);
        menu.Items.Add(menuItem);
        
        menuItem = new ToolStripMenuItem("Copy table as Markdown", null, HandleCopyTableAsMarkdownClicked);
        menu.Items.Add(menuItem);

        menuItem = new ToolStripMenuItem("Edit dataview properties", null, EditDataViewProperties_Click);
        menu.Items.Add(menuItem);

        var any = _dataGrid!.Columns.Cast<DataGridViewColumn>().Any(c => !c.Visible);
        if (any)
        {
            menuItem = new ToolStripMenuItem("Unhide all columns", null, HandleUnhideAllColumnsClicked);
            menu.Items.Add(menuItem);
        }

        any = _dataGrid.Rows.Cast<DataGridViewRow>()
            .Take(1000)
            .Any(r => !r.Visible);
        
        if (any)
        {
            menuItem = new ToolStripMenuItem("Unhide all rows", null, HandleUnhideAllRowsClicked);
            menu.Items.Add(menuItem);
        }
    }

    private void HandleCopyTableAsMarkdownClicked(object? sender, EventArgs e)
    {
        var stringBuilder = new StringBuilder();
        using (var stringWriter = new StringWriter(stringBuilder))
        {
            var markdownWriter = new MarkdownWriter(stringWriter);
            Write(_dataTable.DefaultView, markdownWriter);
        }

        Clipboard.SetText(stringBuilder.ToString());
    }

    private void HandleDataGridCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.Value == DBNull.Value)
            e.CellStyle.BackColor = Color.FromArgb(67, 53, 25);
    }
}