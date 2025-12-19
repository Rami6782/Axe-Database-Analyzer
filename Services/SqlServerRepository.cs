using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using AxeDbAnalyzer.Web.Models;
namespace AxeDbAnalyzer.Web.Services
{
    public sealed class SqlServerRepository : ISqlServerRepository
    {
        private readonly Dictionary<string, string> _connStrings;
        private readonly int _defaultTimeout;
        public SqlServerRepository(IOptions<ConnectionOptions> options)
        {
            _connStrings = options.Value.Servers.ToDictionary(s => s.Name, s => s.ConnectionString, StringComparer.OrdinalIgnoreCase);
            _defaultTimeout = options.Value.DefaultTimeoutSeconds;
        }
        private SqlConnection CreateConn(string server)
        {
            if (!_connStrings.TryGetValue(server, out
                var cs)) throw new InvalidOperationException($"Server '{server}' not configured.");
            return new SqlConnection(cs);
        }
        public async Task<DataTable> GetDatabasesAsync(string server)
        {
            const string q = "SELECT [name], [is_query_store_on] FROM sys.databases ORDER BY [name]";
            using
            var conn = CreateConn(server);
            using
            var cmd = new SqlCommand(q, conn);
            using
            var da = new SqlDataAdapter(cmd);
            var dt = new DataTable();
            await conn.OpenAsync();
            da.Fill(dt);
            return dt;
        }
        public async Task<DataTable> GetSprocsAsync(string server, string db, string filter)
        {
            const string q = @"SELECT name FROM sys.procedures WHERE @filter = '' OR name LIKE @pattern ORDER BY name";
            using
            var conn = CreateConn(server);
            await conn.OpenAsync();
            conn.ChangeDatabase(db);
            using
            var cmd = new SqlCommand(q, conn);
            cmd.Parameters.AddWithValue("@filter", filter ?? "");
            cmd.Parameters.AddWithValue("@pattern", $"%{filter}%");
            using
            var da = new SqlDataAdapter(cmd);
            var dt = new DataTable();
            da.Fill(dt);
            return dt;
        }
        public async Task<DataSet> ExecuteStoredProcedureAsync(string server, string db, string sproc, IEnumerable<SqlParameter> parameters, int timeout)
        {
            var ds = new DataSet();
            using
            var conn = CreateConn(server);
            using
            var cmd = new SqlCommand(sproc, conn)
            {
                CommandType = CommandType.StoredProcedure,
                CommandTimeout = timeout > 0 ? timeout : _defaultTimeout
            };
            cmd.Parameters.AddRange(parameters.ToArray());
            await conn.OpenAsync();
            conn.ChangeDatabase(db);
            using
            var da = new SqlDataAdapter(cmd);
            da.Fill(ds);
            return ds;
        }
    }
}