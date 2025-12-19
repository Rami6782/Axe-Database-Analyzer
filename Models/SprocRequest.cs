using System;
using System.Collections.Generic;
namespace AxeDbAnalyzer.Web.Models
{
    public sealed class SprocRequest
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
        } = "master";
        public string SprocName
        {
            get;
            set;
        } = string.Empty;
        public Dictionary<string, string?> Parameters
        {
            get;
            set;
        } = new();
        public DateTime? StartDateTime
        {
            get;
            set;
        }
        public DateTime? EndDateTime
        {
            get;
            set;
        }
    }
}