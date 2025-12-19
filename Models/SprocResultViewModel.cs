using System.Data;
namespace AxeDbAnalyzer.Web.Models
{
    public sealed class SprocResultViewModel
    {
        public string ServerName
        {
            get;
            set;
        } = string.Empty;
        public string DatabaseName
        {
            get;
            set;
        } = string.Empty;
        public string SprocName
        {
            get;
            set;
        } = string.Empty;
        public string CommandPreview
        {
            get;
            set;
        } = string.Empty;
        public DataSet Data
        {
            get;
            set;
        } = new DataSet();
        public string? ExcelPath
        {
            get;
            set;
        }
        public SprocRequest Request
        {
            get;
            set;
        } = new SprocRequest();
    }
}