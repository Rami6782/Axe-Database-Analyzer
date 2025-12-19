
using System.Collections.Generic;
namespace AxeDbAnalyzer.Web.Models { 
    public sealed class ConnectionOptions { 
        public int DefaultTimeoutSeconds { get; set; } = 60;
        public List<ServerInfo> Servers { get; set; } = new(); 
    } 
}
