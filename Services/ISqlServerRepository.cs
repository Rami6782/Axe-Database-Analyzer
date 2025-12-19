using System.Data;
using Microsoft.Data.SqlClient;
using System.Threading.Tasks;
namespace AxeDbAnalyzer.Web.Services
{
    public interface ISqlServerRepository
    {
        Task<DataTable> GetDatabasesAsync(string serverName);
        Task<DataTable> GetSprocsAsync(string serverName, string databaseName, string filter);
        Task<DataSet> ExecuteStoredProcedureAsync(string serverName, string database, string sprocName, IEnumerable<SqlParameter> parameters, int timeoutSeconds);
    }
}