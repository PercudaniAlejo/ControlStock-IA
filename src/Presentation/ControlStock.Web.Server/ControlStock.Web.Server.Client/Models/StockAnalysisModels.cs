namespace ControlStock.Web.Server.Client.Models;

public class StockAnalysisResponse
{
    public string AnalisisGeneral { get; set; } = string.Empty;
    public List<AlertaCritica> AlertasCriticas { get; set; } = new();
    public List<SugerenciaCompra> SugerenciasCompra { get; set; } = new();
}

public class AlertaCritica
{
    public string IdProducto { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string MotivoAlerta { get; set; } = string.Empty;
    public string NivelUrgencia { get; set; } = string.Empty;
}

public class SugerenciaCompra
{
    public string IdProducto { get; set; } = string.Empty;
    public int CantidadSugerida { get; set; }
    public string Justificacion { get; set; } = string.Empty;
}