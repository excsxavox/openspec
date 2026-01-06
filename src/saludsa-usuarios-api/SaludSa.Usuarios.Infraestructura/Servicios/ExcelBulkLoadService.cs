using ClosedXML.Excel;
using Microsoft.Extensions.Logging;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Validaciones;
using System.Text.Json;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

/// <summary>
/// Servicio para leer y procesar archivos Excel de carga masiva
/// </summary>
public class ExcelBulkLoadService
{
    private readonly ILogger<ExcelBulkLoadService> _logger;
    private readonly IValidacionHandler _validacionHandler;

    public ExcelBulkLoadService(
        ILogger<ExcelBulkLoadService> logger,
        IValidacionHandler validacionHandler)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _validacionHandler = validacionHandler ?? throw new ArgumentNullException(nameof(validacionHandler));
    }

    /// <summary>
    /// Lee el archivo Excel desde Blob Storage y extrae las filas de la hoja 3
    /// </summary>
    public async Task<List<FilaCargaMasivaDto>> LeerExcelAsync(
        Stream excelStream,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var workbook = new XLWorkbook(excelStream);
            
            // Obtener hoja 3 (índice 2, ya que es 0-based)
            var worksheet = workbook.Worksheets.ElementAtOrDefault(2);
            if (worksheet == null)
            {
                throw new InvalidOperationException("El archivo Excel debe tener al menos 3 hojas");
            }

            var filas = new List<FilaCargaMasivaDto>();
            var numeroFila = 7; // Empezar desde la fila 7 (después de los headers en fila 6)

            // Buscar la fila de headers (debe contener "NOMBRES*")
            int filaHeader = 0;
            var lastRowUsed = worksheet.LastRowUsed();
            var maxRow = lastRowUsed?.RowNumber() ?? 0;
            for (int i = 1; i <= maxRow; i++)
            {
                var cellValue = worksheet.Cell(i, 2).GetString(); // Columna B
                if (cellValue.Contains("NOMBRES", StringComparison.OrdinalIgnoreCase))
                {
                    filaHeader = i;
                    break;
                }
            }

            if (filaHeader == 0)
            {
                throw new InvalidOperationException("No se encontró la fila de headers en el Excel");
            }

            numeroFila = filaHeader + 1; // Empezar después de los headers

            // Leer filas de datos
            var ultimaFila = worksheet.LastRowUsed()?.RowNumber() ?? filaHeader + 1;
            for (int fila = numeroFila; fila <= ultimaFila; fila++)
            {
                var nombres = worksheet.Cell(fila, 2).GetString().Trim(); // Columna B
                var apellidos = worksheet.Cell(fila, 3).GetString().Trim(); // Columna C
                var tipoIdentificacion = worksheet.Cell(fila, 4).GetString().Trim(); // Columna D
                var identificacion = worksheet.Cell(fila, 5).GetString().Trim(); // Columna E
                var email = worksheet.Cell(fila, 6).GetString().Trim(); // Columna F
                var codUsuario = worksheet.Cell(fila, 7).GetString().Trim(); // Columna G
                var codPerfil = worksheet.Cell(fila, 8).GetString().Trim(); // Columna H
                var jerarquia = worksheet.Cell(fila, 9).GetString().Trim(); // Columna I
                var codZon1 = worksheet.Cell(fila, 10).GetString().Trim(); // Columna J
                var codZon2 = worksheet.Cell(fila, 11).GetString().Trim(); // Columna K
                var codZon3 = worksheet.Cell(fila, 12).GetString().Trim(); // Columna L
                var codZon4 = worksheet.Cell(fila, 13).GetString().Trim(); // Columna M

                // Si la fila está completamente vacía, saltarla
                if (string.IsNullOrWhiteSpace(nombres) && 
                    string.IsNullOrWhiteSpace(apellidos) && 
                    string.IsNullOrWhiteSpace(identificacion))
                {
                    continue;
                }

                var filaDto = new FilaCargaMasivaDto(
                    NumeroFila: fila,
                    Nombres: nombres,
                    Apellidos: apellidos,
                    TipoIdentificacion: tipoIdentificacion,
                    Identificacion: identificacion,
                    Email: email,
                    CodUsuario: codUsuario,
                    CodPerfil: codPerfil,
                    Jerarquia: jerarquia,
                    CodZonificacionNivel1: codZon1,
                    CodZonificacionNivel2: codZon2,
                    CodZonificacionNivel3: codZon3,
                    CodZonificacionNivel4: codZon4
                );

                filas.Add(filaDto);
            }

            _logger.LogInformation("Leídas {Count} filas del Excel", filas.Count);
            return filas;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al leer el archivo Excel");
            throw;
        }
    }

    /// <summary>
    /// Valida todas las filas usando Chain of Responsibility
    /// </summary>
    public List<ResultadoValidacionFila> ValidarFilas(List<FilaCargaMasivaDto> filas)
    {
        var resultados = new List<ResultadoValidacionFila>();

        foreach (var fila in filas)
        {
            var erroresIniciales = new List<string>();
            var resultado = _validacionHandler.Validar(fila, erroresIniciales);
            resultados.Add(resultado);
        }

        return resultados;
    }
}