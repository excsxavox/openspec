using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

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

    private readonly ConsultarVentasCompletasCasoDeUso _consultarVentasCompletasCasoDeUso;
    private readonly ConsultarDireccionesBienesActivasCasoDeUso _consultarDireccionesBienesActivasCasoDeUso;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    public ConsultarVentasCompletasOrquestadoCasoDeUso(
        ConsultarVentasCompletasCasoDeUso consultarVentasCompletasCasoDeUso,
        ConsultarDireccionesBienesActivasCasoDeUso consultarDireccionesBienesActivasCasoDeUso,
        ILoggerPort loggerEventGrid,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration)
    {
        _consultarVentasCompletasCasoDeUso = consultarVentasCompletasCasoDeUso 
            ?? throw new ArgumentNullException(nameof(consultarVentasCompletasCasoDeUso));
        _consultarDireccionesBienesActivasCasoDeUso = consultarDireccionesBienesActivasCasoDeUso 
            ?? throw new ArgumentNullException(nameof(consultarDireccionesBienesActivasCasoDeUso));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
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

            // Consultar ventas completas
            var respuestaRepositorio = await _consultarVentasCompletasCasoDeUso.EjecutarAsync(
                filtrosNormalizados, request.Pagina, request.TamanoPagina, cancellationToken);

            _loggerEventGrid.Info("Respuesta del caso de uso obtenida", new Dictionary<string, string>
            {
                { "TotalRegistros", respuestaRepositorio.TotalRegistros?.ToString() ?? "null" },
                { "CantidadDatos", respuestaRepositorio.Datos?.Count.ToString() ?? "null" },
                { "EsPaginada", respuestaRepositorio.EsPaginada.ToString() }
            });

            // Calcular validaciones solo si se consultó por número de identificación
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

        var resultadoDirecciones = await _consultarDireccionesBienesActivasCasoDeUso.EjecutarAsync(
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
            var catalogosBaseUrl = _configuration["CatalogosApi:BaseUrl"];
            if (string.IsNullOrWhiteSpace(catalogosBaseUrl))
            {
                throw new InvalidOperationException(
                    "La configuración 'CatalogosApi:BaseUrl' no está definida. " +
                    "Debe configurarse en appsettings.json o en las variables de entorno.");
            }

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
