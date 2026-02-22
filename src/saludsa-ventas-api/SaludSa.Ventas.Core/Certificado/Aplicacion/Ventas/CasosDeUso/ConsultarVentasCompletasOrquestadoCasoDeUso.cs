using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso orquestado para consultar ventas completas con validaciones y paginación
/// Encapsula toda la lógica de negocio que antes estaba en el controlador
/// </summary>
public class ConsultarVentasCompletasOrquestadoCasoDeUso : IConsultarVentasCompletasCasoDeUso
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogAccion = "Accion";
    private const string ClaveLogIdPlan = "IdPlan";
    private const string ClaveLogIdProducto = "IdProducto";

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly ILogger<ConsultarVentasCompletasOrquestadoCasoDeUso>? _loggerConsola;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly IConfiguration _configuration;

    /// <param name="loggerConsola">Opcional: logger para escribir en consola (p. ej. ILogger de ASP.NET Core).</param>
    public ConsultarVentasCompletasOrquestadoCasoDeUso(
        IServiceScopeFactory scopeFactory,
        ILoggerPort loggerEventGrid,
        IServicioCatalogos servicioCatalogos,
        IConfiguration configuration,
        ILogger<ConsultarVentasCompletasOrquestadoCasoDeUso>? loggerConsola = null)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _loggerConsola = loggerConsola;
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    public async Task<Resultado<ConsultarVentasCompletasResponseDto>> EjecutarAsync(
        ConsultarVentasCompletasOrquestadoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de ventas completas", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ConsultarVentas" },
                { "Paginada", (request.Pagina.HasValue && request.TamanoPagina.HasValue).ToString() },
                { "NumeroIdentificacion", request.Filtros?.NumeroIdentificacion ?? "null" },
                { "Pagina", request.Pagina?.ToString() ?? "null" },
                { "TamanoPagina", request.TamanoPagina?.ToString() ?? "null" }
            });
            _loggerConsola?.LogInformation(
                "Ventas.Flujo: consulta ventas completas iniciada | Paginada={Paginada}, NumeroIdentificacion={NumeroIdentificacion}, Pagina={Pagina}, TamanoPagina={TamanoPagina}",
                request.Pagina.HasValue && request.TamanoPagina.HasValue,
                request.Filtros?.NumeroIdentificacion ?? "(null)",
                request.Pagina?.ToString() ?? "(null)",
                request.TamanoPagina?.ToString() ?? "(null)");

            // Normalizar request con IdCompania del usuario
            var filtrosNormalizados = NormalizarRequest(request.Filtros, request.IdCompaniaUsuario);

            _loggerEventGrid.Info("Request normalizado", new Dictionary<string, string>
            {
                { "NumeroIdentificacion", filtrosNormalizados.NumeroIdentificacion ?? "null" },
                { "IdCompania", filtrosNormalizados.IdCompania.ToString() },
                { "IdCatEstado", filtrosNormalizados.IdCatEstado ?? "null" },
                { "IdCatEtapa", filtrosNormalizados.IdCatEtapa ?? "null" },
                { "IdVentas", filtrosNormalizados.IdVentas?.ToString() ?? "null" },
                { "IdClienteTipoContratante", filtrosNormalizados.IdClienteTipoContratante?.ToString() ?? "null" },
                { "IdClienteTipoTitular", filtrosNormalizados.IdClienteTipoTitular?.ToString() ?? "null" }
            });

            // Consultar ventas completas en un scope propio para no compartir DbContext con validaciones (evita concurrencia)
            RespuestaConsultaRepositorio<VentaCompletaDto> respuestaRepositorio;
            using (var scopeVentas = _scopeFactory.CreateScope())
            {
                var consultarVentasCompletas = scopeVentas.ServiceProvider.GetRequiredService<ConsultarVentasCompletasCasoDeUso>();
                respuestaRepositorio = await consultarVentasCompletas.EjecutarAsync(
                    filtrosNormalizados, request.Pagina, request.TamanoPagina, cancellationToken);
            }

            _loggerEventGrid.Info("Respuesta del caso de uso obtenida", new Dictionary<string, string>
            {
                { "TotalRegistros", respuestaRepositorio.TotalRegistros?.ToString() ?? "null" },
                { "CantidadDatos", respuestaRepositorio.Datos?.Count.ToString() ?? "null" },
                { "EsPaginada", respuestaRepositorio.EsPaginada.ToString() }
            });

            // Calcular validaciones solo si se consultó por número de identificación (direcciones y plan usan scopes propios)
            ValidacionesVentasCliente validaciones = new();
            if (!string.IsNullOrWhiteSpace(filtrosNormalizados.NumeroIdentificacion))
            {
                validaciones = await CalcularValidacionesAsync(
                    filtrosNormalizados.NumeroIdentificacion,
                    filtrosNormalizados.IdCompania,
                    filtrosNormalizados.IdSponsor,
                    respuestaRepositorio.Datos ?? new List<VentaCompletaDto>(),
                    cancellationToken);
            }

            // Construir respuesta con validaciones
            var informacionPaginacion = respuestaRepositorio.EsPaginada
                ? new InformacionPaginacion(
                    respuestaRepositorio.TotalRegistros ?? 0,
                    request.Pagina ?? 1,
                    request.TamanoPagina ?? respuestaRepositorio.Datos?.Count ?? 0,
                    (int)Math.Ceiling((double)(respuestaRepositorio.TotalRegistros ?? 0) / (request.TamanoPagina ?? 1)))
                : new InformacionPaginacion();

            // Asegurar que las validaciones siempre estén presentes (incluso si están vacías)
            // Esto garantiza que el campo 'validaciones' siempre aparezca en el JSON
            var respuestaConValidaciones = new ConsultarVentasCompletasResponseDto
            {
                Datos = respuestaRepositorio.Datos ?? new List<VentaCompletaDto>(),
                Paginado = informacionPaginacion,
                Validaciones = validaciones ?? new ValidacionesVentasCliente()
            };

            _loggerEventGrid.Info("Respuesta con validaciones construida", new Dictionary<string, string>
            {
                { "TieneVentasActivasPersonaNatural", respuestaConValidaciones.Validaciones.TieneVentasActivasPersonaNatural.ToString() },
                { "TieneDireccionesBienesActivas", respuestaConValidaciones.Validaciones.TieneDireccionesBienesActivas.ToString() },
                { "CantidadDireccionesBienes", respuestaConValidaciones.Validaciones.DireccionesBienesActivas?.Count.ToString() ?? "0" },
                { "TieneVentasActivasPersonaJuridica", respuestaConValidaciones.Validaciones.TieneVentasActivasPersonaJuridica.ToString() }
            });

            return Resultado<ConsultarVentasCompletasResponseDto>.Exito(respuestaConValidaciones);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar ventas completas", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return Resultado<ConsultarVentasCompletasResponseDto>.Fallo(
                $"Error al consultar ventas completas: {ex.Message}");
        }
    }

    /// <summary>
    /// Calcula las validaciones del cliente para mostrar modales en el frontend
    /// Basado en las ventas consultadas (independientemente del estado)
    /// </summary>
    private async Task<ValidacionesVentasCliente> CalcularValidacionesAsync(
        string numeroIdentificacion,
        Guid idCompania,
        long? idSponsor,
        List<VentaCompletaDto> ventas,
        CancellationToken cancellationToken)
    {
        var validaciones = new ValidacionesVentasCliente();

        if (ventas == null || ventas.Count == 0)
        {
            return validaciones;
        }

        // 1. Procesar direcciones de bienes
        var direccionesBienes = ExtraerDireccionesBienesDeVentas(ventas);
        await CombinarDireccionesDelEndpointAsync(direccionesBienes, numeroIdentificacion, idCompania, cancellationToken);

        validaciones.TieneDireccionesBienesActivas = direccionesBienes.Count > 0;
        validaciones.DireccionesBienesActivas = direccionesBienes.OrderBy(d => d).ToList();

        // 2. Calcular validaciones de ventas activas PERSONA/NATURAL (sin inmuebles)
        await CalcularValidacionesPersonaNaturalAsync(validaciones, ventas, idSponsor, cancellationToken);

        // 3. Calcular validaciones de ventas activas con inmuebles (BIENES)
        validaciones.TieneVentasActivasPersonaJuridica = ventas.Any(EsVentaActivaConInmuebles);

        return validaciones;
    }

    /// <summary>
    /// Extrae las direcciones de bienes de las ventas que tienen inmuebles activos
    /// </summary>
    private static List<string> ExtraerDireccionesBienesDeVentas(List<VentaCompletaDto> ventas)
    {
        var direccionesBienes = new List<string>();
        var ventasConInmuebles = ventas.Where(EsVentaActivaConInmuebles);

        foreach (var venta in ventasConInmuebles)
        {
            AgregarDireccionesDeInmuebles(direccionesBienes, venta.Inmuebles);
        }

        return direccionesBienes;
    }

    /// <summary>
    /// Agrega las direcciones de los inmuebles a la lista evitando duplicados
    /// </summary>
    private static void AgregarDireccionesDeInmuebles(List<string> direccionesBienes, List<InmuebleDto> inmuebles)
    {
        foreach (var inmueble in inmuebles)
        {
            var direccion = DatosBienesAffinityHelper.ConstruirDireccionCompletaDesdeDto(inmueble);
            if (EsDireccionValida(direccion) && !direccionesBienes.Contains(direccion))
            {
                direccionesBienes.Add(direccion);
            }
        }
    }

    /// <summary>
    /// Verifica si una dirección es válida para agregar a la lista
    /// </summary>
    private static bool EsDireccionValida(string direccion) =>
        !string.IsNullOrWhiteSpace(direccion) && direccion != "DIRECCIÓN NO ESPECIFICADA";

    /// <summary>
    /// Consulta y combina las direcciones de bienes activas desde el endpoint.
    /// Usa un scope nuevo para evitar compartir DbContext con la consulta de ventas (concurrencia).
    /// </summary>
    private async Task CombinarDireccionesDelEndpointAsync(
        List<string> direccionesBienes,
        string numeroIdentificacion,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        var requestDirecciones = new ConsultarDireccionesBienesActivasRequest
        {
            NumeroIdentificacion = numeroIdentificacion,
            IdCompania = idCompania
        };

        ConsultarDireccionesBienesActivasResponse? valorDirecciones;
        using (var scope = _scopeFactory.CreateScope())
        {
            var consultarDirecciones = scope.ServiceProvider.GetRequiredService<ConsultarDireccionesBienesActivasCasoDeUso>();
            var resultadoDirecciones = await consultarDirecciones.EjecutarAsync(requestDirecciones, cancellationToken);
            if (!resultadoDirecciones.EsExitoso || resultadoDirecciones.Valor?.Direcciones == null)
                return;
            valorDirecciones = resultadoDirecciones.Valor;
        }

        var direccionesValidas = valorDirecciones.Direcciones
            .Where(d => EsDireccionValida(d) && !direccionesBienes.Contains(d));
        direccionesBienes.AddRange(direccionesValidas);
    }

    /// <summary>
    /// Calcula las validaciones para ventas activas de persona natural (sin inmuebles)
    /// </summary>
    private async Task CalcularValidacionesPersonaNaturalAsync(
        ValidacionesVentasCliente validaciones,
        List<VentaCompletaDto> ventas,
        long? idSponsor,
        CancellationToken cancellationToken)
    {
        var primeraVentaPersonaNatural = ventas.FirstOrDefault(EsVentaActivaSinInmuebles);

        if (primeraVentaPersonaNatural == null)
        {
            return;
        }

        validaciones.TieneVentasActivasPersonaNatural = true;
        var idPlan = primeraVentaPersonaNatural.Venta.IdPlan;
        var idProducto = primeraVentaPersonaNatural.Venta.IdProducto;
        var nombrePlan = await ObtenerNombrePlanAsync(idPlan, idProducto, idSponsor, cancellationToken);
        validaciones.NombreGrupoVentasActivasPersonaNatural = nombrePlan ?? $"Plan {idPlan}";
    }

    /// <summary>
    /// Determina si una venta está activa y tiene inmuebles (tipo BIENES)
    /// </summary>
    private static bool EsVentaActivaConInmuebles(VentaCompletaDto venta) =>
        venta.Venta.Activo && venta.Inmuebles != null && venta.Inmuebles.Count > 0;

    /// <summary>
    /// Determina si una venta está activa y no tiene inmuebles (tipo PERSONA/NATURAL)
    /// </summary>
    private static bool EsVentaActivaSinInmuebles(VentaCompletaDto venta) =>
        venta.Venta.Activo && (venta.Inmuebles == null || venta.Inmuebles.Count == 0);

    /// <summary>
    /// Construye la dirección completa del inmueble para mostrar
    /// </summary>
    private static string ConstruirDireccionCompleta(InmuebleDto inmueble)
    {
        return DatosBienesAffinityHelper.ConstruirDireccionCompletaDesdeDto(inmueble);
    }

    /// <summary>
    /// Normaliza el request aplicando trim a los campos de texto y estableciendo IdCompania si está vacío
    /// </summary>
    private static ConsultarVentasCompletasRequest NormalizarRequest(
        ConsultarVentasCompletasRequest? request,
        Guid idCompania)
    {
        if (request == null)
        {
            return new ConsultarVentasCompletasRequest(IdCompania: idCompania);
        }

        // Normalizar NumeroIdentificacion: trim y verificar si está vacío
        var numeroIdentificacionNormalizado = string.IsNullOrWhiteSpace(request.NumeroIdentificacion) 
            ? null 
            : request.NumeroIdentificacion.Trim();

        // Normalizar valores de catálogo: trim para evitar problemas con espacios
        var idCatEstadoNormalizado = string.IsNullOrWhiteSpace(request.IdCatEstado) 
            ? null 
            : request.IdCatEstado.Trim();
        var idCatEtapaNormalizado = string.IsNullOrWhiteSpace(request.IdCatEtapa) 
            ? null 
            : request.IdCatEtapa.Trim();
        var idCatTipoVentaNormalizado = string.IsNullOrWhiteSpace(request.IdCatTipoVenta) 
            ? null 
            : request.IdCatTipoVenta.Trim();

        if (request.IdCompania == Guid.Empty)
        {
            return new ConsultarVentasCompletasRequest(
                IdCompania: idCompania,
                IdVentas: request.IdVentas,
                IdInterviniente: request.IdInterviniente,
                NumeroIdentificacion: numeroIdentificacionNormalizado,
                IdClienteTipoContratante: request.IdClienteTipoContratante,
                IdClienteTipoTitular: request.IdClienteTipoTitular,
                IdCatEtapa: idCatEtapaNormalizado,
                IdCatEstado: idCatEstadoNormalizado,
                IdCatTipoVenta: idCatTipoVentaNormalizado,
                IdVendedor: request.IdVendedor,
                IdGrupoProducto: request.IdGrupoProducto,
                IdProducto: request.IdProducto,
                IdPlan: request.IdPlan,
                MontoMinimo: request.MontoMinimo,
                MontoMaximo: request.MontoMaximo,
                FechaCreacionDesde: request.FechaCreacionDesde,
                FechaCreacionHasta: request.FechaCreacionHasta,
                IdCatTipoMetodoPago: request.IdCatTipoMetodoPago,
                IdCatTipoDocumento: request.IdCatTipoDocumento,
                IdCatEstadoDocumento: request.IdCatEstadoDocumento,
                NumeroCertificado: request.NumeroCertificado,
                IdGeneradoPorUsuario: request.IdGeneradoPorUsuario,
                FechaGeneracionDesde: request.FechaGeneracionDesde,
                FechaGeneracionHasta: request.FechaGeneracionHasta,
                IdCatTipoBien: request.IdCatTipoBien,
                IdCatProvincia: request.IdCatProvincia,
                IdCatCiudad: request.IdCatCiudad,
                Sector: request.Sector,
                CumpleValidaciones: request.CumpleValidaciones,
                IdSponsor: request.IdSponsor);
        }

        // Si algún valor cambió por la normalización, actualizar el request
        if (numeroIdentificacionNormalizado != request.NumeroIdentificacion ||
            idCatEstadoNormalizado != request.IdCatEstado ||
            idCatEtapaNormalizado != request.IdCatEtapa ||
            idCatTipoVentaNormalizado != request.IdCatTipoVenta)
        {
            return request with 
            { 
                NumeroIdentificacion = numeroIdentificacionNormalizado,
                IdCatEstado = idCatEstadoNormalizado,
                IdCatEtapa = idCatEtapaNormalizado,
                IdCatTipoVenta = idCatTipoVentaNormalizado
            };
        }

        return request;
    }

    /// <summary>
    /// Obtiene el nombre del plan desde el servicio de catálogos (gRPC) usando el idPlan de la venta
    /// </summary>
    private async Task<string?> ObtenerNombrePlanAsync(
        int idPlan,
        int idProducto,
        long? idSponsorRequest,
        CancellationToken cancellationToken)
    {
        try
        {
            var idSponsor = idSponsorRequest ?? _configuration.GetValue<long>("CatalogosApi:DefaultSponsorId", 9L);

            _loggerEventGrid.Info(
                "Consultando planes completos vía gRPC para obtener nombre del plan",
                new Dictionary<string, string>
                {
                    { ClaveLogIdPlan, idPlan.ToString() },
                    { ClaveLogIdProducto, idProducto.ToString() },
                    { "IdSponsor", idSponsor.ToString() }
                });
            _loggerConsola?.LogInformation(
                "Ventas.Flujo: llamando catálogos planes (gRPC) | IdPlan={IdPlan}, IdSponsor={IdSponsor}",
                idPlan,
                idSponsor);

            var planes = await _servicioCatalogos.ObtenerPlanesCompletosAsync(idSponsor, cancellationToken);

            _loggerConsola?.LogInformation(
                "Ventas.Flujo: respuesta catálogos planes (gRPC) | CantidadPlanes={Cantidad}, IdPlanBuscado={IdPlan}",
                planes?.Count ?? 0,
                idPlan);

            if (planes != null && planes.TryGetValue(idPlan, out var info) && !string.IsNullOrWhiteSpace(info.PlanNombre))
            {
                _loggerEventGrid.Info(
                    "Nombre del plan obtenido desde catálogos (gRPC)",
                    new Dictionary<string, string>
                    {
                        { ClaveLogIdPlan, idPlan.ToString() },
                        { "NombrePlan", info.PlanNombre },
                        { ClaveLogIdProducto, idProducto.ToString() }
                    });
                return info.PlanNombre;
            }

            _loggerEventGrid.Warning(
                $"Plan con ID {idPlan} no encontrado en la respuesta de catálogos (gRPC)",
                new Dictionary<string, string>
                {
                    { ClaveLogIdPlan, idPlan.ToString() },
                    { ClaveLogIdProducto, idProducto.ToString() },
                    { "TotalPlanes", planes?.Count.ToString() ?? "0" }
                });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                $"No se pudo obtener el nombre del plan {idPlan} desde el servicio de catálogos",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdPlan, idPlan.ToString() },
                    { ClaveLogIdProducto, idProducto.ToString() },
                    { "IdSponsorRequest", idSponsorRequest?.ToString() ?? "null" }
                });
        }

        return null;
    }
}
