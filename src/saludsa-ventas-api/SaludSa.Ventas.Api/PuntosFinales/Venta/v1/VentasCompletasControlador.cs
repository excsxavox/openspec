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
[Produces("application/json")]
public class VentasCompletasControlador : ControllerBase
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogAccion = "Accion";
    private const string UsuarioSistema = "sistema";
    private const string MensajeErrorAutorizacion = "Error de autorización";
    private static readonly Guid GuidDefaultDesarrollo = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private const int ID_GRUPO_PRODUCTO_BIENES = 2;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly GuardarVentaCompletaCasoDeUso _guardarVentaCompletaCasoDeUso;
    private readonly ActualizarVentaCompletaCasoDeUso _actualizarVentaCompletaCasoDeUso;
    private readonly ConsultarVentasCompletasCasoDeUso _consultarVentasCompletasCasoDeUso;
    private readonly ExcelExportVentasService _excelExportService;
    private readonly ConsultarDireccionesBienesActivasCasoDeUso _consultarDireccionesBienesActivasCasoDeUso;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    public VentasCompletasControlador(
        ILoggerPort loggerEventGrid,
        GuardarVentaCompletaCasoDeUso guardarVentaCompletaCasoDeUso,
        ActualizarVentaCompletaCasoDeUso actualizarVentaCompletaCasoDeUso,
        ConsultarVentasCompletasCasoDeUso consultarVentasCompletasCasoDeUso,
        ExcelExportVentasService excelExportService,
        ConsultarDireccionesBienesActivasCasoDeUso consultarDireccionesBienesActivasCasoDeUso,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _guardarVentaCompletaCasoDeUso = guardarVentaCompletaCasoDeUso ?? throw new ArgumentNullException(nameof(guardarVentaCompletaCasoDeUso));
        _actualizarVentaCompletaCasoDeUso = actualizarVentaCompletaCasoDeUso ?? throw new ArgumentNullException(nameof(actualizarVentaCompletaCasoDeUso));
        _consultarVentasCompletasCasoDeUso = consultarVentasCompletasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasCompletasCasoDeUso));
        _excelExportService = excelExportService ?? throw new ArgumentNullException(nameof(excelExportService));
        _consultarDireccionesBienesActivasCasoDeUso = consultarDireccionesBienesActivasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarDireccionesBienesActivasCasoDeUso));
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    /// <summary>
    /// Crea una venta completa con todas sus relaciones
    /// </summary>
    [HttpPost("ventas")]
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

            var resultado = await _guardarVentaCompletaCasoDeUso.EjecutarAsync(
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

            var resultado = await _actualizarVentaCompletaCasoDeUso.EjecutarAsync(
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
    [ProducesResponseType(typeof(RespuestaApi<ConsultarVentasCompletasResponseDto>), StatusCodes.Status200OK)]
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

            var respuestaRepositorio = await _consultarVentasCompletasCasoDeUso.EjecutarAsync(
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

        // 1. Extraer direcciones de bienes de las ventas consultadas directamente
        // Si una venta tiene inmuebles, es de tipo BIENES (independiente del IdGrupoProducto)
        var direccionesBienes = new List<string>();
        var ventasConInmuebles = ventas
            .Where(v => v.Venta.Activo && 
                       v.Inmuebles != null && 
                       v.Inmuebles.Count > 0)
            .ToList();

        foreach (var venta in ventasConInmuebles)
        {
            foreach (var inmueble in venta.Inmuebles)
            {
                var direccion = ConstruirDireccionCompleta(inmueble);
                if (!string.IsNullOrWhiteSpace(direccion) && 
                    direccion != "DIRECCIÓN NO ESPECIFICADA" &&
                    !direccionesBienes.Contains(direccion))
                {
                    direccionesBienes.Add(direccion);
                }
            }
        }

        // También consultar direcciones de bienes activas del endpoint (para ventas activas)
        var requestDirecciones = new ConsultarDireccionesBienesActivasRequest
        {
            NumeroIdentificacion = numeroIdentificacion,
            IdCompania = idCompania
        };

        var resultadoDirecciones = await _consultarDireccionesBienesActivasCasoDeUso.EjecutarAsync(
            requestDirecciones, cancellationToken);

        if (resultadoDirecciones.EsExitoso && resultadoDirecciones.Valor != null && 
            resultadoDirecciones.Valor.Direcciones != null)
        {
            // Combinar direcciones del endpoint con las extraídas de las ventas consultadas
            foreach (var direccion in resultadoDirecciones.Valor.Direcciones)
            {
                if (!string.IsNullOrWhiteSpace(direccion) && !direccionesBienes.Contains(direccion))
                {
                    direccionesBienes.Add(direccion);
                }
            }
        }

        validaciones.TieneDireccionesBienesActivas = direccionesBienes.Count > 0;
        validaciones.DireccionesBienesActivas = direccionesBienes.OrderBy(d => d).ToList();

        // 2. Calcular validaciones de ventas activas PERSONA/NATURAL
        // Una venta es de tipo PERSONA/NATURAL si:
        // - Es activa (Activo = true)
        // - NO tiene inmuebles (no es de tipo BIENES)
        // La presencia de inmuebles determina si es BIENES, no el IdGrupoProducto
        var ventasActivasPersonaNatural = ventas
            .Where(v => v.Venta.Activo &&
                       (v.Inmuebles == null || v.Inmuebles.Count == 0))
            .ToList();

        if (ventasActivasPersonaNatural.Count > 0)
        {
            validaciones.TieneVentasActivasPersonaNatural = true;
            // Obtener el nombre del plan desde el API de catálogos usando el idPlan de la venta
            var primeraVenta = ventasActivasPersonaNatural[0];
            var idPlan = primeraVenta.Venta.IdPlan;
            var idProducto = primeraVenta.Venta.IdProducto;
            var nombrePlan = await ObtenerNombrePlanAsync(idPlan, idProducto, idSponsor, cancellationToken);
            validaciones.NombreGrupoVentasActivasPersonaNatural = nombrePlan ?? $"Plan {idPlan}";
        }

        // 3. Calcular validaciones de ventas activas con inmuebles (BIENES)
        // Si tiene inmuebles, es de tipo BIENES (independiente del IdGrupoProducto)
        var ventasActivasConInmuebles = ventas
            .Where(v => v.Venta.Activo &&
                       v.Inmuebles != null && 
                       v.Inmuebles.Count > 0)
            .ToList();

        if (ventasActivasConInmuebles.Count > 0)
        {
            validaciones.TieneVentasActivasPersonaJuridica = true;
        }

        return validaciones;
    }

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
            var respuestaRepositorio = await _consultarVentasCompletasCasoDeUso.EjecutarAsync(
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

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombreArchivo);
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
            var catalogosBaseUrl = _configuration["CatalogosApi:BaseUrl"] ?? "http://localhost:7006";
            // Usar el idSponsor del request, o el valor por defecto de configuración
            var idSponsor = idSponsorRequest ?? _configuration.GetValue<long>("CatalogosApi:DefaultSponsorId", 9L);
            
            _loggerEventGrid.Info(
                "Iniciando consulta al API de catálogos para obtener nombre del plan",
                new Dictionary<string, string>
                {
                    { "IdPlan", idPlan.ToString() },
                    { "IdProducto", idProducto.ToString() },
                    { "IdSponsorRequest", idSponsorRequest?.ToString() ?? "null (usando default)" },
                    { "IdSponsorFinal", idSponsor.ToString() },
                    { "CatalogosBaseUrl", catalogosBaseUrl }
                });
            
            var httpClient = _httpClientFactory.CreateClient();
            httpClient.BaseAddress = new Uri(catalogosBaseUrl);
            httpClient.Timeout = TimeSpan.FromSeconds(5); // Timeout corto para no bloquear

            // Llamar al endpoint de planes con GET y query parameter idSponsor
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

            if (response.IsSuccessStatusCode)
            {
                var jsonOptions = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };
                
                // La respuesta es un RespuestaApi que contiene un array directo de planes en data
                var respuestaApi = await response.Content.ReadFromJsonAsync<RespuestaApi<List<PlanDto>>>(jsonOptions, cancellationToken);
                
                _loggerEventGrid.Info(
                    "Deserialización de respuesta del API de catálogos",
                    new Dictionary<string, string>
                    {
                        { "RespuestaApiEsNull", (respuestaApi == null).ToString() },
                        { "DataEsNull", (respuestaApi?.Data == null).ToString() },
                        { "TotalPlanes", respuestaApi?.Data?.Count.ToString() ?? "0" }
                    });
                
                if (respuestaApi?.Data != null && respuestaApi.Data.Count > 0)
                {
                    // Buscar el plan por plan_id (que es int en la respuesta)
                    var plan = respuestaApi.Data.FirstOrDefault(p => p.PlanId == idPlan);
                    
                    _loggerEventGrid.Info(
                        "Búsqueda del plan en la respuesta",
                        new Dictionary<string, string>
                        {
                            { "IdPlanBuscado", idPlan.ToString() },
                            { "PlanEncontrado", (plan != null).ToString() },
                            { "NombrePlan", plan?.PlanName ?? "N/A" },
                            { "IdsPlanesDisponibles", string.Join(",", respuestaApi.Data.Select(p => p.PlanId.ToString())) }
                        });
                    
                    if (plan != null && !string.IsNullOrWhiteSpace(plan.PlanName))
                    {
                        _loggerEventGrid.Info(
                            "Nombre del plan obtenido exitosamente",
                            new Dictionary<string, string>
                            {
                                { "IdPlan", idPlan.ToString() },
                                { "NombrePlan", plan.PlanName },
                                { "IdProducto", idProducto.ToString() }
                            });
                        return plan.PlanName;
                    }
                    else
                    {
                        _loggerEventGrid.Warning(
                            $"Plan con ID {idPlan} no encontrado en la respuesta del API de catálogos",
                            new Dictionary<string, string>
                            {
                                { "IdPlan", idPlan.ToString() },
                                { "IdProducto", idProducto.ToString() },
                                { "TotalPlanes", respuestaApi.Data.Count.ToString() },
                                { "IdsPlanesDisponibles", string.Join(",", respuestaApi.Data.Select(p => p.PlanId.ToString())) }
                            });
                    }
                }
                else
                {
                    var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
                    _loggerEventGrid.Warning(
                        "La respuesta del API de catálogos no contiene planes",
                        new Dictionary<string, string>
                        {
                            { "IdPlan", idPlan.ToString() },
                            { "IdProducto", idProducto.ToString() },
                            { "ResponseContent", responseContent.Length > 500 ? responseContent.Substring(0, 500) : responseContent }
                        });
                }
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _loggerEventGrid.Error(
                    $"Error al consultar el API de catálogos. Status: {response.StatusCode}",
                    null,
                    new Dictionary<string, string>
                    {
                        { "IdPlan", idPlan.ToString() },
                        { "IdProducto", idProducto.ToString() },
                        { "StatusCode", ((int)response.StatusCode).ToString() },
                        { "ErrorContent", errorContent.Length > 500 ? errorContent.Substring(0, 500) : errorContent }
                    });
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                $"No se pudo obtener el nombre del plan {idPlan} desde el API de catálogos",
                ex,
                new Dictionary<string, string>
                {
                    { "IdPlan", idPlan.ToString() },
                    { "IdProducto", idProducto.ToString() },
                    { "IdSponsorRequest", idSponsorRequest?.ToString() ?? "null" }
                });
        }

        return null;
    }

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
