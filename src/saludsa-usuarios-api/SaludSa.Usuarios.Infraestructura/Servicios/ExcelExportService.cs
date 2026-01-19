using ClosedXML.Excel;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

/// <summary>
/// Servicio para exportar usuarios a Excel
/// </summary>
public class ExcelExportService
{
    private readonly ILoggerPort _loggerEventGrid;

    public ExcelExportService(ILoggerPort loggerEventGrid)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Genera un archivo Excel con la lista de usuarios
    /// </summary>
    /// <param name="usuarios">Lista de usuarios a exportar</param>
    /// <returns>Stream con el contenido del archivo Excel</returns>
    public byte[] ExportarUsuarios(List<UsuarioListadoRespuesta> usuarios)
    {
        try
        {
            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Usuarios");

            // Configurar encabezados
            var headers = new[]
            {
                "Secuencial",
                "Nombres",
                "Apellidos",
                "Identificación",
                "Correo",
                "Estado",
                "Perfil"
            };

            // Escribir encabezados en la fila 1
            for (int i = 0; i < headers.Length; i++)
            {
                var cell = worksheet.Cell(1, i + 1);
                cell.Value = headers[i];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#4472C4");
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.OutsideBorderColor = XLColor.Black;
            }

            // Ajustar altura de la fila de encabezados
            worksheet.Row(1).Height = 25;

            // Escribir datos
            for (int i = 0; i < usuarios.Count; i++)
            {
                var usuario = usuarios[i];
                var rowNumber = i + 2; // Empezar desde la fila 2

                worksheet.Cell(rowNumber, 1).Value = usuario.SecuencialUsuario;
                worksheet.Cell(rowNumber, 2).Value = usuario.Nombres;
                worksheet.Cell(rowNumber, 3).Value = usuario.Apellidos;
                worksheet.Cell(rowNumber, 4).Value = usuario.Identificacion;
                worksheet.Cell(rowNumber, 5).Value = usuario.Correo;
                worksheet.Cell(rowNumber, 6).Value = usuario.Estado;
                worksheet.Cell(rowNumber, 7).Value = usuario.Perfil ?? string.Empty;

                // Aplicar bordes a todas las celdas
                for (int col = 1; col <= headers.Length; col++)
                {
                    var cell = worksheet.Cell(rowNumber, col);
                    cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    cell.Style.Border.OutsideBorderColor = XLColor.Black;
                }
            }

            // Ajustar ancho de columnas automáticamente
            worksheet.Columns().AdjustToContents();

            // Agregar un poco de padding adicional a las columnas
            foreach (var column in worksheet.ColumnsUsed())
            {
                column.Width += 2;
            }

            // Convertir a array de bytes
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al generar el archivo Excel", ex);
            return Array.Empty<byte>();
        }
    }
}
