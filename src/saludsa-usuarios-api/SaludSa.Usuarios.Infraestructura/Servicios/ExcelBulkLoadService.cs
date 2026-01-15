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

    public ExcelBulkLoadService(
        ILogger<ExcelBulkLoadService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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
                var idPerfilStr = worksheet.Cell(fila, 8).GetString().Trim(); // Columna H
                Guid? idPerfil = null;
                if (!string.IsNullOrWhiteSpace(idPerfilStr) && Guid.TryParse(idPerfilStr, out var guidParsed))
                {
                    idPerfil = guidParsed;
                }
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
                    IdPerfil: idPerfil,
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
    /// Primero detecta duplicados de email y cédula, luego aplica validaciones individuales
    /// </summary>
    public List<ResultadoValidacionFila> ValidarFilas(
        List<FilaCargaMasivaDto> filas,
        HashSet<string>? tiposZonaDisponibles = null,
        HashSet<string>? nombresZonaDisponibles = null,
        Dictionary<string, JerarquiaLugarDto>? lugaresPorCodigo = null,
        Dictionary<string, int>? nivelesPorTipoZona = null,
        Dictionary<string, int>? nivelesPorNombreZona = null,
        HashSet<string>? tiposIdentificacionValidos = null)
    {
        var resultados = new List<ResultadoValidacionFila>();

        // Paso 1: Detectar duplicados de email y cédula
        var emailsPorFila = new Dictionary<string, List<int>>(StringComparer.OrdinalIgnoreCase);
        var cedulasPorFila = new Dictionary<string, List<int>>();

        foreach (var fila in filas)
        {
            // Agrupar emails (case-insensitive)
            if (!string.IsNullOrWhiteSpace(fila.Email))
            {
                var emailNormalizado = fila.Email.Trim().ToLowerInvariant();
                if (!emailsPorFila.ContainsKey(emailNormalizado))
                {
                    emailsPorFila[emailNormalizado] = new List<int>();
                }
                emailsPorFila[emailNormalizado].Add(fila.NumeroFila);
            }

            // Agrupar cédulas
            if (!string.IsNullOrWhiteSpace(fila.Identificacion))
            {
                var identificacionNormalizada = fila.Identificacion.Trim();
                if (!cedulasPorFila.ContainsKey(identificacionNormalizada))
                {
                    cedulasPorFila[identificacionNormalizada] = new List<int>();
                }
                cedulasPorFila[identificacionNormalizada].Add(fila.NumeroFila);
            }
        }

        // Paso 2: Crear handler de duplicados y agregarlo a la cadena
        var handlerDuplicados = new ValidacionDuplicadosHandler(emailsPorFila, cedulasPorFila);
        
        // Construir cadena de validación con duplicados primero
        var handler1 = new ValidacionCamposRequeridosHandler();
        var handler2 = new ValidacionDigitosCedulaHandler();
        var handler3 = new ValidacionEmailHandler();
        var handler4 = new ValidacionCatalogosHandler();

        // Duplicados se valida primero, luego los demás
        handlerDuplicados.SetNext(handler1).SetNext(handler2).SetNext(handler3).SetNext(handler4);

        // Si hay tipos de identificación válidos, agregar el handler de validación de tipo de identificación
        IValidacionHandler ultimoHandler = handler4;
        if (tiposIdentificacionValidos != null && tiposIdentificacionValidos.Any())
        {
            var handlerTipoIdentificacion = new ValidacionTipoIdentificacionHandler(tiposIdentificacionValidos);
            ultimoHandler.SetNext(handlerTipoIdentificacion);
            ultimoHandler = handlerTipoIdentificacion;
        }

        // Si hay zonas disponibles, agregar el handler de validación de jerarquía
        if (tiposZonaDisponibles != null && nombresZonaDisponibles != null && 
            (tiposZonaDisponibles.Any() || nombresZonaDisponibles.Any()))
        {
            var handlerJerarquia = new ValidacionJerarquiaZonaHandler(tiposZonaDisponibles, nombresZonaDisponibles);
            ultimoHandler.SetNext(handlerJerarquia);
            ultimoHandler = handlerJerarquia;
        }

        // Si hay lugares disponibles, agregar el handler de validación de zonificación
        if (lugaresPorCodigo != null && lugaresPorCodigo.Any())
        {
            var handlerZonificacion = new ValidacionZonificacionLugaresHandler(
                lugaresPorCodigo,
                nivelesPorTipoZona ?? new Dictionary<string, int>(),
                nivelesPorNombreZona ?? new Dictionary<string, int>());
            ultimoHandler.SetNext(handlerZonificacion);
        }

        // Paso 3: Validar cada fila
        foreach (var fila in filas)
        {
            var erroresIniciales = new List<string>();
            var resultado = handlerDuplicados.Validar(fila, erroresIniciales);
            resultados.Add(resultado);
        }

        return resultados;
}
}