using System.Text.Json;
using Grpc.Core;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;
using ClavesLoggingInfra = SaludSa.Ventas.Infraestructura.Constantes.ClavesLogging;
using ClavesJsonInfra = SaludSa.Ventas.Infraestructura.Constantes.ClavesJson;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio para obtener datos de plan
/// </summary>
public class ObtencionDatosPlanServicio : IObtencionDatosPlanServicio
{
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly ILoggerPort _logger;
    private readonly ILogger<ObtencionDatosPlanServicio>? _loggerConsole;
    private readonly ICatalogosGrpcClient _catalogosGrpcClient;
    private readonly DependenciasRepositoriosVenta _repositorios;

    public ObtencionDatosPlanServicio(
        IServicioCatalogos servicioCatalogos,
        ILoggerPort logger,
        ICatalogosGrpcClient catalogosGrpcClient,
        DependenciasRepositoriosVenta repositorios,
        ILogger<ObtencionDatosPlanServicio>? loggerConsole = null)
    {
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _loggerConsole = loggerConsole;
        _catalogosGrpcClient = catalogosGrpcClient ?? throw new ArgumentNullException(nameof(catalogosGrpcClient));
        _repositorios = repositorios ?? throw new ArgumentNullException(nameof(repositorios));
    }

    public async Task<string?> ObtenerNombrePlanAsync(int idPlan, int? idEmpresa, CancellationToken cancellationToken = default)
    {
        if (!idEmpresa.HasValue)
        {
            return null;
        }

        try
        {
            var plan = await _servicioCatalogos.ObtenerPlanPorIdAsync((long)idPlan, (long)idEmpresa.Value, cancellationToken);
            return plan?.Nombre;
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error al obtener el nombre del plan desde el servicio de catálogos",
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.IdPlan, idPlan.ToString() },
                    { ClavesLoggingInfra.IdEmpresa, idEmpresa.Value.ToString() }
                });
            return null;
        }
    }

    public async Task<(bool esPersona, string? nombrePlan)> ObtenerTipoPlanYNombreDesdeCatalogoAsync(
        long idSponsor,
        int idGrupoProducto,
        int idPlan,
        Guid idVentas,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.Info(
                "Consultando planes-con-precios para determinar tipo de plan",
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                    { ClavesLoggingInfra.IdGrupoProducto, idGrupoProducto.ToString() },
                    { ClavesLoggingInfra.IdPlan, idPlan.ToString() }
                });
            
            var respuestaGrpc = await _catalogosGrpcClient.ObtenerPlanesConPreciosAsync(
                idSponsor,
                new List<long> { idGrupoProducto },
                null,
                null,
                cancellationToken);
            
            if (!respuestaGrpc.Exito || string.IsNullOrWhiteSpace(respuestaGrpc.DatosJson))
            {
                _logger.Warning(
                    "La respuesta de planes-con-precios es null. No se puede determinar tipo de plan desde este catálogo.",
                    new Dictionary<string, string>
                    {
                        { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                        { ClavesLoggingInfra.IdGrupoProducto, idGrupoProducto.ToString() },
                        { ClavesLoggingInfra.IdPlan, idPlan.ToString() }
                    });
                
                return await ManejarFallbackTipoPlanAsync(idSponsor, idPlan, null, idVentas, cancellationToken);
            }

            var planesResponse = DeserializarRespuestaPlanesConPrecios(respuestaGrpc.DatosJson, idSponsor, idGrupoProducto, idPlan);
            if (planesResponse == null)
            {
                _logger.Warning(
                    "No se pudo deserializar la respuesta de planes-con-precios. El JSON puede estar vacío o en formato incorrecto.",
                    new Dictionary<string, string>
                    {
                        { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                        { ClavesLoggingInfra.IdGrupoProducto, idGrupoProducto.ToString() },
                        { ClavesLoggingInfra.IdPlan, idPlan.ToString() },
                        { ClavesLoggingInfra.ResponseContent, respuestaGrpc.DatosJson != null && respuestaGrpc.DatosJson.Length > 500 ? string.Concat(respuestaGrpc.DatosJson.AsSpan(0, 500), "...") : respuestaGrpc.DatosJson ?? "null" }
                    });
                
                return await ManejarFallbackTipoPlanAsync(idSponsor, idPlan, null, idVentas, cancellationToken);
            }

            return await ProcesarRespuestaPlanesConPreciosAsync(planesResponse!.Value, idSponsor, idPlan, idVentas, cancellationToken);
        }
        catch (RpcException rpcEx)
        {
            _logger.Error(
                "Error gRPC al consultar planes-con-precios",
                rpcEx,
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                    { ClavesLoggingInfra.IdGrupoProducto, idGrupoProducto.ToString() },
                    { ClavesLoggingInfra.IdPlan, idPlan.ToString() },
                    { "StatusCode", rpcEx.StatusCode.ToString() }
                });
            
            return await ManejarFallbackTipoPlanAsync(idSponsor, idPlan, null, idVentas, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error inesperado al consultar planes-con-precios. Usando fallback",
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                    { ClavesLoggingInfra.IdGrupoProducto, idGrupoProducto.ToString() },
                    { ClavesLoggingInfra.IdPlan, idPlan.ToString() }
                });
            
            return await ManejarFallbackTipoPlanAsync(idSponsor, idPlan, null, idVentas, cancellationToken);
        }
    }
    private JsonElement? DeserializarRespuestaPlanesConPrecios(
        string responseContent,
        long idSponsor,
        int idGrupoProducto,
        int idPlan)
    {
        try
        {
            var jsonElement = JsonSerializer.Deserialize<JsonElement>(responseContent);
            
            return jsonElement;
        }
        catch (JsonException jsonEx)
        {
            _logger.Error(
                "Error al deserializar respuesta JSON del catálogo planes-con-precios",
                jsonEx,
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                    { ClavesLoggingInfra.IdGrupoProducto, idGrupoProducto.ToString() },
                    { ClavesLoggingInfra.IdPlan, idPlan.ToString() },
                    { ClavesLoggingInfra.ResponseContent, responseContent.Length > 500 ? string.Concat(responseContent.AsSpan(0, 500), "...") : responseContent }
                });
            return null;
        }
    }

    private async Task<(bool esPersona, string? nombrePlan)> ProcesarRespuestaPlanesConPreciosAsync(
        JsonElement planesResponse,
        long idSponsor,
        int idPlan,
        Guid idVentas,
        CancellationToken cancellationToken)
    {
        var planesArray = ExtraerArrayPlanes(planesResponse);
        var resultado = BuscarPlanEnPlanesConPrecios(planesArray, idPlan);

        if (resultado.encontrado && resultado.esPersona.HasValue)
        {
            bool esPersonaValue = resultado.esPersona.Value;
            
            _logger.Info(
                $"Tipo de plan encontrado en planes-con-precios: {(esPersonaValue ? "PERSONA" : "BIENES")}",
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                    { ClavesLoggingInfra.IdPlan, idPlan.ToString() },
                    { ClavesLoggingInfra.EsPersona, esPersonaValue.ToString() },
                    { ClavesLoggingInfra.NombrePlan, resultado.nombrePlan ?? "null" }
                });
            
            return (esPersonaValue, resultado.nombrePlan);
        }
        else if (resultado.encontrado && !resultado.esPersona.HasValue)
        {
            _logger.Warning(
                "Plan encontrado en planes-con-precios pero no se pudo determinar el tipo (esPersona es null). El plan no tiene información de tipo (tipoProducto, plan_product_type_name, tipoCliente).",
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                    { ClavesLoggingInfra.IdPlan, idPlan.ToString() },
                    { ClavesLoggingInfra.NombrePlan, resultado.nombrePlan ?? "null" }
                });
            
            return await ManejarFallbackTipoPlanAsync(idSponsor, idPlan, resultado.nombrePlan, idVentas, cancellationToken);
        }

        // Si no encontramos el plan, usar fallback
        _logger.Warning(
            $"Plan con IdPlan={idPlan} no encontrado en la respuesta de planes-con-precios.",
            new Dictionary<string, string>
            {
                { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                { ClavesLoggingInfra.IdPlan, idPlan.ToString() }
            });
        
        return await ManejarFallbackTipoPlanAsync(idSponsor, idPlan, null, idVentas, cancellationToken);
    }

    private async Task<(bool esPersona, string? nombrePlan)> ManejarFallbackTipoPlanAsync(
        long idSponsor,
        int idPlan,
        string? nombrePlanDesdeCatalogo,
        Guid idVentas,
        CancellationToken cancellationToken)
    {
        _logger.Warning(
            "No se pudo determinar el tipo de plan desde planes-con-precios.",
            new Dictionary<string, string>
            {
                { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                { ClavesLoggingInfra.IdPlan, idPlan.ToString() },
                { ClavesLoggingInfra.NombrePlan, nombrePlanDesdeCatalogo ?? "null" },
                { ClavesLoggingInfra.IdVentas, idVentas.ToString() }
            });
        
        if (idSponsor == 9)
        {
            _logger.Info(
                "IdSponsor = 9 detectado. Verificando inmuebles de la venta para determinar tipo de plan.",
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                    { ClavesLoggingInfra.IdVentas, idVentas.ToString() },
                    { ClavesLoggingInfra.IdPlan, idPlan.ToString() }
                });
            
            var tieneInmuebles = await VerificarSiVentaTieneInmueblesAsync(idVentas, cancellationToken);
            var esPersona = !tieneInmuebles; // Si tiene inmuebles = BIENES (false), si no = PERSONA (true)
            
            _logger.Info(
                $"Tipo de plan determinado por verificación de inmuebles (idSponsor=9): {(esPersona ? "PERSONA" : "BIENES")}",
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                    { ClavesLoggingInfra.IdVentas, idVentas.ToString() },
                    { ClavesLoggingInfra.IdPlan, idPlan.ToString() },
                    { ClavesLoggingInfra.EsPersona, esPersona.ToString() },
                    { "TieneInmuebles", tieneInmuebles.ToString() }
                });
            
            return (esPersona, nombrePlanDesdeCatalogo);
        }
        
        var mensajeError = $"No se pudo determinar el tipo de plan (persona/bienes) desde planes-con-precios. " +
            $"IdSponsor: {idSponsor}, IdPlan: {idPlan}. " +
            $"El plan no se encontró en la respuesta de planes-con-precios o no tiene información de tipo. " +
            $"Verifique que el plan existe en el catálogo y que tiene los campos necesarios para determinar si es de tipo PERSONA o BIENES.";
        
        _logger.Error(
            mensajeError,
            null,
            new Dictionary<string, string>
            {
                { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                { ClavesLoggingInfra.IdPlan, idPlan.ToString() },
                { ClavesLoggingInfra.IdVentas, idVentas.ToString() }
            });
        
        throw new InvalidOperationException(mensajeError);
    }

    private async Task<bool> VerificarSiVentaTieneInmueblesAsync(
        Guid idVentas,
        CancellationToken cancellationToken)
    {
        try
        {
            var inmuebles = await _repositorios.InmuebleRepositorio.ObtenerTodosPorIdVentasAsync(
                idVentas, cancellationToken);
            
            var tieneInmuebles = inmuebles != null && inmuebles.Count > 0;
            
            return tieneInmuebles;
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error al verificar si la venta tiene inmuebles",
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.IdVentas, idVentas.ToString() }
                });
            
            // En caso de error, asumir que NO tiene inmuebles (es persona) para evitar errores
            return false;
        }
    }


    private static JsonElement? ExtraerArrayPlanes(JsonElement planesResponse)
    {
        // Si la respuesta es directamente un array, retornarlo
        if (planesResponse.ValueKind == JsonValueKind.Array)
        {
            return planesResponse;
        }

        // Intentar estructura POST (data.planes o data.productos)
        var resultadoData = ExtraerArrayPlanesDesdeData(planesResponse);
        if (resultadoData.HasValue)
        {
            return resultadoData.Value;
        }

        // También intentar con "datos" (versión en español)
        var resultadoDatos = ExtraerArrayPlanesDesdeDatos(planesResponse);
        if (resultadoDatos.HasValue)
        {
            return resultadoDatos.Value;
        }

        // Intentar buscar productos o planes directamente en la raíz
        var resultadoRaiz = BuscarArrayEnRaiz(planesResponse);
        if (resultadoRaiz.HasValue)
        {
            return resultadoRaiz.Value;
        }

        return null;
    }

    private static JsonElement? BuscarArrayEnRaiz(JsonElement planesResponse)
    {
        var propiedadesRaiz = new[] 
        { 
            (ClavesJsonInfra.PlanesAgrupados, "raíz.planesAgrupados"),
            (ClavesJsonInfra.Productos, "raíz.productos"),
            (ClavesJsonInfra.Planes, "raíz.planes")
        };

        foreach (var (propiedad, _) in propiedadesRaiz)
        {
            var resultado = BuscarArrayEnPropiedad(planesResponse, propiedad);
            if (resultado.HasValue)
            {
                return resultado.Value;
            }
        }

        return null;
    }

    private static JsonElement? ExtraerArrayPlanesDesdeData(JsonElement planesResponse)
    {
        if (!planesResponse.TryGetProperty(ClavesJsonInfra.Data, out var dataElement))
            return null;

        var resultado = BuscarArrayEnPropiedad(dataElement, ClavesJsonInfra.PlanesAgrupados);
        if (resultado.HasValue)
            return resultado.Value;

        resultado = BuscarArrayEnPropiedad(dataElement, ClavesJsonInfra.Productos);
        if (resultado.HasValue)
            return resultado.Value;

        resultado = BuscarArrayEnPropiedad(dataElement, ClavesJsonInfra.Planes);
        if (resultado.HasValue)
            return resultado.Value;

        // Intentar estructura GET (data es array directamente)
        if (dataElement.ValueKind == JsonValueKind.Array)
        {
            return dataElement;
        }

        return null;
    }

    private static JsonElement? BuscarArrayEnPropiedad(JsonElement elemento, string nombrePropiedad)
    {
        if (elemento.TryGetProperty(nombrePropiedad, out var propiedadElement) && 
            propiedadElement.ValueKind == JsonValueKind.Array)
        {
            return propiedadElement;
        }
        return null;
    }

    private static JsonElement? ExtraerArrayPlanesDesdeDatos(JsonElement planesResponse)
    {
        if (!planesResponse.TryGetProperty(ClavesJsonInfra.Datos, out var datosElement))
            return null;

        var resultado = BuscarArrayEnPropiedad(datosElement, ClavesJsonInfra.PlanesAgrupados);
        if (resultado.HasValue)
            return resultado.Value;

        resultado = BuscarArrayEnPropiedad(datosElement, ClavesJsonInfra.Productos);
        if (resultado.HasValue)
            return resultado.Value;

        resultado = BuscarArrayEnPropiedad(datosElement, ClavesJsonInfra.Planes);
        if (resultado.HasValue)
            return resultado.Value;

        // Intentar estructura GET (datos es array directamente)
        if (datosElement.ValueKind == JsonValueKind.Array)
        {
            return datosElement;
        }

        return null;
    }

    private static (bool encontrado, bool? esPersona, string? nombrePlan) BuscarPlanEnPlanesConPrecios(JsonElement? planesArray, int idPlan)
    {
        if (!planesArray.HasValue || planesArray.Value.ValueKind != JsonValueKind.Array)
        {
            return (false, null, null);
        }

        foreach (var plan in planesArray.Value.EnumerateArray())
        {
            // Primero intentar estructura simple (planId directo)
            var resultadoSimple = BuscarPlanEnEstructuraSimple(plan, idPlan);
            if (resultadoSimple.encontrado)
            {
                return resultadoSimple;
            }

            // Si no se encontró en estructura simple, intentar estructura planesAgrupados (variantes anidadas)
            var resultadoAgrupado = BuscarPlanEnEstructuraAgrupada(plan, idPlan);
            if (resultadoAgrupado.encontrado)
            {
                return resultadoAgrupado;
            }
        }
        return (false, null, null);
    }

    private static (bool encontrado, bool? esPersona, string? nombrePlan) BuscarPlanEnEstructuraSimple(JsonElement plan, int idPlan)
    {
        // Buscar por "id" o "plan_id" según la estructura
        long? planId = null;
        if (plan.TryGetProperty(ClavesJsonInfra.Id, out var planIdElement))
        {
            planId = planIdElement.GetInt64();
        }
        else if (plan.TryGetProperty(ClavesJsonInfra.PlanIdAlt, out var planIdElement2))
        {
            planId = planIdElement2.GetInt64();
        }
        else if (plan.TryGetProperty(ClavesJsonInfra.PlanId, out var planIdElement3))
        {
            planId = planIdElement3.GetInt64();
        }

        if (!planId.HasValue || planId.Value != (long)idPlan)
        {
            return (false, null, null);
        }

        string? nombrePlan = null;
        if (plan.TryGetProperty(ClavesJsonInfra.NombrePlanJson, out var nombrePlanElement))
        {
            nombrePlan = nombrePlanElement.GetString();
        }
        else if (plan.TryGetProperty(ClavesJsonInfra.ClaveNombre, out var nombreElement))
        {
            nombrePlan = nombreElement.GetString();
        }

        // Buscar el tipo de plan en diferentes ubicaciones del JSON
        var tipoPlanResultado = BuscarTipoPlanEnPlan(plan);
        if (tipoPlanResultado.HasValue)
        {
            return (true, tipoPlanResultado.Value, nombrePlan);
        }

        // Si encontramos el plan pero no podemos determinar el tipo, retornar encontrado pero sin tipo
        return (true, null, nombrePlan);
    }

    public async Task<int?> ObtenerDetailPlanIdDesdeCatalogoAsync(
        long idSponsor,
        int idGrupoProducto,
        int idPlan,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var mensajeInicio = $"Consultando catálogo de planes (JSON original) para obtener detail_plan_id: idSponsor={idSponsor}, idGrupoProducto={idGrupoProducto}, idPlan={idPlan}";
            _logger.Info(
                "Consultando catálogo de planes para obtener detail_plan_id",
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                    { ClavesLoggingInfra.IdGrupoProducto, idGrupoProducto.ToString() },
                    { ClavesLoggingInfra.IdPlan, idPlan.ToString() }
                });
            _loggerConsole?.LogInformation(mensajeInicio);
            
            // 1. Obtener el JSON original de planes desde el catálogo (no planes-con-precios)
            // Este endpoint devuelve el JSON original de Affinity que contiene detail_plan_id
            var respuestaGrpc = await _catalogosGrpcClient.ObtenerCatalogoAsync(
                "planes",
                idSponsor,
                cancellationToken);
            
            // 2. Verificar que la respuesta gRPC sea exitosa (patrón estándar)
            if (!respuestaGrpc.Exito || string.IsNullOrWhiteSpace(respuestaGrpc.DatosJson))
            {
                var mensajeError = $"La respuesta gRPC del catálogo de planes no fue exitosa. Exito={respuestaGrpc.Exito}, Mensaje={respuestaGrpc.Mensaje ?? "Sin mensaje"}";
                _logger.Warning(
                    "La respuesta del catálogo de planes es null o no exitosa. No se puede obtener detail_plan_id.",
                    new Dictionary<string, string>
                    {
                        { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                        { ClavesLoggingInfra.IdGrupoProducto, idGrupoProducto.ToString() },
                        { ClavesLoggingInfra.IdPlan, idPlan.ToString() },
                        { "MensajeGrpc", respuestaGrpc.Mensaje ?? "null" }
                    });
                _loggerConsole?.LogWarning(mensajeError);
                return null;
            }

            // 3. Deserializar la respuesta JSON (patrón estándar)
            JsonElement? planesResponse;
            try
            {
                planesResponse = JsonSerializer.Deserialize<JsonElement>(respuestaGrpc.DatosJson);
            }
            catch (JsonException jsonEx)
            {
                var previewJson = respuestaGrpc.DatosJson.Length > 2000 ? string.Concat(respuestaGrpc.DatosJson.AsSpan(0, 2000), "...") : respuestaGrpc.DatosJson;
                var mensajeError = $"No se pudo deserializar la respuesta del catálogo de planes. JSON recibido (primeros 2000 chars): {previewJson}";
                _logger.Error(
                    "Error al deserializar respuesta JSON del catálogo de planes",
                    jsonEx,
                    new Dictionary<string, string>
                    {
                        { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                        { ClavesLoggingInfra.IdGrupoProducto, idGrupoProducto.ToString() },
                        { ClavesLoggingInfra.IdPlan, idPlan.ToString() },
                        { ClavesLoggingInfra.ResponseContent, previewJson }
                    });
                _loggerConsole?.LogError(jsonEx, mensajeError);
                return null;
            }

            if (!planesResponse.HasValue)
            {
                _logger.Warning(
                    "No se pudo deserializar la respuesta del catálogo de planes (resultado null)",
                    new Dictionary<string, string>
                    {
                        { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                        { ClavesLoggingInfra.IdGrupoProducto, idGrupoProducto.ToString() },
                        { ClavesLoggingInfra.IdPlan, idPlan.ToString() }
                    });
                return null;
            }

            // 4. Log de la respuesta recibida para diagnóstico
            var responseText = planesResponse.Value.GetRawText();
            var responsePreview = responseText.Length > 2000 ? string.Concat(responseText.AsSpan(0, 2000), "...") : responseText;
            var mensajeRespuesta = $"Respuesta gRPC exitosa del catálogo de planes. Estructura={planesResponse.Value.ValueKind}, Tamaño={responseText.Length} chars. Preview: {responsePreview}";
            _logger.Info(
                "Respuesta recibida del catálogo de planes para obtener detail_plan_id",
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                    { ClavesLoggingInfra.IdGrupoProducto, idGrupoProducto.ToString() },
                    { ClavesLoggingInfra.IdPlan, idPlan.ToString() },
                    { "ResponseStructure", planesResponse.Value.ValueKind.ToString() },
                    { "ResponsePreview", responsePreview }
                });
            _loggerConsole?.LogInformation(mensajeRespuesta);

            // 5. Extraer detail_plan_id del JSON original de planes
            var detailPlanId = ExtraerDetailPlanIdDesdeRespuesta(planesResponse.Value, idPlan);
            
            if (!detailPlanId.HasValue)
            {
                // Buscar si al menos se encontró el plan (aunque no tenga detail_plan_id)
                var planEncontrado = BuscarSiPlanExisteEnRespuesta(planesResponse.Value, idPlan);
                var mensajeNoEncontrado = planEncontrado
                    ? $"Se encontró el plan {idPlan} en el catálogo pero NO tiene el campo detail_plan_id. Verifique que el plan tenga este campo en Affinity."
                    : $"No se encontró el plan {idPlan} en el catálogo de planes para idSponsor={idSponsor}.";
                
                var previewCompleto = responseText.Length > 5000 ? string.Concat(responseText.AsSpan(0, 5000), "...") : responseText;
                _logger.Warning(
                    "No se encontró detail_plan_id en el catálogo de planes",
                    new Dictionary<string, string>
                    {
                        { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                        { ClavesLoggingInfra.IdGrupoProducto, idGrupoProducto.ToString() },
                        { ClavesLoggingInfra.IdPlan, idPlan.ToString() },
                        { "PlanEncontrado", planEncontrado.ToString() },
                        { "ResponsePreview", previewCompleto }
                    });
                _loggerConsole?.LogWarning($"{mensajeNoEncontrado} Respuesta completa (primeros 5000 chars): {previewCompleto}");
            }
            else
            {
                var mensajeExito = $"detail_plan_id encontrado: {detailPlanId.Value} para idPlan={idPlan}";
                _loggerConsole?.LogInformation(mensajeExito);
            }
            
            return detailPlanId;
        }
        catch (RpcException rpcEx)
        {
            var mensajeError = $"Error gRPC al consultar catálogo de planes: StatusCode={rpcEx.StatusCode}, Detail={rpcEx.Status.Detail}, idSponsor={idSponsor}, idGrupoProducto={idGrupoProducto}, idPlan={idPlan}";
            _logger.Error(
                "Error gRPC al consultar catálogo de planes para obtener detail_plan_id",
                rpcEx,
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                    { ClavesLoggingInfra.IdGrupoProducto, idGrupoProducto.ToString() },
                    { ClavesLoggingInfra.IdPlan, idPlan.ToString() },
                    { "StatusCode", rpcEx.StatusCode.ToString() },
                    { "Detail", rpcEx.Status.Detail ?? "null" }
                });
            _loggerConsole?.LogError(rpcEx, mensajeError);
            return null;
        }
        catch (Exception ex)
        {
            var mensajeError = $"Error inesperado al consultar catálogo de planes: {ex.Message}, idSponsor={idSponsor}, idGrupoProducto={idGrupoProducto}, idPlan={idPlan}";
            _logger.Error(
                "Error inesperado al consultar catálogo de planes para obtener detail_plan_id",
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                    { ClavesLoggingInfra.IdGrupoProducto, idGrupoProducto.ToString() },
                    { ClavesLoggingInfra.IdPlan, idPlan.ToString() }
                });
            _loggerConsole?.LogError(ex, mensajeError);
            return null;
        }
    }

    private static int? ExtraerDetailPlanIdDesdeRespuesta(JsonElement planesResponse, int idPlan)
    {
        // El JSON original de planes viene como array directo o dentro de "data"/"datos"
        JsonElement? planesArray = null;
        
        if (planesResponse.ValueKind == JsonValueKind.Array)
        {
            planesArray = planesResponse;
        }
        else if (planesResponse.ValueKind == JsonValueKind.Object)
        {
            if (planesResponse.TryGetProperty("data", out var dataElement) && dataElement.ValueKind == JsonValueKind.Array)
            {
                planesArray = dataElement;
            }
            else if (planesResponse.TryGetProperty("datos", out var datosElement) && datosElement.ValueKind == JsonValueKind.Array)
            {
                planesArray = datosElement;
            }
        }
        
        if (!planesArray.HasValue || planesArray.Value.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        foreach (var plan in planesArray.Value.EnumerateArray())
        {
            // Buscar el plan que coincida con idPlan
            // En el JSON original de Affinity, el campo es "plan_id"
            long? planId = null;
            if (plan.TryGetProperty("plan_id", out var planIdElement))
            {
                planId = planIdElement.GetInt64();
            }
            else if (plan.TryGetProperty(ClavesJsonInfra.Id, out var planIdElement2))
            {
                planId = planIdElement2.GetInt64();
            }
            else if (plan.TryGetProperty(ClavesJsonInfra.PlanIdAlt, out var planIdElement3))
            {
                planId = planIdElement3.GetInt64();
            }
            else if (plan.TryGetProperty(ClavesJsonInfra.PlanId, out var planIdElement4))
            {
                planId = planIdElement4.GetInt64();
            }

            // Log para diagnóstico: mostrar todos los planes encontrados
            var planJson = plan.GetRawText();
            var planIdStr = planId?.ToString() ?? "null";

            if (planId.HasValue && planId.Value == (long)idPlan)
            {
                // Plan encontrado - log del JSON completo para diagnóstico
                var planJsonCompleto = plan.GetRawText();
                
                // Buscar detail_plan_id en el plan encontrado (snake_case)
                if (plan.TryGetProperty("detail_plan_id", out var detailPlanIdElement))
                {
                    if (detailPlanIdElement.ValueKind == JsonValueKind.Number)
                    {
                        var detailPlanIdValue = detailPlanIdElement.GetInt32();
                        // Log de éxito
                        return detailPlanIdValue;
                    }
                    else
                    {
                        // Log: el campo existe pero no es número
                        var detailPlanIdStr = detailPlanIdElement.GetRawText();
                        // Continuar buscando en otros lugares
                    }
                }
                
                // También buscar en camelCase
                if (plan.TryGetProperty("detailPlanId", out var detailPlanIdCamelElement))
                {
                    if (detailPlanIdCamelElement.ValueKind == JsonValueKind.Number)
                    {
                        var detailPlanIdValue = detailPlanIdCamelElement.GetInt32();
                        return detailPlanIdValue;
                    }
                }
                
                // También buscar en metadata si existe
                if (plan.TryGetProperty(ClavesJsonInfra.Metadata, out var metadataElement) && 
                    metadataElement.ValueKind == JsonValueKind.Object)
                {
                    if (metadataElement.TryGetProperty("detail_plan_id", out var detailPlanIdFromMetadata))
                    {
                        if (detailPlanIdFromMetadata.ValueKind == JsonValueKind.Number)
                        {
                            return detailPlanIdFromMetadata.GetInt32();
                        }
                    }
                    if (metadataElement.TryGetProperty("detailPlanId", out var detailPlanIdFromMetadataCamel))
                    {
                        if (detailPlanIdFromMetadataCamel.ValueKind == JsonValueKind.Number)
                        {
                            return detailPlanIdFromMetadataCamel.GetInt32();
                        }
                    }
                }
                
                // Si llegamos aquí, el plan se encontró pero no tiene detail_plan_id
                // Log del JSON completo del plan para diagnóstico
                // Esto se logueará en el método que llama cuando detailPlanId es null
            }

            // Buscar en variantes si existe estructura agrupada
            if (plan.TryGetProperty(ClavesJsonInfra.Variantes, out var variantesElement) && 
                variantesElement.ValueKind == JsonValueKind.Object)
            {
                var tiposVariante = new[] { ClavesJsonInfra.Contenido, ClavesJsonInfra.Estructura, ClavesJsonInfra.ContenidoEstructura };
                foreach (var tipoVariante in tiposVariante)
                {
                    if (variantesElement.TryGetProperty(tipoVariante, out var varianteElement) && 
                        varianteElement.ValueKind == JsonValueKind.Object)
                    {
                        if (varianteElement.TryGetProperty(ClavesJsonInfra.Planes, out var planesVariante) && 
                            planesVariante.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var planVariante in planesVariante.EnumerateArray())
                            {
                                long? planIdVariante = null;
                                if (planVariante.TryGetProperty(ClavesJsonInfra.Id, out var planIdVarElement) && 
                                    planIdVarElement.ValueKind == JsonValueKind.Number)
                                {
                                    planIdVariante = planIdVarElement.GetInt64();
                                }
                                else if (planVariante.TryGetProperty(ClavesJsonInfra.PlanIdAlt, out var planIdVarElement2) && 
                                         planIdVarElement2.ValueKind == JsonValueKind.Number)
                                {
                                    planIdVariante = planIdVarElement2.GetInt64();
                                }

                                if (planIdVariante.HasValue && planIdVariante.Value == (long)idPlan)
                                {
                                    // Buscar detail_plan_id en snake_case
                                    if (planVariante.TryGetProperty("detail_plan_id", out var detailPlanIdVarElement))
                                    {
                                        if (detailPlanIdVarElement.ValueKind == JsonValueKind.Number)
                                        {
                                            return detailPlanIdVarElement.GetInt32();
                                        }
                                    }
                                    
                                    // Buscar detail_plan_id en camelCase
                                    if (planVariante.TryGetProperty("detailPlanId", out var detailPlanIdVarElementCamel))
                                    {
                                        if (detailPlanIdVarElementCamel.ValueKind == JsonValueKind.Number)
                                        {
                                            return detailPlanIdVarElementCamel.GetInt32();
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        return null;
    }

    public async Task<int?> ObtenerPlanIdAffinityDesdeCatalogoAsync(
        long idSponsor,
        int idGrupoProducto,
        int idPlanInterno,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.Info(
                "Consultando catálogo planes-con-precios para obtener plan_id de Affinity",
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                    { ClavesLoggingInfra.IdGrupoProducto, idGrupoProducto.ToString() },
                    { ClavesLoggingInfra.IdPlan, idPlanInterno.ToString() }
                });
            
            // Consultar planes-con-precios que tiene el mapeo entre ID interno y plan_id de Affinity
            var respuestaGrpc = await _catalogosGrpcClient.ObtenerPlanesConPreciosAsync(
                idSponsor,
                new List<long> { idGrupoProducto },
                null,
                null,
                cancellationToken);
            
            if (!respuestaGrpc.Exito || string.IsNullOrWhiteSpace(respuestaGrpc.DatosJson))
            {
                _logger.Warning(
                    "La respuesta de planes-con-precios es null o no exitosa. No se puede obtener plan_id de Affinity.",
                    new Dictionary<string, string>
                    {
                        { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                        { ClavesLoggingInfra.IdGrupoProducto, idGrupoProducto.ToString() },
                        { ClavesLoggingInfra.IdPlan, idPlanInterno.ToString() }
                    });
                return null;
            }

            var planesResponse = DeserializarRespuestaPlanesConPrecios(respuestaGrpc.DatosJson, idSponsor, idGrupoProducto, idPlanInterno);
            if (planesResponse == null)
            {
                return null;
            }

            // Buscar el plan_id de Affinity en la respuesta
            var planIdAffinity = ExtraerPlanIdAffinityDesdeRespuesta(planesResponse.Value, idPlanInterno);
            
            if (planIdAffinity.HasValue)
            {
                _logger.Info(
                    "plan_id de Affinity encontrado",
                    new Dictionary<string, string>
                    {
                        { ClavesLoggingInfra.IdPlan, idPlanInterno.ToString() },
                        { "PlanIdAffinity", planIdAffinity.Value.ToString() }
                    });
            }
            else
            {
                _logger.Warning(
                    "No se encontró plan_id de Affinity para el ID interno",
                    new Dictionary<string, string>
                    {
                        { ClavesLoggingInfra.IdPlan, idPlanInterno.ToString() }
                    });
            }
            
            return planIdAffinity;
        }
        catch (RpcException rpcEx)
        {
            _logger.Error(
                "Error gRPC al consultar planes-con-precios para obtener plan_id de Affinity",
                rpcEx,
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                    { ClavesLoggingInfra.IdGrupoProducto, idGrupoProducto.ToString() },
                    { ClavesLoggingInfra.IdPlan, idPlanInterno.ToString() },
                    { "StatusCode", rpcEx.StatusCode.ToString() }
                });
            return null;
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error inesperado al consultar planes-con-precios para obtener plan_id de Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                    { ClavesLoggingInfra.IdGrupoProducto, idGrupoProducto.ToString() },
                    { ClavesLoggingInfra.IdPlan, idPlanInterno.ToString() }
                });
            return null;
        }
    }

    private static int? ExtraerPlanIdAffinityDesdeRespuesta(JsonElement planesResponse, int idPlanInterno)
    {
        var planesArray = ExtraerArrayPlanes(planesResponse);
        if (!planesArray.HasValue || planesArray.Value.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        foreach (var plan in planesArray.Value.EnumerateArray())
        {
            // Buscar el plan que coincida con el ID interno
            long? planIdInterno = null;
            if (plan.TryGetProperty(ClavesJsonInfra.Id, out var planIdElement))
            {
                planIdInterno = planIdElement.GetInt64();
            }
            else if (plan.TryGetProperty(ClavesJsonInfra.PlanIdAlt, out var planIdElement2))
            {
                planIdInterno = planIdElement2.GetInt64();
            }
            else if (plan.TryGetProperty(ClavesJsonInfra.PlanId, out var planIdElement3))
            {
                planIdInterno = planIdElement3.GetInt64();
            }

            if (planIdInterno.HasValue && planIdInterno.Value == (long)idPlanInterno)
            {
                // Plan encontrado, ahora buscar el plan_id de Affinity
                // En planes-con-precios, el plan_id de Affinity puede estar en diferentes lugares
                if (plan.TryGetProperty("plan_id", out var planIdAffinityElement))
                {
                    if (planIdAffinityElement.ValueKind == JsonValueKind.Number)
                    {
                        return planIdAffinityElement.GetInt32();
                    }
                }
                
                // También buscar en metadata si existe
                if (plan.TryGetProperty(ClavesJsonInfra.Metadata, out var metadataElement) && 
                    metadataElement.ValueKind == JsonValueKind.Object)
                {
                    if (metadataElement.TryGetProperty("plan_id", out var planIdFromMetadata))
                    {
                        if (planIdFromMetadata.ValueKind == JsonValueKind.Number)
                        {
                            return planIdFromMetadata.GetInt32();
                        }
                    }
                }
            }

            // Buscar en variantes si existe estructura agrupada
            if (plan.TryGetProperty(ClavesJsonInfra.Variantes, out var variantesElement) && 
                variantesElement.ValueKind == JsonValueKind.Object)
            {
                var tiposVariante = new[] { ClavesJsonInfra.Contenido, ClavesJsonInfra.Estructura, ClavesJsonInfra.ContenidoEstructura };
                foreach (var tipoVariante in tiposVariante)
                {
                    if (variantesElement.TryGetProperty(tipoVariante, out var varianteElement) && 
                        varianteElement.ValueKind == JsonValueKind.Object)
                    {
                        if (varianteElement.TryGetProperty(ClavesJsonInfra.Planes, out var planesVariante) && 
                            planesVariante.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var planVariante in planesVariante.EnumerateArray())
                            {
                                long? planIdVariante = null;
                                if (planVariante.TryGetProperty(ClavesJsonInfra.Id, out var planIdVarElement))
                                {
                                    planIdVariante = planIdVarElement.GetInt64();
                                }
                                else if (planVariante.TryGetProperty(ClavesJsonInfra.PlanIdAlt, out var planIdVarElement2))
                                {
                                    planIdVariante = planIdVarElement2.GetInt64();
                                }

                                if (planIdVariante.HasValue && planIdVariante.Value == (long)idPlanInterno)
                                {
                                    // Buscar plan_id en el plan de la variante
                                    if (planVariante.TryGetProperty("plan_id", out var planIdVarAffinity))
                                    {
                                        if (planIdVarAffinity.ValueKind == JsonValueKind.Number)
                                        {
                                            return planIdVarAffinity.GetInt32();
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        return null;
    }

    private static bool BuscarSiPlanExisteEnRespuesta(JsonElement planesResponse, int idPlan)
    {
        JsonElement? planesArray = null;
        
        if (planesResponse.ValueKind == JsonValueKind.Array)
        {
            planesArray = planesResponse;
        }
        else if (planesResponse.ValueKind == JsonValueKind.Object)
        {
            if (planesResponse.TryGetProperty("data", out var dataElement) && dataElement.ValueKind == JsonValueKind.Array)
            {
                planesArray = dataElement;
            }
            else if (planesResponse.TryGetProperty("datos", out var datosElement) && datosElement.ValueKind == JsonValueKind.Array)
            {
                planesArray = datosElement;
            }
        }
        
        if (!planesArray.HasValue || planesArray.Value.ValueKind != JsonValueKind.Array)
        {
            return false;
        }

        foreach (var plan in planesArray.Value.EnumerateArray())
        {
            long? planId = null;
            if (plan.TryGetProperty("plan_id", out var planIdElement))
            {
                planId = planIdElement.GetInt64();
            }
            else if (plan.TryGetProperty("id", out var idElement))
            {
                planId = idElement.GetInt64();
            }

            if (planId.HasValue && planId.Value == (long)idPlan)
            {
                return true;
            }
        }

        return false;
    }

    private static (bool encontrado, bool? esPersona, string? nombrePlan) BuscarPlanEnEstructuraAgrupada(JsonElement planAgrupado, int idPlan)
    {
        // Buscar en variantes
        if (!planAgrupado.TryGetProperty(ClavesJsonInfra.Variantes, out var variantesElement) || 
            variantesElement.ValueKind != JsonValueKind.Object)
        {
            return (false, null, null);
        }

        // Buscar en cada tipo de variante: contenido, estructura, contenidoEstructura
        var tiposVariante = new[] { ClavesJsonInfra.Contenido, ClavesJsonInfra.Estructura, ClavesJsonInfra.ContenidoEstructura };
        foreach (var tipoVariante in tiposVariante)
        {
            var resultado = BuscarPlanEnVariante(variantesElement, tipoVariante, planAgrupado, idPlan);
            if (resultado.encontrado)
            {
                return resultado;
            }
        }

        return (false, null, null);
    }

    private static (bool encontrado, bool? esPersona, string? nombrePlan) BuscarPlanEnVariante(
        JsonElement variantesElement, 
        string tipoVariante, 
        JsonElement planAgrupado, 
        int idPlan)
    {
        if (!variantesElement.TryGetProperty(tipoVariante, out var varianteElement) ||
            varianteElement.ValueKind != JsonValueKind.Object)
        {
            return (false, null, null);
        }

        // Buscar en mensual y anual
        var periodicidades = new[] { ClavesJsonInfra.Mensual, ClavesJsonInfra.Anual };
        foreach (var periodicidad in periodicidades)
        {
            var resultado = BuscarPlanEnPeriodicidad(varianteElement, periodicidad, planAgrupado, idPlan);
            if (resultado.encontrado)
            {
                return resultado;
            }
        }

        return (false, null, null);
    }

    private static (bool encontrado, bool? esPersona, string? nombrePlan) BuscarPlanEnPeriodicidad(
        JsonElement varianteElement,
        string periodicidad,
        JsonElement planAgrupado,
        int idPlan)
    {
        if (!varianteElement.TryGetProperty(periodicidad, out var precioElement) ||
            precioElement.ValueKind != JsonValueKind.Object)
        {
            return (false, null, null);
        }

        // Buscar planId en el elemento de precio
        if (!precioElement.TryGetProperty(ClavesJsonInfra.PlanId, out var planIdElement) &&
            !precioElement.TryGetProperty(ClavesJsonInfra.PlanIdAlt, out planIdElement))
        {
            return (false, null, null);
        }

        var planId = planIdElement.GetInt64();
        if (planId != (long)idPlan)
        {
            return (false, null, null);
        }

        // Plan encontrado, extraer información
        var nombrePlan = ExtraerNombrePlan(precioElement, planAgrupado);

        // Buscar el tipo de plan en el planAgrupado (no en el precio)
        var tipoPlanResultado = BuscarTipoPlanEnPlan(planAgrupado);
        if (tipoPlanResultado.HasValue)
        {
            return (true, tipoPlanResultado.Value, nombrePlan);
        }

        // Si encontramos el plan pero no podemos determinar el tipo
        return (true, null, nombrePlan);
    }

    private static string? ExtraerNombrePlan(JsonElement precioElement, JsonElement planAgrupado)
    {
        if (precioElement.TryGetProperty(ClavesJsonInfra.NombrePlanJson, out var nombrePlanElement))
        {
            return nombrePlanElement.GetString();
        }
        
        if (planAgrupado.TryGetProperty(ClavesJsonInfra.NombrePlanJson, out var nombrePlanAgrupado))
        {
            return nombrePlanAgrupado.GetString();
        }

        return null;
    }

    private static bool? BuscarTipoPlanEnPlan(JsonElement plan)
    {
        var resultado = BuscarTipoPlanEnMetadata(plan);
        if (resultado.HasValue)
        {
            return resultado.Value;
        }

        resultado = BuscarTipoPlanPorPlanProductTypeName(plan);
        if (resultado.HasValue)
        {
            return resultado.Value;
        }

        resultado = BuscarTipoPlanPorTipoCliente(plan);
        if (resultado.HasValue)
        {
            return resultado.Value;
        }

        resultado = BuscarTipoPlanPorTipoProducto(plan);
        if (resultado.HasValue)
        {
            return resultado.Value;
        }

        return null;
    }

    private static bool? BuscarTipoPlanEnMetadata(JsonElement plan)
    {
        if (!plan.TryGetProperty(ClavesJsonInfra.Metadata, out var metadataElement))
            return null;

        if (!metadataElement.TryGetProperty(ClavesJsonInfra.TipoProducto, out var tipoProductoElement))
            return null;

        var tipoProducto = tipoProductoElement.GetString();
        if (string.IsNullOrWhiteSpace(tipoProducto))
            return null;

        return ConvertirTipoProductoATipoPlan(tipoProducto);
    }

    private static bool? BuscarTipoPlanPorPlanProductTypeName(JsonElement plan)
    {
        if (!plan.TryGetProperty(ClavesJsonInfra.PlanProductTypeName, out var planProductTypeElement))
            return null;

        var planProductType = planProductTypeElement.GetString();
        if (string.IsNullOrWhiteSpace(planProductType))
            return null;

        return ConvertirTipoProductoATipoPlan(planProductType);
    }

    private static bool? BuscarTipoPlanPorTipoCliente(JsonElement plan)
    {
        if (!plan.TryGetProperty(ClavesJsonInfra.TipoCliente, out var tipoClienteElement))
            return null;

        var tipoCliente = tipoClienteElement.GetString();
        if (string.IsNullOrWhiteSpace(tipoCliente))
            return null;

        var tipoClienteUpper = tipoCliente.ToUpperInvariant();
        if (tipoClienteUpper == ValoresTipoPlan.Natural)
            return true;
        if (tipoClienteUpper == ValoresTipoPlan.Juridica || tipoClienteUpper == ValoresTipoPlan.JuridicaConAcento)
            return false;

        return null;
    }

    private static bool? BuscarTipoPlanPorTipoProducto(JsonElement plan)
    {
        if (!plan.TryGetProperty(ClavesJsonInfra.TipoProducto, out var tipoProductoDirecto))
            return null;

        var tipoProducto = tipoProductoDirecto.GetString();
        if (string.IsNullOrWhiteSpace(tipoProducto))
            return null;

        return ConvertirTipoProductoATipoPlan(tipoProducto);
    }

    private static bool? ConvertirTipoProductoATipoPlan(string tipoProducto)
    {
        var tipoProductoUpper = tipoProducto.ToUpperInvariant();
        if (tipoProductoUpper == ValoresTipoPlan.Persona)
            return true;
        if (tipoProductoUpper == ValoresTipoPlan.Bienes || tipoProductoUpper == ValoresTipoPlan.Propiedad || tipoProductoUpper == ValoresTipoPlan.Propiedades)
            return false;
        return null;
    }


}
