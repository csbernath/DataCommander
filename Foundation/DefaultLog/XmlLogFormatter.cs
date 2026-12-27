using System;
using System.IO;
using System.Xml;
using Foundation.Log;

namespace Foundation.DefaultLog;

internal sealed class XmlLogFormatter : ILogFormatter
{
    private static void WriteElement(XmlWriter xmlWriter, string name, string? value)
    {
        if (value != null)
            xmlWriter.WriteElementString(name, value);
    }

    private static void WriteTo(
        LogEntry entry,
        XmlWriter xmlWriter)
    {
        xmlWriter.WriteStartElement("logEntry");

        xmlWriter.WriteElementString("creationTime", XmlConvert.ToString(entry.CreationTime, XmlDateTimeSerializationMode.Local));
        xmlWriter.WriteElementString("logLevel", entry.LogLevel.ToString());
        WriteElement(xmlWriter, "hostName", entry.HostName);
        WriteElement(xmlWriter, "userName", entry.UserName);
        //TODO
        //MethodBase method = entry.Method;
        //Type type = method.DeclaringType;
        //string typeName = type.FullName;
        //xmlWriter.WriteElementString("type", typeName);
        //xmlWriter.WriteElementString("method", entry.Method.ToDecimalMetricString());
        //xmlWriter.WriteElementString("message", entry.Message);

        //xmlWriter.WriteEndElement();
        //xmlWriter.WriteRaw(Environment.NewLine);
    }

    string ILogFormatter.Begin() => "<logEntries>\r\n";

    string ILogFormatter.Format(LogEntry entry)
    {
        var textWriter = new StringWriter();
        var xmlTextWriter = new XmlTextWriter(textWriter) { Formatting = Formatting.Indented, Indentation = 2, IndentChar = ' ' };
        WriteTo(entry, xmlTextWriter);
        return textWriter.ToString();
    }

    public bool TryFormat(LogEntry entry, Span<char> destination, out int charsWritten) => throw new NotImplementedException();
    public bool TryFormat(LogEntry entry, Span<byte> utf8Destination, out int bytesWritten) => throw new NotImplementedException();

    string ILogFormatter.End() => "</logEntries>\r\n";
}