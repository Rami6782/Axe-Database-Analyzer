using System.Data;
namespace AxeDbAnalyzer.Web.Services
{
    public interface IExcelExporter
    {
        string Export(string rootFolder, string serverKey, string sprocName, DataSet ds, string commandInfo);
    }
}