using ControlStock.Web.Server.Components;
using ControlStock.Web.Server.Configuration;
using ControlStock.Web.Server.Services;
using ControlStock.Web.Server.Services.Interfaces;
using ApexCharts;

var builder = WebApplication.CreateBuilder(args);

// Configurar settings de Gemini
builder.Services.Configure<GeminiApiSettings>(
    builder.Configuration.GetSection("GeminiApiSettings"));

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();

// Agregar controladores para los endpoints API
builder.Services.AddControllers();

// Registrar HttpClient para el servidor
builder.Services.AddHttpClient();

// Registrar ApexCharts
builder.Services.AddApexCharts();

// Registrar servicios de análisis
builder.Services.AddScoped<IExcelReaderService, ExcelReaderService>();
builder.Services.AddScoped<IGeminiAnalysisService, GeminiAnalysisService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

// Mapear controladores
app.MapControllers();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode();

app.Run();
