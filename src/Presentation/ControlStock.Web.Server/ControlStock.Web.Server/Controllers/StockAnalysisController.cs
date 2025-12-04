using Microsoft.AspNetCore.Mvc;
using ControlStock.Web.Server.Services.Interfaces;

namespace ControlStock.Web.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StockAnalysisController : ControllerBase
{
    private readonly IGeminiAnalysisService _analysisService;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<StockAnalysisController> _logger;

    public StockAnalysisController(
        IGeminiAnalysisService analysisService,
        IWebHostEnvironment environment,
        ILogger<StockAnalysisController> logger)
    {
        _analysisService = analysisService;
        _environment = environment;
        _logger = logger;
    }

    [HttpPost("process-excel-csharp")]
    public async Task<IActionResult> ProcessExcelWithCSharp(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest("No se proporcionó ningún archivo.");
        }

        if (!file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest("Solo se permiten archivos .xlsx");
        }

        try
        {
            // Crear carpeta temporal
            var tempFolder = Path.Combine(_environment.ContentRootPath, "TempUploads");
            Directory.CreateDirectory(tempFolder);

            // Guardar archivo temporalmente
            var tempFilePath = Path.Combine(tempFolder, $"{Guid.NewGuid()}_{file.FileName}");
            
            using (var stream = new FileStream(tempFilePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // Procesar con C# + Gemini
            var result = await _analysisService.AnalyzeStockAsync(tempFilePath, file.FileName);

            // Eliminar archivo temporal
            if (System.IO.File.Exists(tempFilePath))
            {
                System.IO.File.Delete(tempFilePath);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al procesar el archivo Excel con C#");
            return StatusCode(500, $"Error interno del servidor: {ex.Message}");
        }
    }
}