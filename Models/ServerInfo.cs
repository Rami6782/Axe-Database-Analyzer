namespace AxeDbAnalyzer.Web.Models
{
    public sealed class ServerInfo
    {
        public string Name
        {
            get;
            set;
        } = string.Empty;
        public string ConnectionString
        {
            get;
            set;
        } = string.Empty;
    }
}