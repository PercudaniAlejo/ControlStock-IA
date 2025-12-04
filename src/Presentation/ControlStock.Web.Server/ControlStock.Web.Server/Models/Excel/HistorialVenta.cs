namespace ControlStock.Web.Server.Models.Excel;

public class HistorialVenta
{
    public string IdProducto { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
    public int Cantidad { get; set; }
}