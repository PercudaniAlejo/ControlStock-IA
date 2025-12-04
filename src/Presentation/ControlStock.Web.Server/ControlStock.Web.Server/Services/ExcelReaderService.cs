using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using ControlStock.Web.Server.Models.Excel;
using ControlStock.Web.Server.Services.Interfaces;

namespace ControlStock.Web.Server.Services;

public class ExcelReaderService : IExcelReaderService
{
    private readonly ILogger<ExcelReaderService> _logger;

    public ExcelReaderService(ILogger<ExcelReaderService> logger)
    {
        _logger = logger;
    }

    public async Task<List<MaestroProducto>> ReadMaestroProductosAsync(string filePath)
    {
        return await Task.Run(() =>
        {
            var productos = new List<MaestroProducto>();
            
            using (SpreadsheetDocument document = SpreadsheetDocument.Open(filePath, false))
            {
                WorkbookPart workbookPart = document.WorkbookPart!;
                Sheet sheet = workbookPart.Workbook.Descendants<Sheet>()
                    .FirstOrDefault(s => s.Name == "Maestro_Productos")!;

                if (sheet == null)
                    throw new Exception("No se encontró la pestaña 'Maestro_Productos'");

                WorksheetPart worksheetPart = (WorksheetPart)workbookPart.GetPartById(sheet.Id!);
                SheetData sheetData = worksheetPart.Worksheet.Elements<SheetData>().First();

                var rows = sheetData.Elements<Row>().Skip(1);

                foreach (var row in rows)
                {
                    var cells = row.Elements<Cell>().ToList();
                    if (cells.Count < 5) continue;

                    productos.Add(new MaestroProducto
                    {
                        IdProducto = GetCellValue(cells[0], workbookPart),
                        Nombre = GetCellValue(cells[1], workbookPart),
                        Categoria = GetCellValue(cells[2], workbookPart),
                        Proveedor = GetCellValue(cells[3], workbookPart),
                        CostoUnitario = decimal.TryParse(GetCellValue(cells[4], workbookPart), out var costo) ? costo : 0
                    });
                }
            }

            return productos;
        });
    }

    public async Task<List<StockActual>> ReadStockActualAsync(string filePath)
    {
        return await Task.Run(() =>
        {
            var stocks = new List<StockActual>();
            
            using (SpreadsheetDocument document = SpreadsheetDocument.Open(filePath, false))
            {
                WorkbookPart workbookPart = document.WorkbookPart!;
                Sheet sheet = workbookPart.Workbook.Descendants<Sheet>()
                    .FirstOrDefault(s => s.Name == "Stock_Actual")!;

                if (sheet == null)
                    throw new Exception("No se encontró la pestaña 'Stock_Actual'");

                WorksheetPart worksheetPart = (WorksheetPart)workbookPart.GetPartById(sheet.Id!);
                SheetData sheetData = worksheetPart.Worksheet.Elements<SheetData>().First();

                var rows = sheetData.Elements<Row>().Skip(1);

                foreach (var row in rows)
                {
                    var cells = row.Elements<Cell>().ToList();
                    if (cells.Count < 5) continue;

                    stocks.Add(new StockActual
                    {
                        IdProducto = GetCellValue(cells[0], workbookPart),
                        StockFisico = int.TryParse(GetCellValue(cells[1], workbookPart), out var sf) ? sf : 0,
                        StockSeguridad = int.TryParse(GetCellValue(cells[2], workbookPart), out var ss) ? ss : 0,
                        PuntoReorden = int.TryParse(GetCellValue(cells[3], workbookPart), out var pr) ? pr : 0,
                        LeadTimeDias = int.TryParse(GetCellValue(cells[4], workbookPart), out var lt) ? lt : 0
                    });
                }
            }

            return stocks;
        });
    }

    public async Task<List<HistorialVenta>> ReadHistorialVentasAsync(string filePath)
    {
        return await Task.Run(() =>
        {
            var ventas = new List<HistorialVenta>();
            
            using (SpreadsheetDocument document = SpreadsheetDocument.Open(filePath, false))
            {
                WorkbookPart workbookPart = document.WorkbookPart!;
                Sheet sheet = workbookPart.Workbook.Descendants<Sheet>()
                    .FirstOrDefault(s => s.Name == "Historial_Ventas")!;

                if (sheet == null)
                    throw new Exception("No se encontró la pestaña 'Historial_Ventas'");

                WorksheetPart worksheetPart = (WorksheetPart)workbookPart.GetPartById(sheet.Id!);
                SheetData sheetData = worksheetPart.Worksheet.Elements<SheetData>().First();

                var rows = sheetData.Elements<Row>().Skip(1);

                foreach (var row in rows)
                {
                    var cells = row.Elements<Cell>().ToList();
                    if (cells.Count < 3) continue;

                    ventas.Add(new HistorialVenta
                    {
                        IdProducto = GetCellValue(cells[0], workbookPart),
                        Fecha = DateTime.TryParse(GetCellValue(cells[1], workbookPart), out var fecha) ? fecha : DateTime.MinValue,
                        Cantidad = int.TryParse(GetCellValue(cells[2], workbookPart), out var cant) ? cant : 0
                    });
                }
            }

            return ventas;
        });
    }

    public async Task<List<VentaMensual>> AggregateVentasByMonthAsync(List<HistorialVenta> ventas)
    {
        return await Task.Run(() =>
        {
            return ventas
                .GroupBy(v => new
                {
                    v.IdProducto,
                    Year = v.Fecha.Year,
                    Month = v.Fecha.Month
                })
                .Select(g => new VentaMensual
                {
                    IdProducto = g.Key.IdProducto,
                    Fecha = new DateTime(g.Key.Year, g.Key.Month, 1),
                    Cantidad = g.Sum(v => v.Cantidad)
                })
                .OrderBy(v => v.IdProducto)
                .ThenBy(v => v.Fecha)
                .ToList();
        });
    }

    private string GetCellValue(Cell cell, WorkbookPart workbookPart)
    {
        if (cell == null || cell.CellValue == null)
            return string.Empty;

        string value = cell.CellValue.InnerText;

        if (cell.DataType != null && cell.DataType.Value == CellValues.SharedString)
        {
            return workbookPart.SharedStringTablePart!.SharedStringTable
                .Elements<SharedStringItem>()
                .ElementAt(int.Parse(value))
                .InnerText;
        }

        return value;
    }
}