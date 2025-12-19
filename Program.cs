
using AxeDbAnalyzer.Web.Services;
using AxeDbAnalyzer.Web.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ConnectionOptions>(builder.Configuration.GetSection("ConnectionOptions"));

builder.Services.AddScoped<ISqlServerRepository, SqlServerRepository>();
builder.Services.AddSingleton<BlitzParameterBuilder>();
builder.Services.AddSingleton<IExcelExporter, ExcelExporter>();

builder.Services.AddControllersWithViews();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Blitz/Error");
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Blitz}/{action=Index}/{id?}");

app.Run();
