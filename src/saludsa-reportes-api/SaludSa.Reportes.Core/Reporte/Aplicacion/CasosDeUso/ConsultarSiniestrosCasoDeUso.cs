using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;

namespace Reportes.Aplicacion.CasosUso;

/// <summary>
/// Caso de uso para consultar siniestros con filtros (con o sin paginación).
/// Unifica la lógica en un solo método que determina automáticamente el tipo de respuesta.
/// </summary>
public class ConsultarSiniestrosCasoDeUso
{
    private const string GrupoEstadoTodos = "TODOS";
    private const string GrupoEstadoCerrados = "CERRADOS";
    private const string GrupoEstadoPendientes = "PENDIENTES";
    private const string GrupoEstadoPorNotificar = "POR NOTIFICAR";
    private const string GrupoEstadoPorNotificarAlternativo = "POR_NOTIFICAR";
    private const string TransaccionTodos = "Todos";

    private readonly ISiniestrosRepositorio _repositorio;
    private readonly ILogger<ConsultarSiniestrosCasoDeUso> _logger;

    public ConsultarSiniestrosCasoDeUso(
        ISiniestrosRepositorio repositorio,
        ILogger<ConsultarSiniestrosCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la consulta de siniestros. Determina automáticamente si debe ser paginada o no
    /// basado en los parámetros opcionales de paginación.
    /// </summary>
    /// <param name="request">Filtros de la consulta</param>
    /// <param name="pagina">Página solicitada (opcional, null si no hay paginación)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional, null si no hay paginación)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>RespuestaConsultaRepositorio que encapsula todos los datos necesarios para construir la respuesta API</returns>
    /// <exception cref="ArgumentException">Si las fechas son inválidas, la identificación del titular no cumple con los requisitos, o los filtros dependientes son inválidos</exception>
    public async Task<RespuestaConsultaRepositorio<ReporteSiniestrosItemDto>> EjecutarAsync(
        ReporteSiniestrosConsultaRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        // Validar y convertir fechas usando helper compartido (solo para validación)
        FechaHelper.ValidarFechaHastaObligatoria(request.FechaHasta, nameof(request));
        (_, _) = FechaHelper.ConvertirYValidarFechas(request.FechaDesde, request.FechaHasta);

        // Validar IdentificacionTitular (si se proporciona)
        ValidarIdentificacionTitular(request.IdentificacionTitular);

        // Validar filtros dependientes
        ValidarFiltrosDependientes(request.GrupoEstado, request.Transaccion, request.EstadoTransaccion);

        try
        {
            RespuestaConsultaRepositorio<ReporteSiniestrosItemDto> respuestaRepositorio;

            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                var (datos, totalRegistros) = await _repositorio.ConsultarSiniestrosAsync(
                    request,
                    pagina.Value,
                    tamanoPagina.Value,
                    cancellationToken);

                respuestaRepositorio = RespuestaConsultaRepositorio<ReporteSiniestrosItemDto>.ConPaginacion(
                    datos: datos,
                    totalRegistros: totalRegistros,
                    pagina: pagina.Value,
                    tamanoPagina: tamanoPagina.Value
                );
            }
            else
            {
                var requestExportar = new ReporteSiniestrosExportarRequest(
                    FechaHasta: request.FechaHasta,
                    FechaDesde: request.FechaDesde,  // Puede ser null
                    Sponsors: request.Sponsors,
                    GruposProducto: request.GruposProducto,
                    Productos: request.Productos,
                    Planes: request.Planes,
                    IdentificacionTitular: request.IdentificacionTitular,
                    NombreTitular: request.NombreTitular,
                    GrupoEstado: request.GrupoEstado,
                    Transaccion: request.Transaccion,
                    EstadoTransaccion: request.EstadoTransaccion
                )
                {
                    FiltrosDinamicos = request.FiltrosDinamicos
                };

                var datos = await _repositorio.ConsultarSiniestrosParaExportarAsync(
                    requestExportar,
                    cancellationToken
                );

                respuestaRepositorio = RespuestaConsultaRepositorio<ReporteSiniestrosItemDto>.SinPaginacion(datos);
            }

            return respuestaRepositorio;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar siniestros: {Mensaje}", ex.Message);
            throw new InvalidOperationException($"Error al consultar el reporte de siniestros: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Valida que la identificación del titular sea numérica y tenga exactamente 10 caracteres
    /// </summary>
    private static void ValidarIdentificacionTitular(string? identificacionTitular)
    {
        if (string.IsNullOrWhiteSpace(identificacionTitular))
            return;

        if (identificacionTitular.Length != 10)
        {
            throw new ArgumentException("La identificación del titular debe tener exactamente 10 caracteres.");
        }

        if (!identificacionTitular.All(char.IsDigit))
        {
            throw new ArgumentException("La identificación del titular debe ser numérica.");
        }
    }

    /// <summary>
    /// Valida que los filtros dependientes sean consistentes entre sí
    /// </summary>
    private static void ValidarFiltrosDependientes(string? grupoEstado, string? transaccion, string? estadoTransaccion)
    {
        // Si no hay filtros de estado, no hay nada que validar
        if (NoHayFiltrosDeEstado(grupoEstado, transaccion, estadoTransaccion))
            return;

        // Validar dependencias básicas
        ValidarDependenciasBasicas(grupoEstado, transaccion, estadoTransaccion);

        // Validar que Transacción pertenece a GrupoEstado
        if (DebeValidarTransaccion(grupoEstado, transaccion))
        {
            ValidarTransaccionPerteneceAGrupoEstado(grupoEstado!, transaccion!);
        }

        // Validar que EstadoTransaccion pertenece a Transacción
        if (DebeValidarEstadoTransaccion(transaccion, estadoTransaccion))
        {
            ValidarEstadoTransaccionPerteneceATransaccion(transaccion!, estadoTransaccion!);
        }
    }

    private static bool NoHayFiltrosDeEstado(string? grupoEstado, string? transaccion, string? estadoTransaccion)
    {
        return string.IsNullOrWhiteSpace(grupoEstado) && 
               string.IsNullOrWhiteSpace(transaccion) && 
               string.IsNullOrWhiteSpace(estadoTransaccion);
    }

    private static void ValidarDependenciasBasicas(string? grupoEstado, string? transaccion, string? estadoTransaccion)
    {
        if (string.IsNullOrWhiteSpace(grupoEstado) && !string.IsNullOrWhiteSpace(transaccion))
        {
            throw new ArgumentException("No se puede proporcionar 'Transaccion' sin especificar 'GrupoEstado'.");
        }

        if (string.IsNullOrWhiteSpace(transaccion) && !string.IsNullOrWhiteSpace(estadoTransaccion))
        {
            throw new ArgumentException("No se puede proporcionar 'EstadoTransaccion' sin especificar 'Transaccion'.");
        }
    }

    private static bool DebeValidarTransaccion(string? grupoEstado, string? transaccion)
    {
        return !string.IsNullOrWhiteSpace(grupoEstado) && !string.IsNullOrWhiteSpace(transaccion);
    }

    private static bool DebeValidarEstadoTransaccion(string? transaccion, string? estadoTransaccion)
    {
        return !string.IsNullOrWhiteSpace(transaccion) && !string.IsNullOrWhiteSpace(estadoTransaccion);
    }

    private static void ValidarTransaccionPerteneceAGrupoEstado(string grupoEstado, string transaccion)
    {
        var transaccionesValidas = ObtenerTransaccionesPorGrupoEstado(grupoEstado);
        if (!transaccionesValidas.Contains(transaccion, StringComparer.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"La transacción '{transaccion}' no es válida para el grupo estado '{grupoEstado}'. " +
                $"Transacciones válidas: {string.Join(", ", transaccionesValidas)}");
        }
    }

    private static void ValidarEstadoTransaccionPerteneceATransaccion(string transaccion, string estadoTransaccion)
    {
        var estadosValidos = ObtenerEstadosPorTransaccion(transaccion);
        if (!estadosValidos.Contains(estadoTransaccion, StringComparer.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"El estado transacción '{estadoTransaccion}' no es válido para la transacción '{transaccion}'. " +
                $"Estados válidos: {string.Join(", ", estadosValidos)}");
        }
    }

    /// <summary>
    /// Obtiene las transacciones válidas para un grupo de estado dado
    /// </summary>
    private static HashSet<string> ObtenerTransaccionesPorGrupoEstado(string grupoEstado)
    {
        var grupoEstadoUpper = grupoEstado.ToUpperInvariant();
        
        if (grupoEstadoUpper == GrupoEstadoTodos)
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase) { TransaccionTodos };
        }

        if (grupoEstadoUpper == GrupoEstadoCerrados)
        {
            return ObtenerTransaccionesCerradas();
        }

        if (grupoEstadoUpper == GrupoEstadoPendientes)
        {
            return ObtenerTransaccionesPendientes();
        }

        if (grupoEstadoUpper == GrupoEstadoPorNotificar || grupoEstadoUpper == GrupoEstadoPorNotificarAlternativo)
        {
            return ObtenerTransaccionesPorNotificar();
        }

        return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    }

    private static HashSet<string> ObtenerTransaccionesCerradas()
    {
        return new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Cerrado No Aplica Coberturas",
            "Negado Cerrado",
            "Pagado Cerrado"
        };
    }

    private static HashSet<string> ObtenerTransaccionesPendientes()
    {
        return new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Pagado Parcialmente",
            "Pendiente Confirmación Saldo Ajustador",
            "Pendiente Confirmación Saldo Desgravamen",
            "Pendiente Entrega Carta Negativa",
            "Pendiente Entrega De Cheque",
            "Pendiente entrega de documentos",
            "Pendiente Entrega Institución",
            "Pendiente recepción finiquitos",
            "Pendiente respuesta de aseguradora"
        };
    }

    private static HashSet<string> ObtenerTransaccionesPorNotificar()
    {
        return new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Por Notificar"
        };
    }

    /// <summary>
    /// Obtiene los estados válidos para una transacción dada
    /// </summary>
    private static HashSet<string> ObtenerEstadosPorTransaccion(string transaccion)
    {
        // Mapeo simplificado basado en el documento de análisis
        // En producción, esto debería obtenerse de la base de datos o configuración
        var estadosPorTransaccion = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["Cerrado No Aplica Coberturas"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Cerrado No Aplica Coberturas/pendiente Entrega De Documentos",
                "Cerrado No Aplica Coberturas/por Notificar"
            },
            ["Negado Cerrado"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Negado Cerrado"
            },
            ["Pagado Cerrado"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Pagado Cerrado"
            },
            ["Pagado Parcialmente"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Pagado Parcialmente/pendiente Entrega De Cheque",
                "Pagado Parcialmente/pendiente Entrega De Cheque/pendiente Respuesta De Aseguradora",
                "Pagado Parcialmente/pendiente Respuesta De Aseguradora"
            },
            ["Pendiente Entrega De Cheque"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Pendiente Entrega De Cheque",
                "Pendiente Entrega De Cheque/pendiente Respuesta De Aseguradora",
                "Pendiente Entrega De Cheque/pendiente Recepción Finiquitos/pendiente Respuesta De Aseguradora"
            },
            ["Pendiente entrega de documentos"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Cerrado No Aplica Coberturas/pendiente Entrega De Documentos",
                "Pendiente Entrega De Documentos"
            },
            ["Por Notificar"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Por Notificar",
                "Cerrado No Aplica Coberturas/por Notificar"
            }
        };

        // Si la transacción tiene estados específicos, retornarlos
        if (estadosPorTransaccion.TryGetValue(transaccion, out var estados))
        {
            return estados;
        }

        // Si no está en el diccionario, retornar solo la transacción misma como estado válido
        return new HashSet<string>(StringComparer.OrdinalIgnoreCase) { transaccion };
    }
}
