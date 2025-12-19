using Microsoft.AspNetCore.Mvc;
using AxeDbAnalyzer.Web.Services;
using System.Data;
namespace AxeDbAnalyzer.Web.Controllers
{
    [ApiController]
    [Route("api")]
    public sealed class ApiController : ControllerBase
    {
        private readonly ISqlServerRepository _repo;
        public ApiController(ISqlServerRepository repo) => _repo = repo;

        [HttpGet("databases")]
        public async Task<IActionResult> GetDatabases([FromQuery] string server)
        {
            if (string.IsNullOrWhiteSpace(server)) return BadRequest("server is required");
            var dt = await _repo.GetDatabasesAsync(server);
            var list = new List<object>();
            foreach (DataRow r in dt.Rows)
            {
                var name = r[0]?.ToString() ?? string.Empty;
                if (!new[] {
              "master",
              "model",
              "msdb",
              "tempdb"
            }.Contains(name, StringComparer.OrdinalIgnoreCase)) list.Add(new
            {
                name,
                queryStoreOn = Convert.ToBoolean(r[1])
            });
            }
            return Ok(list);
        }
        [HttpGet("sprocs")]
        public async Task<IActionResult> GetSprocs([FromQuery] string server, [FromQuery] string database, [FromQuery] string filter)
        {
            if (string.IsNullOrWhiteSpace(server))
                return BadRequest("server is required");
            if (string.IsNullOrWhiteSpace(database)) database = "master";
            var dt = await _repo.GetSprocsAsync(server, database, filter ?? "sp_Blitz");
            var list = dt.Rows.Cast<DataRow>().Select(r => r[0]?.ToString() ?? string.Empty).ToList();
            return Ok(list);
        }
    }
}