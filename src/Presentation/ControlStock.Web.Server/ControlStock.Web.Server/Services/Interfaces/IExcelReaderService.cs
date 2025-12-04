using ControlStock.Web.Server.Models.Excel;

namespace ControlStock.Web.Server.Services.Interfaces;

public interface IExcelReaderService
{
    Task<List<MaestroProducto>> ReadMaestroProductosAsync(string filePath);
    Task<List<StockActual>> ReadStockActualAsync(string filePath);
    Task<List<HistorialVenta>> ReadHistorialVentasAsync(string filePath);
    Task<List<VentaMensual>> AggregateVentasByMonthAsync(List<HistorialVenta> ventas);
}