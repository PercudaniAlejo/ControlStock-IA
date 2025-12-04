using System.Text;
using System.Text.Json;
using Mscc.GenerativeAI;
using Microsoft.Extensions.Options;
using ControlStock.Web.Server.Configuration;
using ControlStock.Web.Server.Models;
using ControlStock.Web.Server.Services.Interfaces;
using ControlStock.Web.Server.Models.Excel;

namespace ControlStock.Web.Server.Services;

public class GeminiAnalysisService : IGeminiAnalysisService
{
    private readonly IExcelReaderService _excelReader;
    private readonly GeminiApiSettings _settings;
    private readonly ILogger<GeminiAnalysisService> _logger;

    public GeminiAnalysisService(
        IExcelReaderService excelReader,
        IOptions<GeminiApiSettings> settings,
        ILogger<GeminiAnalysisService> logger)
    {
        _excelReader = excelReader;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<StockAnalysisResponse> AnalyzeStockAsync(string filePath, string fileName)
    {
        List<MaestroProducto> productos = await _excelReader.ReadMaestroProductosAsync(filePath);
        List<StockActual> stocks = await _excelReader.ReadStockActualAsync(filePath);
        List<HistorialVenta> ventasHistorico = await _excelReader.ReadHistorialVentasAsync(filePath);
        List<VentaMensual> ventasMensuales = await _excelReader.AggregateVentasByMonthAsync(ventasHistorico);

        string strProductos = ConvertToTableString(productos);
        string strStock = ConvertToTableString(stocks);
        string strVentas = ConvertToTableString(ventasMensuales);

        string prompt = BuildAnalysisPrompt(strProductos, strStock, strVentas);

        string geminiResponse = await CallGeminiApiAsync(prompt);

        StockAnalysisResponse analysis = ParseGeminiResponse(geminiResponse);

        return analysis;
    }

    private string ConvertToTableString<T>(List<T> data)
    {
        if (data.Count == 0) return "No hay datos";

        var sb = new StringBuilder();
        var properties = typeof(T).GetProperties();

        sb.AppendLine(string.Join("\t", properties.Select(p => p.Name)));

        foreach (var item in data)
        {
            var values = properties.Select(p => p.GetValue(item)?.ToString() ?? "");
            sb.AppendLine(string.Join("\t", values));
        }

        return sb.ToString();
    }

    private string BuildAnalysisPrompt(string productos, string stock, string ventas)
    {
        return $@"
                Actúa como un experto Analista de Inventarios y Supply Chain.
                Tienes tres fuentes de datos (Productos, Stock Actual y Ventas Históricas mensuales).

                TU TAREA:
                Analizar el riesgo de quiebre de stock y sugerir compras.

                DATOS:
                --- PRODUCTOS ---
                {productos}

                --- STOCK ACTUAL Y LEAD TIME (Tiempo reposición) ---
                {stock}

                --- VENTAS MENSUALES HISTÓRICAS ---
                {ventas}

                INSTRUCCIONES DE SALIDA:
                Devuelve ÚNICAMENTE un JSON válido (sin markdown, sin explicaciones previas).
                El JSON debe tener esta estructura exacta:
                {{
                    ""analisis_general"": ""Resumen ejecutivo de la situación del inventario en 1 frase."",
                    ""alertas_criticas"": [
                        {{
                            ""id_producto"": ""ID"",
                            ""nombre"": ""Nombre"",
                            ""motivo_alerta"": ""Explicación breve (ej: Stock 5, Demanda proyectada 20, Lead time alto)"",
                            ""nivel_urgencia"": ""ALTA/MEDIA/BAJA""
                        }}
                    ],
                    ""sugerencias_compra"": [
                        {{
                            ""id_producto"": ""ID"",
                            ""cantidad_sugerida"": número_entero,
                            ""justificacion"": ""Breve razón basada en datos históricos""
                        }}
                    ]
                }}";
    }

    private async Task<string> CallGeminiApiAsync(string prompt)
    {
        try
        {
            var googleAI = new GoogleAI(apiKey: _settings.ApiKey);
            var model = googleAI.GenerativeModel(model: _settings.Model);
            
            var response = await model.GenerateContent(prompt);

            return response?.Text ?? string.Empty;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al llamar a Gemini API");
            throw new InvalidOperationException("Error al llamar a Gemini API", ex);
        }
    }

    private StockAnalysisResponse ParseGeminiResponse(string geminiResponse)
    {
        try
        {
            // Limpiar respuesta (eliminar markdown si existe)
            var jsonStr = geminiResponse.Trim();
            if (jsonStr.Contains("```json"))
            {
                jsonStr = jsonStr.Replace("```json", "").Replace("```", "").Trim();
            }

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
            };

            var analysis = JsonSerializer.Deserialize<StockAnalysisResponse>(jsonStr, options);
            
            if (analysis == null)
            {
                throw new InvalidOperationException("La respuesta de Gemini no pudo ser deserializada correctamente.");
            }

            return analysis;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Error al parsear respuesta de Gemini: {Response}", geminiResponse);
            throw new InvalidOperationException($"La respuesta de Gemini no tiene un formato JSON válido. Respuesta recibida: {geminiResponse.Substring(0, Math.Min(500, geminiResponse.Length))}...", ex);
        }
    }
}