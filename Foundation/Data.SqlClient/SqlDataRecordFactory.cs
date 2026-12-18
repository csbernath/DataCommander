using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Microsoft.Data.SqlClient.Server;

namespace Foundation.Data.SqlClient;

public static class SqlDataRecordFactory
{
    public static IEnumerable<SqlDataRecord> ToSqlDataRecords(IEnumerable<int> items)
    {
        var sqlMetaData = new SqlMetaData(string.Empty, SqlDbType.Int);
        var sqlDataRecords = ToSqlDataRecords(
            [sqlMetaData],
            items,
            (item, sqlDataRecord) => sqlDataRecord.SetInt32(0, item));
        return sqlDataRecords;
    }

    private static IEnumerable<SqlDataRecord> ToSqlDataRecords<T>(
        SqlMetaData[] sqlMetaData,
        IEnumerable<T> source,
        Action<T, SqlDataRecord> setSqlDataRecord)
    {
        var sqlDataRecords = source.Select(item =>
        {
            var record = new SqlDataRecord(sqlMetaData);
            setSqlDataRecord(item, record);
            return record;
        });
        return sqlDataRecords;
    }
}