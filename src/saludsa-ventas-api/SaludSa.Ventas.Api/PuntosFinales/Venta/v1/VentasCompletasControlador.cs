using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Infraestructura.CasosDeUso;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para operaciones CRUD de ventas completas
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1")]
public class VentasCompletasControlador : ControllerBase
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogAccion = "Accion";
    private const string ClaveLogIdPlan = "IdPlan";
    private const string ClaveLogIdProducto = "IdProducto";
    private const string UsuarioSistema = "sistema";
    private const string MensajeErrorAutorizacion = "Error de autorización";

    // URL de fallback solo para desarrollo local - debe configurarse en appsettings para otros entornos
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "SonarLint", "S1075:URIs should not be hardcoded",
        Justification = "URL de desarrollo local como fallback, se configura en appsettings para otros entornos")]
    private const string UrlBaseLocalCatalogos = "http://localhost:7006";
    private static readonly Guid GuidDefaultDesarrollo = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private readonly ILoggerPort _loggerEventGrid;
    private readonly DependenciasCasosDeUsoVentas _casosDeUso;
    private readonly ExcelExportVentasService _excelExportService;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    /// <summary>
    /// Record para agrupar las dependencias de casos de uso del controlador
    /// </summary>
    public sealed record DependenciasCasosDeUsoVentas(
        GuardarVentaCompletaCasoDeUso GuardarVentaCompleta,
        ActualizarVentaCompletaCasoDeUso ActualizarVentaCompleta,
        ConsultarVentasCompletasCasoDeUso ConsultarVentasCompletas,
        ConsultarDireccionesBienesActivasCasoDeUso ConsultarDireccionesBienesActivas);

    public VentasCompletasControlador(
        ILoggerPort loggerEventGrid,
        DependenciasCasosDeUsoVentas casosDeUso,
        ExcelExportVentasService excelExportService,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _casosDeUso = casosDeUso ?? throw new ArgumentNullException(nameof(casosDeUso));
        _excelExportService = excelExportService ?? throw new ArgumentNullException(nameof(excelExportService));
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    /// <summary>
    /// Crea una venta completa con todas sus relaciones
    /// </summary>
    [HttpPost("ventas")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(RespuestaApi<GuardarVentaCompletaResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearVentaCompleta(
        [FromBody] GuardarVentaCompletaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Creación de venta completa", new Dictionary<string, string>
            {
                { ClaveLogAccion, "CrearVentaCompleta" }
            });

            var idCompania = User.ObtenerIdCompania() ?? GuidDefaultDesarrollo;
            var usuarioAuditoria = User.Identity?.Name ?? UsuarioSistema;

            var resultado = await _casosDeUso.GuardarVentaCompleta.EjecutarAsync(
                request, idCompania, usuarioAuditoria, cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al guardar venta completa", resultado.Errores);
            }

            return this.Created(resultado.Valor, "Venta completa creada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error($"{MensajeErrorAutorizacion} al guardar venta completa", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.BadRequest(MensajeErrorAutorizacion, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al guardar venta completa", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.ErrorDesdeExcepcion(ex, "Error al guardar venta completa");
        }
    }

    /// <summary>
    /// Actualiza una venta completa con actualización parcial
    /// </summary>
    [HttpPut("ventas/{idVenta}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(RespuestaApi<GuardarVentaCompletaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ActualizarVentaCompleta(
        Guid idVenta,
        [FromBody] ActualizarVentaCompletaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Actualización parcial de venta completa", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ActualizarVentaCompleta" },
                { "IdVentas", idVenta.ToString() }
            });

            request.IdVentas = idVenta;

            var idCompania = User.ObtenerIdCompania() ?? GuidDefaultDesarrollo;
            var usuarioAuditoria = User.Identity?.Name ?? UsuarioSistema;

            var resultado = await _casosDeUso.ActualizarVentaCompleta.EjecutarAsync(
                request, idCompania, usuarioAuditoria, cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al actualizar venta completa", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Venta completa actualizada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error($"{MensajeErrorAutorizacion} al actualizar venta completa", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.BadRequest(MensajeErrorAutorizacion, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al actualizar venta completa", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.ErrorDesdeExcepcion(ex, "Error al actualizar venta completa");
        }
    }

    /// <summary>
    /// Consulta ventas completas con todas sus relaciones y validaciones para mostrar modales
    /// </summary>
    [HttpPost("ventas/consultar")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<VentaCompletaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<VentaCompletaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarVentas(
        [FromBody] ConsultarVentasCompletasRequest? request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de ventas completas", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ConsultarVentas" },
                { "Paginada", (pagina.HasValue && tamanoPagina.HasValue).ToString() },
                { "NumeroIdentificacion", request?.NumeroIdentificacion ?? "null" },
                { "Pagina", pagina?.ToString() ?? "null" },
                { "TamanoPagina", tamanoPagina?.ToString() ?? "null" }
            });

            var idCompania = User.ObtenerIdCompania() ?? GuidDefaultDesarrollo;

            request = NormalizarRequest(request, idCompania);

            _loggerEventGrid.Info("Request normalizado", new Dictionary<string, string>
            {
                { "NumeroIdentificacion", request.NumeroIdentificacion ?? "null" },
                { "IdCompania", request.IdCompania.ToString() }
            });

            var respuestaRepositorio = await _casosDeUso.ConsultarVentasCompletas.EjecutarAsync(
                request, pagina, tamanoPagina, cancellationToken);

            _loggerEventGrid.Info("Respuesta del caso de uso obtenida", new Dictionary<string, string>
            {
                { "TotalRegistros", respuestaRepositorio.TotalRegistros?.ToString() ?? "null" },
                { "CantidadDatos", respuestaRepositorio.Datos?.Count.ToString() ?? "null" },
                { "EsPaginada", respuestaRepositorio.EsPaginada.ToString() }
            });

            // Calcular validaciones solo si se consultó por número de identificación
            ValidacionesVentasCliente validaciones = new();
            if (!string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
            {
                validaciones = await CalcularValidacionesAsync(
                    request.NumeroIdentificacion,
                    request.IdCompania,
                    request.IdSponsor,
                    respuestaRepositorio.Datos ?? new List<VentaCompletaDto>(),
                    cancellationToken);
            }

            // Construir respuesta con validaciones
            var informacionPaginacion = respuestaRepositorio.EsPaginada
                ? new InformacionPaginacion(
                    respuestaRepositorio.TotalRegistros ?? 0,
                    pagina ?? 1,
                    tamanoPagina ?? respuestaRepositorio.Datos?.Count ?? 0,
                    (int)Math.Ceiling((double)(respuestaRepositorio.TotalRegistros ?? 0) / (tamanoPagina ?? 1)))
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

            return this.Ok(respuestaConValidaciones, "Consulta completada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error($"{MensajeErrorAutorizacion} al consultar ventas completas", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.BadRequest(MensajeErrorAutorizacion, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar ventas completas", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.ErrorDesdeExcepcion(ex, "Error al consultar ventas completas");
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
            var direccion = ConstruirDireccionCompleta(inmueble);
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
    /// Consulta y combina las direcciones de bienes activas desde el endpoint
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

        var resultadoDirecciones = await _casosDeUso.ConsultarDireccionesBienesActivas.EjecutarAsync(
            requestDirecciones, cancellationToken);

        if (!resultadoDirecciones.EsExitoso || resultadoDirecciones.Valor?.Direcciones == null)
        {
            return;
        }

        var direccionesValidas = resultadoDirecciones.Valor.Direcciones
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
        var partes = new List<string>();

        if (!string.IsNullOrWhiteSpace(inmueble.CallePrincipal))
            partes.Add(inmueble.CallePrincipal.ToUpperInvariant());

        if (!string.IsNullOrWhiteSpace(inmueble.NumeroCasa))
            partes.Add(inmueble.NumeroCasa.ToUpperInvariant());

        if (!string.IsNullOrWhiteSpace(inmueble.Sector))
            partes.Add(inmueble.Sector.ToUpperInvariant());

        if (!string.IsNullOrWhiteSpace(inmueble.CalleSecundaria))
            partes.Add(inmueble.CalleSecundaria.ToUpperInvariant());

        var direccion = string.Join(" Y ", partes);
        
        if (string.IsNullOrWhiteSpace(direccion))
        {
            direccion = "DIRECCIÓN NO ESPECIFICADA";
        }

        return direccion;
    }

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

        if (request.IdCompania == Guid.Empty)
        {
            return new ConsultarVentasCompletasRequest(
                IdCompania: idCompania,
                IdVentas: request.IdVentas,
                IdInterviniente: request.IdInterviniente,
                NumeroIdentificacion: numeroIdentificacionNormalizado,
                IdClienteTipoContratante: request.IdClienteTipoContratante,
                IdClienteTipoTitular: request.IdClienteTipoTitular,
                IdCatEtapa: request.IdCatEtapa,
                IdCatEstado: request.IdCatEstado,
                IdCatTipoVenta: request.IdCatTipoVenta,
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

        // Si el número de identificación cambió, actualizar el request con la normalización
        if (numeroIdentificacionNormalizado != request.NumeroIdentificacion)
        {
            return request with { NumeroIdentificacion = numeroIdentificacionNormalizado };
        }

        return request;
    }

    /// <summary>
    /// Exporta ventas a Excel con filtros aplicados
    /// </summary>
    /// <param name="request">Filtros de búsqueda (mismos que ConsultarVentas)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Archivo Excel con las ventas filtradas</returns>
    [HttpPost("ventas/exportar")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarVentas(
        [FromBody] ConsultarVentasCompletasRequest? request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Exportación de ventas a Excel", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ExportarVentas" }
            });

            var idCompania = User.ObtenerIdCompania() ?? GuidDefaultDesarrollo;

            request = NormalizarRequest(request, idCompania);

            // Consultar todas las ventas sin paginación para exportar
            var respuestaRepositorio = await _casosDeUso.ConsultarVentasCompletas.EjecutarAsync(
                request,
                pagina: null,
                tamanoPagina: null,
                cancellationToken);

            var ventas = respuestaRepositorio.Datos ?? new List<VentaCompletaDto>();

            if (ventas.Count == 0)
            {
                _loggerEventGrid.Info("No se encontraron ventas para exportar", new Dictionary<string, string>
                {
                    { ClaveLogAccion, "ExportarVentas" },
                    { "Error", "No hay datos" }
                });
                return this.BadRequest("No se encontraron ventas para exportar", "No hay datos");
            }

            // Generar archivo Excel
            var excelBytes = _excelExportService.ExportarVentas(ventas);

            // Generar nombre de archivo con fecha y hora
            var nombreArchivo = $"Ventas_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

            _loggerEventGrid.Info("Exportación completada", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ExportarVentas" },
                { "CantidadVentas", ventas.Count.ToString() }
            });

            return new FileContentResult(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
            {
                FileDownloadName = nombreArchivo
            };
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error(
                $"{MensajeErrorAutorizacion} al exportar ventas",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            return this.BadRequest(MensajeErrorAutorizacion, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al exportar ventas a Excel",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al exportar ventas a Excel");
        }
    }

    /// <summary>
    /// Obtiene el nombre del plan desde el API de catálogos usando el idPlan de la venta
    /// </summary>
    private async Task<string?> ObtenerNombrePlanAsync(
        int idPlan,
        int idProducto,
        long? idSponsorRequest,
        CancellationToken cancellationToken)
    {
        try
        {
            var catalogosBaseUrl = _configuration["CatalogosApi:BaseUrl"] ?? UrlBaseLocalCatalogos;
            var idSponsor = idSponsorRequest ?? _configuration.GetValue<long>("CatalogosApi:DefaultSponsorId", 9L);
            
            RegistrarLogInicioCatalogos(idPlan, idProducto, idSponsorRequest, idSponsor, catalogosBaseUrl);
            
            var response = await ConsultarPlanesDesdeApiAsync(catalogosBaseUrl, idSponsor, cancellationToken);
            
            return await ProcesarRespuestaPlanesAsync(response, idPlan, idProducto, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                $"No se pudo obtener el nombre del plan {idPlan} desde el API de catálogos",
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

    /// <summary>
    /// Registra el log de inicio de la consulta al API de catálogos
    /// </summary>
    private void RegistrarLogInicioCatalogos(int idPlan, int idProducto, long? idSponsorRequest, long idSponsor, string catalogosBaseUrl)
    {
        _loggerEventGrid.Info(
            "Iniciando consulta al API de catálogos para obtener nombre del plan",
            new Dictionary<string, string>
            {
                { ClaveLogIdPlan, idPlan.ToString() },
                { ClaveLogIdProducto, idProducto.ToString() },
                { "IdSponsorRequest", idSponsorRequest?.ToString() ?? "null (usando default)" },
                { "IdSponsorFinal", idSponsor.ToString() },
                { "CatalogosBaseUrl", catalogosBaseUrl }
            });
    }

    /// <summary>
    /// Consulta los planes desde el API de catálogos
    /// </summary>
    private async Task<HttpResponseMessage> ConsultarPlanesDesdeApiAsync(
        string catalogosBaseUrl,
        long idSponsor,
        CancellationToken cancellationToken)
    {
        var httpClient = _httpClientFactory.CreateClient();
        httpClient.BaseAddress = new Uri(catalogosBaseUrl);
        httpClient.Timeout = TimeSpan.FromSeconds(5);

        var url = $"/api/catalogos/v1/catalogo/planes?idSponsor={idSponsor}";

        _loggerEventGrid.Info(
            "Enviando request al API de catálogos",
            new Dictionary<string, string>
            {
                { "Url", url },
                { "IdSponsor", idSponsor.ToString() }
            });

        var response = await httpClient.GetAsync(url, cancellationToken);
        
        _loggerEventGrid.Info(
            "Respuesta recibida del API de catálogos",
            new Dictionary<string, string>
            {
                { "StatusCode", ((int)response.StatusCode).ToString() },
                { "IsSuccessStatusCode", response.IsSuccessStatusCode.ToString() }
            });

        return response;
    }

    /// <summary>
    /// Procesa la respuesta del API de catálogos y extrae el nombre del plan
    /// </summary>
    private async Task<string?> ProcesarRespuestaPlanesAsync(
        HttpResponseMessage response,
        int idPlan,
        int idProducto,
        CancellationToken cancellationToken)
    {
        if (!response.IsSuccessStatusCode)
        {
            await RegistrarErrorRespuestaApiAsync(response, idPlan, idProducto, cancellationToken);
            return null;
        }

        var respuestaApi = await DeserializarRespuestaPlanesAsync(response, cancellationToken);
        
        if (respuestaApi?.Data == null || respuestaApi.Data.Count == 0)
        {
            await RegistrarWarningRespuestaSinPlanesAsync(response, idPlan, idProducto, cancellationToken);
            return null;
        }

        return BuscarNombrePlanEnRespuesta(respuestaApi.Data, idPlan, idProducto);
    }

    /// <summary>
    /// Deserializa la respuesta JSON del API de catálogos
    /// </summary>
    private async Task<RespuestaApi<List<PlanDto>>?> DeserializarRespuestaPlanesAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var respuestaApi = await response.Content.ReadFromJsonAsync<RespuestaApi<List<PlanDto>>>(jsonOptions, cancellationToken);
        
        _loggerEventGrid.Info(
            "Deserialización de respuesta del API de catálogos",
            new Dictionary<string, string>
            {
                { "RespuestaApiEsNull", (respuestaApi == null).ToString() },
                { "DataEsNull", (respuestaApi?.Data == null).ToString() },
                { "TotalPlanes", respuestaApi?.Data?.Count.ToString() ?? "0" }
            });

        return respuestaApi;
    }

    /// <summary>
    /// Busca el nombre del plan en la lista de planes deserializada
    /// </summary>
    private string? BuscarNombrePlanEnRespuesta(List<PlanDto> planes, int idPlan, int idProducto)
    {
        var plan = planes.FirstOrDefault(p => p.PlanId == idPlan);
        
        _loggerEventGrid.Info(
            "Búsqueda del plan en la respuesta",
            new Dictionary<string, string>
            {
                { "IdPlanBuscado", idPlan.ToString() },
                { "PlanEncontrado", (plan != null).ToString() },
                { "NombrePlan", plan?.PlanName ?? "N/A" },
                { "IdsPlanesDisponibles", string.Join(",", planes.Select(p => p.PlanId.ToString())) }
            });
        
        if (plan != null && !string.IsNullOrWhiteSpace(plan.PlanName))
        {
            _loggerEventGrid.Info(
                "Nombre del plan obtenido exitosamente",
                new Dictionary<string, string>
                {
                    { ClaveLogIdPlan, idPlan.ToString() },
                    { "NombrePlan", plan.PlanName },
                    { ClaveLogIdProducto, idProducto.ToString() }
                });
            return plan.PlanName;
        }

        _loggerEventGrid.Warning(
            $"Plan con ID {idPlan} no encontrado en la respuesta del API de catálogos",
            new Dictionary<string, string>
            {
                { ClaveLogIdPlan, idPlan.ToString() },
                { ClaveLogIdProducto, idProducto.ToString() },
                { "TotalPlanes", planes.Count.ToString() },
                { "IdsPlanesDisponibles", string.Join(",", planes.Select(p => p.PlanId.ToString())) }
            });

        return null;
    }

    /// <summary>
    /// Registra el error cuando el API de catálogos responde con código de error
    /// </summary>
    private async Task RegistrarErrorRespuestaApiAsync(
        HttpResponseMessage response,
        int idPlan,
        int idProducto,
        CancellationToken cancellationToken)
    {
        var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
        _loggerEventGrid.Error(
            $"Error al consultar el API de catálogos. Status: {response.StatusCode}",
            null,
            new Dictionary<string, string>
            {
                { ClaveLogIdPlan, idPlan.ToString() },
                { ClaveLogIdProducto, idProducto.ToString() },
                { "StatusCode", ((int)response.StatusCode).ToString() },
                { "ErrorContent", TruncarContenido(errorContent) }
            });
    }

    /// <summary>
    /// Registra warning cuando la respuesta del API no contiene planes
    /// </summary>
    private async Task RegistrarWarningRespuestaSinPlanesAsync(
        HttpResponseMessage response,
        int idPlan,
        int idProducto,
        CancellationToken cancellationToken)
    {
        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
        _loggerEventGrid.Warning(
            "La respuesta del API de catálogos no contiene planes",
            new Dictionary<string, string>
            {
                { ClaveLogIdPlan, idPlan.ToString() },
                { ClaveLogIdProducto, idProducto.ToString() },
                { "ResponseContent", TruncarContenido(responseContent) }
            });
    }

    /// <summary>
    /// Trunca el contenido a máximo 500 caracteres para logging
    /// </summary>
    private static string TruncarContenido(string contenido) =>
        contenido.Length > 500 ? contenido[..500] : contenido;

    /// <summary>
    /// DTO temporal para deserializar la respuesta del API de catálogos
    /// La respuesta es un array directo de planes con la estructura de Affinity
    /// </summary>
    private sealed record PlanDto(
        [property: System.Text.Json.Serialization.JsonPropertyName("plan_id")] int PlanId,
        [property: System.Text.Json.Serialization.JsonPropertyName("plan_name")] string PlanName,
        [property: System.Text.Json.Serialization.JsonPropertyName("product_id")] int ProductId,
        [property: System.Text.Json.Serialization.JsonPropertyName("product_name")] string? ProductName,
        [property: System.Text.Json.Serialization.JsonPropertyName("product_group_id")] int? ProductGroupId,
        [property: System.Text.Json.Serialization.JsonPropertyName("product_group_name")] string? ProductGroupName);
}
