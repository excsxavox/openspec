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
    /// Detecta dinámicamente las columnas de zonificación buscando en la fila de headers
    /// columnas que contengan "ZONIFICACIÓN" o "NIVEL" en su nombre
    /// </summary>
    private static List<int> DetectarColumnasZonificacion(IXLWorksheet worksheet, int filaHeader)
    {
        var columnasZonificacion = new List<int>();
        var lastColumnUsed = worksheet.LastColumnUsed();
        var maxColumn = lastColumnUsed?.ColumnNumber() ?? 0;

        // Buscar desde la columna I (9) en adelante, ya que las columnas A-H son campos fijos
        for (int columna = 9; columna <= maxColumn; columna++)
        {
            var headerValue = worksheet.Cell(filaHeader, columna).GetString().Trim();
            
            // Buscar columnas que contengan "ZONIFICACIÓN" o "NIVEL" (case-insensitive)
            if (!string.IsNullOrWhiteSpace(headerValue) &&
                (headerValue.Contains("ZONIFICACIÓN", StringComparison.OrdinalIgnoreCase) ||
                 headerValue.Contains("ZONIFICACION", StringComparison.OrdinalIgnoreCase) ||
                 headerValue.Contains("NIVEL", StringComparison.OrdinalIgnoreCase)))
            {
                columnasZonificacion.Add(columna);
            }
        }

        // Ordenar las columnas para mantener el orden de izquierda a derecha
        columnasZonificacion.Sort();
        
        return columnasZonificacion;
    }

    /// <summary>
    /// Detecta dinámicamente las columnas de zonificación buscando en la fila de headers
    /// columnas que contengan "ZONIFICACIÓN" o "NIVEL" en su nombre
    /// </summary>
    private static List<int> DetectarColumnasZonificacion(IXLWorksheet worksheet, int filaHeader)
    {
        var columnasZonificacion = new List<int>();
        var lastColumnUsed = worksheet.LastColumnUsed();
        var maxColumn = lastColumnUsed?.ColumnNumber() ?? 0;

        // Buscar desde la columna I (9) en adelante, ya que las columnas A-H son campos fijos
        for (int columna = 9; columna <= maxColumn; columna++)
        {
            var headerValue = worksheet.Cell(filaHeader, columna).GetString().Trim();
            
            // Buscar columnas que contengan "ZONIFICACIÓN" o "NIVEL" (case-insensitive)
            if (!string.IsNullOrWhiteSpace(headerValue) &&
                (headerValue.Contains("ZONIFICACIÓN", StringComparison.OrdinalIgnoreCase) ||
                 headerValue.Contains("ZONIFICACION", StringComparison.OrdinalIgnoreCase) ||
                 headerValue.Contains("NIVEL", StringComparison.OrdinalIgnoreCase)))
            {
                columnasZonificacion.Add(columna);
            }
        }

        // Ordenar las columnas para mantener el orden de izquierda a derecha
        columnasZonificacion.Sort();
        
        return columnasZonificacion;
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

            // Detectar dinámicamente las columnas de zonificación buscando en la fila de headers
            var columnasZonificacion = DetectarColumnasZonificacion(worksheet, filaHeader);
            
            if (columnasZonificacion.Count == 0)
            {
                _logger.LogWarning("No se encontraron columnas de zonificación en el Excel. Se esperan columnas que contengan 'ZONIFICACIÓN' o 'NIVEL' en el header.");
            }

            var numeroFila = filaHeader + 1; // Empezar después de los headers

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
                
                // Leer GUID de jerarquía (columna I - columna 9)
                var jerarquiaStr = worksheet.Cell(fila, 9).GetString().Trim(); // Columna I
                Guid? idJerarquia = null;
                if (!string.IsNullOrWhiteSpace(jerarquiaStr) && Guid.TryParse(jerarquiaStr, out var guidJerarquia))
                {
                    idJerarquia = guidJerarquia;
                }

                // Leer dinámicamente todas las columnas de zonificación (códigos, no GUIDs)
                var codigosZonificacion = new List<string>();
                foreach (var columnaZonificacion in columnasZonificacion)
                {
                    var codigoZonificacion = worksheet.Cell(fila, columnaZonificacion).GetString().Trim();
                    if (!string.IsNullOrWhiteSpace(codigoZonificacion))
                    {
                        codigosZonificacion.Add(codigoZonificacion);
                    }
                }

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
                    IdJerarquia: idJerarquia,
                    CodigosZonificacion: codigosZonificacion
                );

                filas.Add(filaDto);
            }

            return filas;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al leer el archivo Excel");
            throw new InvalidOperationException("Error al leer y procesar el archivo Excel. Verifique que el archivo tenga el formato correcto con al menos 3 hojas y que la hoja 3 contenga la estructura esperada. Ver excepción interna para más detalles.", ex);
        }
    }

    /// <summary>
    /// Valida todas las filas usando Chain of Responsibility
    /// Primero detecta duplicados de email y cédula, luego aplica validaciones individuales
    /// </summary>
    public static List<ResultadoValidacionFila> ValidarFilas(
        List<FilaCargaMasivaDto> filas,
        Dictionary<Guid, int>? nivelesPorIdZona = null,
        Dictionary<string, JerarquiaLugarDto>? lugaresPorCodigo = null,
        HashSet<string>? tiposIdentificacionValidos = null)
    {
        var (emailsPorFila, cedulasPorFila) = DetectarDuplicados(filas);
        var handlerDuplicados = new ValidacionDuplicadosHandler(emailsPorFila, cedulasPorFila);
        var handlerPrincipal = ConstruirCadenaValidacion(
            handlerDuplicados,
            tiposIdentificacionValidos,
            nivelesPorIdZona,
            lugaresPorCodigo);

        return ValidarTodasLasFilas(filas, handlerPrincipal);
    }

    private static (Dictionary<string, List<int>> emailsPorFila, Dictionary<string, List<int>> cedulasPorFila) DetectarDuplicados(
        List<FilaCargaMasivaDto> filas)
    {
        var emailsPorFila = new Dictionary<string, List<int>>(StringComparer.OrdinalIgnoreCase);
        var cedulasPorFila = new Dictionary<string, List<int>>();

        foreach (var fila in filas)
        {
            AgregarEmailSiExiste(fila, emailsPorFila);
            AgregarCedulaSiExiste(fila, cedulasPorFila);
        }

        return (emailsPorFila, cedulasPorFila);
    }

    private static void AgregarEmailSiExiste(FilaCargaMasivaDto fila, Dictionary<string, List<int>> emailsPorFila)
    {
        if (string.IsNullOrWhiteSpace(fila.Email))
            return;

        var emailNormalizado = fila.Email.Trim().ToLowerInvariant();
        if (!emailsPorFila.TryGetValue(emailNormalizado, out var listaFilas))
        {
            listaFilas = new List<int>();
            emailsPorFila[emailNormalizado] = listaFilas;
        }
        listaFilas.Add(fila.NumeroFila);
    }

    private static void AgregarCedulaSiExiste(FilaCargaMasivaDto fila, Dictionary<string, List<int>> cedulasPorFila)
    {
        if (string.IsNullOrWhiteSpace(fila.Identificacion))
            return;

        var identificacionNormalizada = fila.Identificacion.Trim();
        if (!cedulasPorFila.TryGetValue(identificacionNormalizada, out var listaFilas))
        {
            listaFilas = new List<int>();
            cedulasPorFila[identificacionNormalizada] = listaFilas;
        }
        listaFilas.Add(fila.NumeroFila);
    }

    private static ValidacionDuplicadosHandler ConstruirCadenaValidacion(
        ValidacionDuplicadosHandler handlerDuplicados,
        HashSet<string>? tiposIdentificacionValidos,
        Dictionary<Guid, int>? nivelesPorIdZona,
        Dictionary<string, JerarquiaLugarDto>? lugaresPorCodigo)
    {
        var handler1 = new ValidacionCamposRequeridosHandler();
        var handler2 = new ValidacionDigitosCedulaHandler();
        var handler3 = new ValidacionEmailHandler();
        var handler4 = new ValidacionCatalogosHandler();

        handlerDuplicados.SetNext(handler1).SetNext(handler2).SetNext(handler3).SetNext(handler4);

        IValidacionHandler ultimoHandler = handler4;

        ultimoHandler = AgregarHandlerTipoIdentificacionSiExiste(ultimoHandler, tiposIdentificacionValidos);
        ultimoHandler = AgregarHandlerJerarquiaSiExiste(ultimoHandler, nivelesPorIdZona);
        AgregarHandlerZonificacionSiExiste(ultimoHandler, lugaresPorCodigo, nivelesPorIdZona);

        return handlerDuplicados;
    }

    private static IValidacionHandler AgregarHandlerTipoIdentificacionSiExiste(
        IValidacionHandler ultimoHandler,
        HashSet<string>? tiposIdentificacionValidos)
    {
        if (tiposIdentificacionValidos == null || tiposIdentificacionValidos.Count == 0)
            return ultimoHandler;

        var handlerTipoIdentificacion = new ValidacionTipoIdentificacionHandler(tiposIdentificacionValidos);
        ultimoHandler.SetNext(handlerTipoIdentificacion);
        return handlerTipoIdentificacion;
    }

    private static IValidacionHandler AgregarHandlerJerarquiaSiExiste(
        IValidacionHandler ultimoHandler,
        Dictionary<Guid, int>? nivelesPorIdZona)
    {
        if (nivelesPorIdZona == null || nivelesPorIdZona.Count == 0)
            return ultimoHandler;

        var handlerJerarquia = new ValidacionJerarquiaZonaHandler(nivelesPorIdZona);
        ultimoHandler.SetNext(handlerJerarquia);
        return handlerJerarquia;
    }

    private static void AgregarHandlerZonificacionSiExiste(
        IValidacionHandler ultimoHandler,
        Dictionary<string, JerarquiaLugarDto>? lugaresPorCodigo,
        Dictionary<Guid, int>? nivelesPorIdZona)
    {
        if (lugaresPorCodigo == null || lugaresPorCodigo.Count == 0)
            return;

        if (nivelesPorIdZona == null || nivelesPorIdZona.Count == 0)
            return;

        var handlerZonificacion = new ValidacionZonificacionLugaresHandler(
            lugaresPorCodigo,
            nivelesPorIdZona);
        ultimoHandler.SetNext(handlerZonificacion);
    }

    /// <summary>
    /// Valida todas las filas usando el handler principal de la cadena de responsabilidad.
    /// Usa IValidacionHandler para mantener la flexibilidad del patrón Chain of Responsibility.
    /// </summary>
    /// <remarks>
    /// SonarQube puede sugerir cambiar el tipo del parámetro a ValidacionDuplicadosHandler
    /// para mejorar el rendimiento. Sin embargo, mantener IValidacionHandler es la decisión
    /// arquitectónica correcta porque:
    /// 1. Respeta el principio de inversión de dependencias (DIP)
    /// 2. Mantiene la flexibilidad del patrón Chain of Responsibility
    /// 3. Permite que el método funcione con cualquier handler de la cadena
    /// 4. El overhead de virtual dispatch en C# es mínimo y no afecta significativamente el rendimiento
    /// 5. Facilita futuras refactorizaciones si cambia la estructura de la cadena
    /// </remarks>
#pragma warning disable CA1859 // Use concrete types when possible for improved performance
    private static List<ResultadoValidacionFila> ValidarTodasLasFilas(
        List<FilaCargaMasivaDto> filas,
        IValidacionHandler handlerPrincipal)
#pragma warning restore CA1859 // Use concrete types when possible for improved performance
    {
        var resultados = new List<ResultadoValidacionFila>();

        foreach (var fila in filas)
        {
            var erroresIniciales = new List<string>();
            var resultado = handlerPrincipal.Validar(fila, erroresIniciales);
            resultados.Add(resultado);
        }

        return resultados;
    }
}