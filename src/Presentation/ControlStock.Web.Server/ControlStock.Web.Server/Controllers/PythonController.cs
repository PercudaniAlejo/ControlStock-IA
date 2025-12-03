using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Options;
using ControlStock.Web.Server.Configuration;

namespace ControlStock.Web.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PythonController : ControllerBase
{
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<PythonController> _logger;
    private readonly GeminiApiSettings _geminiSettings;

    public PythonController(
        IWebHostEnvironment environment, 
        ILogger<PythonController> logger,
        IOptions<GeminiApiSettings> geminiSettings)
    {
        _environment = environment;
        _logger = logger;
        _geminiSettings = geminiSettings.Value;
    }

    [HttpPost("process-excel")]
    public async Task<IActionResult> ProcessExcel(IFormFile file)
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
            // Crear carpeta temporal si no existe
            var tempFolder = Path.Combine(_environment.ContentRootPath, "TempUploads");
            Directory.CreateDirectory(tempFolder);

            // Guardar archivo temporalmente
            var tempFilePath = Path.Combine(tempFolder, $"{Guid.NewGuid()}_{file.FileName}");
            
            using (var stream = new FileStream(tempFilePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var pythonScriptPath = Path.Combine(_environment.ContentRootPath, "PythonScripts", "process_excel.py");
            var result = await ExecutePythonScript(pythonScriptPath, tempFilePath, file.FileName);

            // Eliminar archivo temporal
            if (System.IO.File.Exists(tempFilePath))
                System.IO.File.Delete(tempFilePath);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al procesar el archivo Excel con Python");
            return StatusCode(500, $"Error interno del servidor: {ex.Message}");
        }
    }

    private async Task<string> ExecutePythonScript(string scriptPath, string filePath, string fileName)
    {
        var scriptsFolder = Path.Combine(_environment.ContentRootPath, "PythonScripts");

        string pythonExecutable;
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            pythonExecutable = Path.Combine(scriptsFolder, ".venv", "Scripts", "python.exe");
        else
            pythonExecutable = Path.Combine(scriptsFolder, ".venv", "bin", "python");

        if (!System.IO.File.Exists(pythonExecutable))
        {
            _logger.LogWarning($"No se encontró el entorno virtual en {pythonExecutable}, usando python del sistema");
            pythonExecutable = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "python" : "python3";
        }

        var processStartInfo = new ProcessStartInfo
        {
            FileName = pythonExecutable,
            Arguments = $"\"{scriptPath}\" \"{filePath}\" \"{fileName}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = scriptsFolder
        };

        processStartInfo.Environment["GEMINI_API_KEY"] = _geminiSettings.ApiKey;

        using var process = new Process { StartInfo = processStartInfo };
        process.Start();

        var output = await process.StandardOutput.ReadToEndAsync();
        var error = await process.StandardError.ReadToEndAsync();

        await process.WaitForExitAsync();

        if (process.ExitCode != 0)
        {
            throw new Exception($"Error ejecutando script Python ({pythonExecutable}): {error}");
        }

        return output.Trim();
    }
}