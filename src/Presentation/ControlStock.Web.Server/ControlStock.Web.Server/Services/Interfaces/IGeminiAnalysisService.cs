using ControlStock.Web.Server.Models;

namespace ControlStock.Web.Server.Services.Interfaces;

public interface IGeminiAnalysisService
{
    Task<StockAnalysisResponse> AnalyzeStockAsync(string filePath, string fileName);
}