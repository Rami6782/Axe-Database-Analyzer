using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.SqlClient;
using AxeDbAnalyzer.Web.Models;

namespace AxeDbAnalyzer.Web.Services
{
    /// <summary>
    /// Builds a safe, whitelisted parameter list for the selected stored procedure.
    /// This prevents passing unsupported parameters and normalizes common types.
    /// </summary>
    public sealed class BlitzParameterBuilder
    {
        // Whitelisted parameters per procedure (friendly mapping to FRK equivalents)
        private static readonly Dictionary<string, HashSet<string>> AllowedParams = new(StringComparer.OrdinalIgnoreCase)
        {
            // Health check (FRK sp_Blitz equivalent) – no Top
            ["sp_Dbhealthcheck"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
          "Help",
          "CheckUserDatabaseObjects",
          "CheckProcedureCache",
          "OutputType",
          "OutputProcedureCache",
          "CheckProcedureCacheFilter",
          "CheckServerInfo",
          "SkipChecksServer",
          "SkipChecksDatabase",
          "SkipChecksSchema",
          "SkipChecksTable",
          "IgnorePrioritiesBelow",
          "IgnorePrioritiesAbove",
          "OutputServerName",
          "OutputDatabaseName",
          "OutputSchemaName",
          "OutputTableName",
          "OutputXMLasNVARCHAR",
          "EmailRecipients",
          "EmailProfile",
          "SummaryMode",
          "BringThePain",
          "UsualDBOwner",
          "UsualOwnerOfJobs",
          "SkipBlockingChecks",
          "Debug",
          "VersionCheckMode"
        },

            // Deadlock analysis (your sp_AxeLock – no Top)
            ["sp_AxeLock"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
          // NOTE: Top intentionally omitted per your proc signature
          "StartDate",
          "EndDate",
          "DatabaseName",
          "ObjectName",
          "StoredProcName",
          "AppName",
          "HostName",
          "LoginName",
          "EventSessionPath"
        },

            // Index analysis (FRK sp_BlitzIndex equivalent)
            ["sp_AxeIndex"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
          "DatabaseName",
          "SchemaName",
          "TableName",
          "Mode",
          "Filter",
          "SkipPartitions",
          "SkipStatistics",
          "GetAllDatabases",
          "ThresholdMB"
        }
        };

        public sealed class BuildResult
        {
            public List<SqlParameter> Parameters
            {
                get;
            } = new();
            public string? Warning
            {
                get;
                set;
            }
            public string Preview
            {
                get;
                set;
            } = string.Empty;
        }

        /// <summary>
        /// Build normalized, whitelisted parameters for a request.
        /// </summary>
        public BuildResult Build(SprocRequest request, int totalUserDbCount, bool bringThePain, bool checkUserDbObjects)
        {
            var result = new BuildResult();
            var allowed = AllowedParams.TryGetValue(request.SprocName, out
                var set) ?
              set :
              new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Copy request parameters while dropping unsupported ones
            foreach (var kv in request.Parameters)
            {
                var name = kv.Key;
                var value = kv.Value;
                if (string.IsNullOrWhiteSpace(name)) continue;

                if (allowed.Count > 0 && !allowed.Contains(name))
                {
                    AppendWarning(result, $"Dropped unsupported parameter '{name}' for {request.SprocName}.");
                    continue;
                }

                var normalized = NormalizeValue(name, value);
                var pname = name.StartsWith("@") ? name : "@" + name;
                result.Parameters.Add(new SqlParameter(pname, normalized ?? (object)DBNull.Value));
            }

            // Optional date window mapping for analysis proc if ever used
            if (request.StartDateTime.HasValue && request.EndDateTime.HasValue &&
              request.SprocName.Equals("sp_BlitzAnalysis", StringComparison.OrdinalIgnoreCase))
            {
                result.Parameters.Add(new SqlParameter("@StartDate", request.StartDateTime.Value.ToString("yyyy-MM-dd HH:mm:ss")));
                result.Parameters.Add(new SqlParameter("@EndDate", request.EndDateTime.Value.ToString("yyyy-MM-dd HH:mm:ss")));
            }

            // Advisory for health check scanning user DBs on very large instances
            if (request.SprocName.Equals("sp_Dbhealthcheck", StringComparison.OrdinalIgnoreCase) && checkUserDbObjects)
            {
                if (totalUserDbCount > 50 && !bringThePain)
                {
                    AppendWarning(result, "Scanning user databases on 50+ DBs may be heavy. Consider running off-hours.");
                }
            }

            // Build preview string
            result.Preview = $"{request.SprocName} " + string.Join(
              ", ",
              result.Parameters.Select(p => $"{p.ParameterName}={FormatPreviewValue(p.Value)}"));

            return result;
        }

        private static void AppendWarning(BuildResult result, string text)
        {
            result.Warning = (result.Warning == null ? string.Empty : result.Warning + "\n") + text;
        }

        private static object? NormalizeValue(string name, string? value)
        {
            if (value == null) return null;

            // Common checkbox-like flags
            if (new[] {
          "CheckUserDatabaseObjects",
          "ExpertMode",
          "ShowSleepingSPIDs",
          "SinceStartup",
          "BringThePain",
          "Debug"
        }.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                return (value.Equals("on", StringComparison.OrdinalIgnoreCase) ||
                    value == "1" ||
                    value.Equals("true", StringComparison.OrdinalIgnoreCase)) ?
                  1 : 0;
            }

            // Numeric
            if (int.TryParse(value, out
                var i)) return i;
            if (long.TryParse(value, out
                var l)) return l;

            // Default string
            return value;
        }

        private static string FormatPreviewValue(object? v)
        {
            if (v is null) return "NULL";
            return v is string s ? $"'{s.Replace("  '", "''")}' " : v.ToString()!;
        }

    }
}