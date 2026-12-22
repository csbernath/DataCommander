using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Foundation.Data.SqlClient.Test;

public class UnitTest1
{
    [Fact]
    public async Task Test1()
    {
        var sqlConnectionStringBuilder = new SqlConnectionStringBuilder();
        sqlConnectionStringBuilder.DataSource = ".";
        sqlConnectionStringBuilder.InitialCatalog = "x";
        sqlConnectionStringBuilder.IntegratedSecurity = true;
        sqlConnectionStringBuilder.TrustServerCertificate = true;
        var connectionString = sqlConnectionStringBuilder.ConnectionString;

        var dbContextOptionsBuilder = new DbContextOptionsBuilder();
        dbContextOptionsBuilder.UseSqlServer(connectionString);
        var dbContextOptions = dbContextOptionsBuilder.Options;
        var dbContext = new DbContext(dbContextOptions);

        var date = DateOnly.FromDateTime(DateTime.Today.Date);
        int[] ids = [1, 2, 3];
        var sqlDataRecords = SqlDataRecordFactory.ToSqlDataRecords(ids).ToArray();
        var sqlParameter = SqlParameterFactory.CreateStructured("x.IdList", sqlDataRecords);
        FormattableString sql = $"exec dbo.A @date = {date}, @Ids = {sqlParameter}";
        var result = await dbContext.Database.SqlQuery<int>(sql).ToListAsync();
        // Assert.Equal(ids.Length, result.Count);
        // Assert.Equal(ids, result);
    }
}