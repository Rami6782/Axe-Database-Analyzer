using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.Data;
using System.Drawing;
namespace AxeDbAnalyzer.Web.Services
{
    public sealed class ExcelExporter : IExcelExporter
    {
        private readonly Microsoft.Extensions.Configuration.IConfiguration _config;
        public ExcelExporter(Microsoft.Extensions.Configuration.IConfiguration config)
        {
            _config = config;
            var ctx = _config["EPPlus:ExcelPackage:LicenseContext"];
            if (!string.IsNullOrEmpty(ctx))
            {
                if (ctx.Equals("Commercial", StringComparison.OrdinalIgnoreCase)) ExcelPackage.LicenseContext = LicenseContext.Commercial;
                else ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            }
            else
            {
                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            }
        }
        public string Export(string root, string server, string sproc, DataSet ds, string info)
        {
            var safe = server.Replace("\\", "_").Replace(".", "Localhost");
            var folder = Path.Combine(AppContext.BaseDirectory, root, safe);
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, $"{safe}_{sproc.Replace("sp_ ","")}__{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
            if (File.Exists(path)) File.Delete(path);
            using
            var pck = new ExcelPackage(new FileInfo(path));
            for (int i = 0; i < ds.Tables.Count; i++)
            {
                var dt = ds.Tables[i];
                var ws = pck.Workbook.Worksheets.Add($"Result_{i + 1}");
                ws.Cells["A2"].Value = ($"{sproc} {info}").Trim();
                ws.Cells["A2"].Style.Font.Bold = true;
                ws.Cells["A4"].LoadFromDataTable(dt, true);
                using
                var header = ws.Cells[4, 1, 4, dt.Columns.Count];
                header.Style.Font.Bold = true;
                header.Style.Fill.PatternType = ExcelFillStyle.Solid;
                header.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(79, 129, 189));
                header.Style.Font.Color.SetColor(Color.White);
                ws.Cells.AutoFitColumns();
                for (int col = 1; col <= dt.Columns.Count; col++)
                {
                    if (ws.Column(col).Width > 40) ws.Column(col).Width = 40;
                }
            }
            pck.Save();
            return path;
        }
    }
}