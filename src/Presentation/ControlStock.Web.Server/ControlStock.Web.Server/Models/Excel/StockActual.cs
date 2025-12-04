namespace ControlStock.Web.Server.Models.Excel;

public class StockActual
{
    public string IdProducto { get; set; } = string.Empty;
    public int StockFisico { get; set; }
    public int StockSeguridad { get; set; }
    public int PuntoReorden { get; set; }
    public int LeadTimeDias { get; set; }
}