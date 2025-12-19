
using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;

namespace AxeDbAnalyzer.Web.Services
{
    public static class SprocExecutor
    {
        /// <summary>
        /// Executes a stored procedure and returns a DataSet. If a SqlException occurs with message
        /// like "@Param is not a parameter for procedure ...", it will remove that parameter and retry
        /// up to maxRetries times. All other exceptions are rethrown.
        /// </summary>
        public static DataSet ExecuteWithFallback(SqlConnection conn, string sprocName, IList<SqlParameter> parameters, int commandTimeoutSeconds = 120, int maxRetries = 3)
        {
            var ds = new DataSet();
            var attempt = 0;
            var paramList = new List<SqlParameter>(parameters);

            while (true)
            {
                try
                {
                    using var cmd = new SqlCommand(sprocName, conn) { CommandType = CommandType.StoredProcedure, CommandTimeout = commandTimeoutSeconds };
                    cmd.Parameters.Clear();
                    foreach (var p in paramList) cmd.Parameters.Add(p);
                    using var da = new SqlDataAdapter(cmd);
                    ds.Clear();
                    da.Fill(ds);
                    return ds;
                }
                catch (SqlException ex)
                {
                    // Detect unknown parameter message and parse the offending name
                    // Typical message: "@Top is not a parameter for procedure 'sp_AxeLock'."
                    var msg = ex.Message ?? string.Empty;
                    var offending = ParseUnknownParameter(msg);
                    if (offending != null && attempt < maxRetries)
                    {
                        // Drop offending parameter and retry
                        paramList.RemoveAll(p => string.Equals(p.ParameterName, offending, StringComparison.OrdinalIgnoreCase)
                                              || string.Equals(p.ParameterName, offending.TrimStart('@'), StringComparison.OrdinalIgnoreCase));
                        attempt++;
                        continue;
                    }
                    throw;
                }
            }
        }

        private static string? ParseUnknownParameter(string message)
        {
            // Find first token starting with '@' followed by word chars
            if (string.IsNullOrEmpty(message)) return null;
            var idx = message.IndexOf('@');
            if (idx < 0) return null;
            var end = idx + 1;
            while (end < message.Length && (char.IsLetterOrDigit(message[end]) || message[end] == '_' )) end++;
            var token = message.Substring(idx, end - idx);
            return string.IsNullOrWhiteSpace(token) ? null : token;
        }
    }
}
