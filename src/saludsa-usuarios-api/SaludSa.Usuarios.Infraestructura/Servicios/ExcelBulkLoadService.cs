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
        HashSet<string>? tiposZonaDisponibles = null,
        HashSet<string>? nombresZonaDisponibles = null,
        Dictionary<string, JerarquiaLugarDto>? lugaresPorCodigo = null,
        Dictionary<string, int>? nivelesPorTipoZona = null,
        Dictionary<string, int>? nivelesPorNombreZona = null,
        HashSet<string>? tiposIdentificacionValidos = null)
    {
        var (emailsPorFila, cedulasPorFila) = DetectarDuplicados(filas);
        var handlerDuplicados = new ValidacionDuplicadosHandler(emailsPorFila, cedulasPorFila);
        var handlerPrincipal = ConstruirCadenaValidacion(
            handlerDuplicados,
            tiposIdentificacionValidos,
            tiposZonaDisponibles,
            nombresZonaDisponibles,
            lugaresPorCodigo,
            nivelesPorTipoZona,
            nivelesPorNombreZona);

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
        HashSet<string>? tiposZonaDisponibles,
        HashSet<string>? nombresZonaDisponibles,
        Dictionary<string, JerarquiaLugarDto>? lugaresPorCodigo,
        Dictionary<string, int>? nivelesPorTipoZona,
        Dictionary<string, int>? nivelesPorNombreZona)
    {
        var handler1 = new ValidacionCamposRequeridosHandler();
        var handler2 = new ValidacionDigitosCedulaHandler();
        var handler3 = new ValidacionEmailHandler();
        var handler4 = new ValidacionCatalogosHandler();

        handlerDuplicados.SetNext(handler1).SetNext(handler2).SetNext(handler3).SetNext(handler4);

        IValidacionHandler ultimoHandler = handler4;

        ultimoHandler = AgregarHandlerTipoIdentificacionSiExiste(ultimoHandler, tiposIdentificacionValidos);
        ultimoHandler = AgregarHandlerJerarquiaSiExiste(ultimoHandler, tiposZonaDisponibles, nombresZonaDisponibles);
        AgregarHandlerZonificacionSiExiste(ultimoHandler, lugaresPorCodigo, nivelesPorTipoZona, nivelesPorNombreZona);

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
        HashSet<string>? tiposZonaDisponibles,
        HashSet<string>? nombresZonaDisponibles)
    {
        if (tiposZonaDisponibles == null || nombresZonaDisponibles == null)
            return ultimoHandler;

        if (tiposZonaDisponibles.Count == 0 && nombresZonaDisponibles.Count == 0)
            return ultimoHandler;

        var handlerJerarquia = new ValidacionJerarquiaZonaHandler(tiposZonaDisponibles, nombresZonaDisponibles);
        ultimoHandler.SetNext(handlerJerarquia);
        return handlerJerarquia;
    }

    private static void AgregarHandlerZonificacionSiExiste(
        IValidacionHandler ultimoHandler,
        Dictionary<string, JerarquiaLugarDto>? lugaresPorCodigo,
        Dictionary<string, int>? nivelesPorTipoZona,
        Dictionary<string, int>? nivelesPorNombreZona)
    {
        if (lugaresPorCodigo == null || lugaresPorCodigo.Count == 0)
            return;

        var handlerZonificacion = new ValidacionZonificacionLugaresHandler(
            lugaresPorCodigo,
            nivelesPorTipoZona ?? new Dictionary<string, int>(),
            nivelesPorNombreZona ?? new Dictionary<string, int>());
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
    // SonarQube: Mantener IValidacionHandler es la decisión arquitectónica correcta para el patrón Chain of Responsibility
    private static List<ResultadoValidacionFila> ValidarTodasLasFilas(
        List<FilaCargaMasivaDto> filas,
        IValidacionHandler handlerPrincipal) // NOSONAR: Mantener interfaz para flexibilidad del patrón Chain of Responsibility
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