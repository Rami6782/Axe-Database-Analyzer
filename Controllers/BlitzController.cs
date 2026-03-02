using System.Data;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using AxeDbAnalyzer.Web.Services;
using AxeDbAnalyzer.Web.Models;
namespace AxeDbAnalyzer.Web.Controllers
{
    public sealed class BlitzController : Controller
    {
        private readonly ISqlServerRepository _repo;
        private readonly BlitzParameterBuilder _builder;
        private readonly IExcelExporter _excel;
        private readonly ConnectionOptions _options;
        public BlitzController(ISqlServerRepository repo, BlitzParameterBuilder builder, IExcelExporter excel, Microsoft.Extensions.Options.IOptions<ConnectionOptions> options)
        {
            _repo = repo;
            _builder = builder;
            _excel = excel;
            _options = options.Value;
        }
        [HttpGet]
        public IActionResult Index()
        {
            ViewBag.Servers = _options.Servers.Select(s => s.Name).ToList();
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Execute([FromForm] SprocRequest request, bool bringThePain = false, bool checkUserDbObjects = false)
        {
            if (string.IsNullOrWhiteSpace(request.ServerName) || string.IsNullOrWhiteSpace(request.SprocName))
            {
                ModelState.AddModelError(string.Empty, "Server and Sproc are required.");
                ViewBag.Servers = _options.Servers.Select(s => s.Name).ToList();
                return View("Index");
            }
            var dbs = await _repo.GetDatabasesAsync(request.ServerName);
            var totalUserDb = dbs.AsEnumerable().Select(r => r.Field<string>(0)).Count(name => !new[] {
          "master",
          "model",
          "msdb",
          "tempdb"
        }.Contains(name, StringComparer.OrdinalIgnoreCase));
            var build = _builder.Build(request, totalUserDb, bringThePain, checkUserDbObjects);
            if (!string.IsNullOrEmpty(build.Warning)) TempData["Warning"] = build.Warning;
            var ds = await _repo.ExecuteStoredProcedureAsync(request.ServerName, request.DatabaseName, request.SprocName, build.Parameters, _options.DefaultTimeoutSeconds);
            var vm = new SprocResultViewModel
            {
                ServerName = request.ServerName,
                DatabaseName = request.DatabaseName,
                SprocName = request.SprocName,
                CommandPreview = build.Preview,
                Data = ds,
                Request = request
            };
            return View("Results", vm);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ExportExcel([FromForm] SprocResultViewModel model, bool bringThePain = false, bool checkUserDbObjects = false)
        {
            var dbs = await _repo.GetDatabasesAsync(model.ServerName);
            var totalUserDb = dbs.AsEnumerable().Select(r => r.Field<string>(0)).Count(name => !new[] {
            "master",
            "model",
            "msdb",
            "tempdb"
          }.Contains(name, StringComparer.OrdinalIgnoreCase));
            var build = _builder.Build(model.Request, totalUserDb, bringThePain, checkUserDbObjects);
            var ds = await _repo.ExecuteStoredProcedureAsync(model.ServerName, model.DatabaseName, model.SprocName, build.Parameters, _options.DefaultTimeoutSeconds);
            var path = _excel.Export("Exports", model.ServerName, model.SprocName, ds, build.Preview);
            model.ExcelPath = System.IO.Path.GetRelativePath(AppContext.BaseDirectory, path);
            model.Data = ds;
            model.CommandPreview = build.Preview;
            TempData["Info"] = $"Excel export created: {model.ExcelPath}";
            return View("Results", model);
        }
        [HttpGet]
        public IActionResult DownloadExcel([FromQuery] string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return BadRequest();

            if (System.IO.Path.IsPathRooted(path)) return BadRequest();

            var exportsRoot = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, "Exports"));
            var full = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, path));
            var isInsideExports = full.StartsWith(exportsRoot + System.IO.Path.DirectorySeparatorChar, StringComparison.Ordinal) ||
                                  full.Equals(exportsRoot, StringComparison.Ordinal);

            if (!isInsideExports) return BadRequest();

            if (!System.IO.File.Exists(full)) return NotFound();
            var bytes = System.IO.File.ReadAllBytes(full);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", System.IO.Path.GetFileName(full));
        }
        [HttpGet] public IActionResult Error() => View("Error");
    }
}
