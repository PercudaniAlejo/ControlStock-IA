namespace ControlStock.Web.Server.Models.Excel;

public class MaestroProducto
{
    public string IdProducto { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public string Proveedor { get; set; } = string.Empty;
    public decimal CostoUnitario { get; set; }
}