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
    /// el formato "COD.{nombre jerarquía} (ver catálogo)" (ej: COD. PROVINCIA*, COD. CIUDAD, COD. ZONA/SUCURSAL).
    /// Devuelve índices de columna y el texto del header de cada una (en orden).
    /// </summary>
    private static (List<int> Columnas, List<string> Headers) DetectarColumnasZonificacion(IXLWorksheet worksheet, int filaHeader)
    {
        var columnasZonificacion = new List<int>();
        var headers = new List<string>();
        var lastColumnUsed = worksheet.LastColumnUsed();
        var maxColumn = lastColumnUsed?.ColumnNumber() ?? 0;

        for (int columna = 9; columna <= maxColumn; columna++)
        {
            var headerValue = worksheet.Cell(filaHeader, columna).GetString().Trim();

            if (string.IsNullOrWhiteSpace(headerValue))
            {
                continue;
            }

            var esColumnaJerarquia = headerValue.Contains("COD.", StringComparison.OrdinalIgnoreCase) &&
                (headerValue.Contains("(ver catálogo)", StringComparison.OrdinalIgnoreCase) ||
                 headerValue.Contains("(ver catalogo)", StringComparison.OrdinalIgnoreCase));

            if (esColumnaJerarquia)
            {
                columnasZonificacion.Add(columna);
                headers.Add(headerValue);
            }
        }

        return (columnasZonificacion, headers);
    }

    /// <summary>
    /// Detecta columnas de zonificación por tipos de zona de la jerarquía (ej. PROVINCIA, CIUDAD, ZONA/SUCURSAL).
    /// Busca en orden: para cada tipo encuentra la primera columna cuyo header contenga ese tipo (case-insensitive).
    /// Devuelve índices de columna y headers en el orden esperado por la plantilla.
    /// </summary>
    private static (List<int> Columnas, List<string> Headers) DetectarColumnasZonificacionPorTipos(
        IXLWorksheet worksheet,
        int filaHeader,
        List<string> tiposZonaPorNivel)
    {
        var columnasZonificacion = new List<int>();
        var headers = new List<string>();
        var lastColumnUsed = worksheet.LastColumnUsed();
        var maxColumn = lastColumnUsed?.ColumnNumber() ?? 0;
        var columnaInicio = 9;

        foreach (var tipoZona in tiposZonaPorNivel)
        {
            if (string.IsNullOrWhiteSpace(tipoZona))
            {
                continue;
            }

            var tipoNormalizado = tipoZona.Trim();
            var encontrada = false;

            for (int columna = columnaInicio; columna <= maxColumn; columna++)
            {
                var headerValue = worksheet.Cell(filaHeader, columna).GetString().Trim();

                if (!string.IsNullOrWhiteSpace(headerValue) &&
                    headerValue.Contains(tipoNormalizado, StringComparison.OrdinalIgnoreCase))
                {
                    columnasZonificacion.Add(columna);
                    headers.Add(headerValue);
                    columnaInicio = columna + 1;
                    encontrada = true;
                    break;
                }
            }

            if (!encontrada)
            {
                break;
            }
        }

        return (columnasZonificacion, headers);
    }

    /// <summary>
    /// Lee el archivo Excel y extrae las filas de la hoja 3.
    /// Si se proporciona <paramref name="tiposZonaPorNivel"/>, detecta columnas de zonificación por tipo (ej. PROVINCIA, CIUDAD)
    /// y devuelve los headers encontrados para validar que concuerden con la jerarquía de la compañía.
    /// </summary>
    /// <param name="excelStream">Stream del archivo Excel.</param>
    /// <param name="tiposZonaPorNivel">Tipos de zona por nivel de la compañía (opcional). Si se envía, se detectan columnas por coincidencia de nombre.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista de filas y lista de headers de zonificación (en orden) para validación.</returns>
    public async Task<(List<FilaCargaMasivaDto> Filas, List<string> HeadersZonificacion)> LeerExcelAsync(
        Stream excelStream,
        List<string>? tiposZonaPorNivel = null,
        CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask.ConfigureAwait(false);

        try
        {
            using var workbook = new XLWorkbook(excelStream);
            var worksheet = ObtenerHojaTres(workbook);
            var filaHeader = BuscarFilaHeaders(worksheet);

            List<int> columnasZonificacion;
            List<string> headersZonificacion;

            if (tiposZonaPorNivel != null && tiposZonaPorNivel.Count > 0)
            {
                (columnasZonificacion, headersZonificacion) = DetectarColumnasZonificacionPorTipos(worksheet, filaHeader, tiposZonaPorNivel);

                if (columnasZonificacion.Count == 0)
                {
                    _logger.LogWarning("No se encontraron columnas de zonificación que coincidan con la jerarquía de la compañía. Tipos esperados: {Tipos}", string.Join(", ", tiposZonaPorNivel));
                }
            }
            else
            {
                (columnasZonificacion, headersZonificacion) = DetectarColumnasZonificacion(worksheet, filaHeader);

                if (columnasZonificacion.Count == 0)
                {
                    _logger.LogWarning("No se encontraron columnas de zonificación en el Excel. Se esperan headers con formato 'COD.{{nombre jerarquía}} (ver catálogo)' (ej: COD. PROVINCIA*, COD. CIUDAD, COD. ZONA/SUCURSAL).");
                }
            }

            var filas = LeerFilasDatos(worksheet, filaHeader, columnasZonificacion);
            return (filas, headersZonificacion);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al leer el archivo Excel");
            throw new InvalidOperationException("Error al leer y procesar el archivo Excel. Verifique que el archivo tenga el formato correcto con al menos 3 hojas y que la hoja 3 contenga la estructura esperada. Ver excepción interna para más detalles.", ex);
        }
    }

    private static IXLWorksheet ObtenerHojaTres(XLWorkbook workbook)
    {
        var worksheet = workbook.Worksheets.ElementAtOrDefault(2);
        if (worksheet == null)
        {
            throw new InvalidOperationException("El archivo Excel debe tener al menos 3 hojas");
        }
        return worksheet;
    }

    private static int BuscarFilaHeaders(IXLWorksheet worksheet)
    {
        var lastRowUsed = worksheet.LastRowUsed();
        var maxRow = lastRowUsed?.RowNumber() ?? 0;
        
        for (int i = 1; i <= maxRow; i++)
        {
            var cellValue = worksheet.Cell(i, 2).GetString(); // Columna B
            if (cellValue.Contains("NOMBRES", StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        throw new InvalidOperationException("No se encontró la fila de headers en el Excel");
    }

    private static List<FilaCargaMasivaDto> LeerFilasDatos(
        IXLWorksheet worksheet,
        int filaHeader,
        List<int> columnasZonificacion)
    {
        var filas = new List<FilaCargaMasivaDto>();
        var numeroFila = filaHeader + 1;
        var ultimaFila = worksheet.LastRowUsed()?.RowNumber() ?? filaHeader + 1;

        for (int fila = numeroFila; fila <= ultimaFila; fila++)
        {
            var filaDto = LeerFilaDatos(worksheet, fila, columnasZonificacion);
            if (filaDto != null)
            {
                filas.Add(filaDto);
            }
        }

        return filas;
    }

    private static FilaCargaMasivaDto? LeerFilaDatos(
        IXLWorksheet worksheet,
        int fila,
        List<int> columnasZonificacion)
    {
        var nombres = worksheet.Cell(fila, 2).GetString().Trim(); // Columna B
        var apellidos = worksheet.Cell(fila, 3).GetString().Trim(); // Columna C
        var identificacion = worksheet.Cell(fila, 5).GetString().Trim(); // Columna E

        // Si la fila está completamente vacía, saltarla
        if (string.IsNullOrWhiteSpace(nombres) && 
            string.IsNullOrWhiteSpace(apellidos) && 
            string.IsNullOrWhiteSpace(identificacion))
        {
            return null;
        }

        var tipoIdentificacion = worksheet.Cell(fila, 4).GetString().Trim(); // Columna D
        var email = worksheet.Cell(fila, 6).GetString().Trim(); // Columna F
        var codUsuario = worksheet.Cell(fila, 7).GetString().Trim(); // Columna G
        var idPerfil = LeerGuidDeCelda(worksheet, fila, 8);
        var idJerarquia = LeerGuidDeCelda(worksheet, fila, 9);
        var idsLugares = LeerIdsLugares(worksheet, fila, columnasZonificacion);

        return new FilaCargaMasivaDto(
            NumeroFila: fila,
            Nombres: nombres,
            Apellidos: apellidos,
            TipoIdentificacion: tipoIdentificacion,
            Identificacion: identificacion,
            Email: email,
            CodUsuario: codUsuario,
            IdPerfil: idPerfil,
            IdJerarquia: idJerarquia,
            IdsLugares: idsLugares
        );
    }

    private static Guid? LeerGuidDeCelda(IXLWorksheet worksheet, int fila, int columna)
    {
        var valorStr = worksheet.Cell(fila, columna).GetString().Trim();
        if (!string.IsNullOrWhiteSpace(valorStr) && Guid.TryParse(valorStr, out var guidParsed))
        {
            return guidParsed;
        }
        return null;
    }

    /// <summary>
    /// Lee los IDs de lugares (GUIDs) de las columnas de zonificación
    /// </summary>
    private static List<Guid> LeerIdsLugares(
        IXLWorksheet worksheet,
        int fila,
        List<int> columnasZonificacion)
    {
        var idsLugares = new List<Guid>();
        foreach (var columnaZonificacion in columnasZonificacion)
        {
            var idLugar = LeerGuidDeCelda(worksheet, fila, columnaZonificacion);
            if (idLugar.HasValue)
            {
                idsLugares.Add(idLugar.Value);
            }
        }
        return idsLugares;
    }

    /// <summary>
    /// Valida todas las filas usando Chain of Responsibility
    /// Primero detecta duplicados de email y cédula, luego aplica validaciones individuales
    /// </summary>
    public static List<ResultadoValidacionFila> ValidarFilas(
        List<FilaCargaMasivaDto> filas,
        Dictionary<Guid, int>? nivelesPorIdZona = null,
        Dictionary<Guid, JerarquiaLugarDto>? lugaresPorId = null,
        HashSet<string>? tiposIdentificacionValidos = null)
    {
        var (emailsPorFila, cedulasPorFila) = DetectarDuplicados(filas);
        var handlerDuplicados = new ValidacionDuplicadosHandler(emailsPorFila, cedulasPorFila);
        var handlerPrincipal = ConstruirCadenaValidacion(
            handlerDuplicados,
            tiposIdentificacionValidos,
            nivelesPorIdZona,
            lugaresPorId);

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
        Dictionary<Guid, JerarquiaLugarDto>? lugaresPorId)
    {
        // Determinar si hay zonas y lugares disponibles para hacer opcionales esos campos si no existen
        var tieneZonasDisponibles = nivelesPorIdZona != null && nivelesPorIdZona.Count > 0;
        var tieneLugaresDisponibles = lugaresPorId != null && lugaresPorId.Count > 0;
        
        var handler1 = new ValidacionCamposRequeridosHandler(tieneZonasDisponibles, tieneLugaresDisponibles);
        var handlerCaracteres = new ValidacionCaracteresEspecialesHandler();
        var handler2 = new ValidacionDigitosCedulaHandler();
        var handler3 = new ValidacionEmailHandler();
        var handler4 = new ValidacionCatalogosHandler();

        handlerDuplicados.SetNext(handler1).SetNext(handlerCaracteres).SetNext(handler2).SetNext(handler3).SetNext(handler4);

        IValidacionHandler ultimoHandler = handler4;

        ultimoHandler = AgregarHandlerTipoIdentificacionSiExiste(ultimoHandler, tiposIdentificacionValidos);
        ultimoHandler = AgregarHandlerJerarquiaSiExiste(ultimoHandler, nivelesPorIdZona);
        AgregarHandlerZonificacionSiExiste(ultimoHandler, lugaresPorId, nivelesPorIdZona);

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
        Dictionary<Guid, JerarquiaLugarDto>? lugaresPorId,
        Dictionary<Guid, int>? nivelesPorIdZona)
    {
        if (lugaresPorId == null || lugaresPorId.Count == 0)
            return;

        if (nivelesPorIdZona == null || nivelesPorIdZona.Count == 0)
            return;

        var handlerZonificacion = new ValidacionZonificacionLugaresHandler(
            lugaresPorId,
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