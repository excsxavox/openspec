using System.Text.Json;
using Grpc.Core;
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
    private readonly ICatalogosGrpcClient _catalogosGrpcClient;
    private readonly DependenciasRepositoriosVenta _repositorios;

    public ObtencionDatosPlanServicio(
        IServicioCatalogos servicioCatalogos,
        ILoggerPort logger,
        ICatalogosGrpcClient catalogosGrpcClient,
        DependenciasRepositoriosVenta repositorios)
    {
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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
                    { ClavesLoggingInfra.StatusCode, rpcEx.StatusCode.ToString() }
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
            _logger.Info(
                "Consultando catálogo de planes para obtener detail_plan_id",
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                    { ClavesLoggingInfra.IdGrupoProducto, idGrupoProducto.ToString() },
                    { ClavesLoggingInfra.IdPlan, idPlan.ToString() }
                });
            
            // 1. Obtener el JSON original de planes desde el catálogo (no planes-con-precios)
            // Este endpoint devuelve el JSON original de Affinity que contiene detail_plan_id
            var respuestaGrpc = await _catalogosGrpcClient.ObtenerCatalogoAsync(
                "planes",
                idSponsor,
                cancellationToken);
            
            // 2. Verificar que la respuesta gRPC sea exitosa (patrón estándar)
            if (!respuestaGrpc.Exito || string.IsNullOrWhiteSpace(respuestaGrpc.DatosJson))
            {
                _logger.Warning(
                    "La respuesta del catálogo de planes es null o no exitosa. No se puede obtener detail_plan_id.",
                    new Dictionary<string, string>
                    {
                        { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                        { ClavesLoggingInfra.IdGrupoProducto, idGrupoProducto.ToString() },
                        { ClavesLoggingInfra.IdPlan, idPlan.ToString() },
                        { "MensajeGrpc", respuestaGrpc.Mensaje ?? "null" }
                    });
                return null;
            }

            // 3. Deserializar la respuesta JSON (patrón estándar)
            var planesResponse = DeserializarRespuestaPlanes(respuestaGrpc.DatosJson, idSponsor, idGrupoProducto, idPlan);
            if (!planesResponse.HasValue)
            {
                return null;
            }

            // 4. Log de la respuesta recibida para diagnóstico
            var responseText = planesResponse.Value.GetRawText();
            var responsePreview = responseText.Length > 2000 ? string.Concat(responseText.AsSpan(0, 2000), "...") : responseText;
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

            // 5. Extraer detail_plan_id del JSON original de planes
            var detailPlanId = ExtraerDetailPlanIdDesdeRespuesta(planesResponse.Value, idPlan);
            
            if (!detailPlanId.HasValue)
            {
                LogWarningDetailPlanIdNoEncontrado(responseText, planesResponse.Value, idSponsor, idGrupoProducto, idPlan);
            }
            
            return detailPlanId;
        }
        catch (RpcException rpcEx)
        {
            LogErrorRpcException(rpcEx, idSponsor, idGrupoProducto, idPlan);
            return null;
        }
        catch (Exception ex)
        {
            LogErrorInesperado(ex, idSponsor, idGrupoProducto, idPlan);
            return null;
        }
    }

    private void LogErrorRpcException(RpcException rpcEx, long idSponsor, int idGrupoProducto, int idPlan)
    {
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
    }

    private void LogErrorInesperado(Exception ex, long idSponsor, int idGrupoProducto, int idPlan)
    {
        _logger.Error(
            "Error inesperado al consultar catálogo de planes para obtener detail_plan_id",
            ex,
            new Dictionary<string, string>
            {
                { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                { ClavesLoggingInfra.IdGrupoProducto, idGrupoProducto.ToString() },
                { ClavesLoggingInfra.IdPlan, idPlan.ToString() }
            });
    }

    private void LogWarningDetailPlanIdNoEncontrado(string responseText, JsonElement planesResponse, long idSponsor, int idGrupoProducto, int idPlan)
    {
        var responsePreview = responseText.Length > 2000 ? string.Concat(responseText.AsSpan(0, 2000), "...") : responseText;
        _logger.Warning(
            "No se encontró detail_plan_id en la respuesta del catálogo de planes",
            new Dictionary<string, string>
            {
                { ClavesLoggingInfra.IdSponsor, idSponsor.ToString() },
                { ClavesLoggingInfra.IdGrupoProducto, idGrupoProducto.ToString() },
                { ClavesLoggingInfra.IdPlan, idPlan.ToString() },
                { "ResponseStructure", planesResponse.ValueKind.ToString() },
                { "ResponsePreview", responsePreview }
            });
    }

    private static int? ExtraerDetailPlanIdDesdeRespuesta(JsonElement planesResponse, int idPlan)
    {
        var planesArray = ExtraerArrayPlanes(planesResponse);
        if (!planesArray.HasValue)
        {
            return null;
        }

        foreach (var plan in planesArray.Value.EnumerateArray())
        {
            var detailPlanId = BuscarDetailPlanIdEnPlan(plan, idPlan);
            if (detailPlanId.HasValue)
            {
                return detailPlanId;
            }
            
            var detailPlanIdEnVariantes = BuscarDetailPlanIdEnVariantes(plan, idPlan);
            if (detailPlanIdEnVariantes.HasValue)
            {
                return detailPlanIdEnVariantes;
            }
        }

        return null;
    }

    private static int? BuscarDetailPlanIdEnPlan(JsonElement plan, int idPlan)
    {
        var planIdInterno = ObtenerPlanIdDesdeElementoCompleto(plan);
        if (!planIdInterno.HasValue || planIdInterno.Value != (long)idPlan)
        {
            return null;
        }

        return BuscarDetailPlanIdDirecto(plan) ?? BuscarDetailPlanIdEnMetadata(plan);
    }

    private static int? BuscarDetailPlanIdDirecto(JsonElement plan)
    {
        // Buscar detail_plan_id (snake_case) - formato de Affinity
        if (plan.TryGetProperty(ClavesJsonInfra.DetailPlanIdSnakeCase, out var detailPlanIdElement) &&
            detailPlanIdElement.ValueKind == JsonValueKind.Number)
        {
            return detailPlanIdElement.GetInt32();
        }
        
        // Buscar detailPlanId (camelCase)
        if (plan.TryGetProperty(ClavesJsonInfra.DetailPlanIdCamelCase, out var detailPlanIdCamelElement) &&
            detailPlanIdCamelElement.ValueKind == JsonValueKind.Number)
        {
            return detailPlanIdCamelElement.GetInt32();
        }
        
        return null;
    }

    private static int? BuscarDetailPlanIdEnMetadata(JsonElement plan)
    {
        if (!plan.TryGetProperty(ClavesJsonInfra.Metadata, out var metadataElement) || 
            metadataElement.ValueKind != JsonValueKind.Object)
        {
            return null;
        }
        if (metadataElement.TryGetProperty(ClavesJsonInfra.DetailPlanIdSnakeCase, out var detailPlanIdFromMetadata) &&
            detailPlanIdFromMetadata.ValueKind == JsonValueKind.Number)
        {
            return detailPlanIdFromMetadata.GetInt32();
        }
        if (metadataElement.TryGetProperty(ClavesJsonInfra.DetailPlanIdCamelCase, out var detailPlanIdCamelFromMetadata) &&
            detailPlanIdCamelFromMetadata.ValueKind == JsonValueKind.Number)
        {
            return detailPlanIdCamelFromMetadata.GetInt32();
        }
        return null;
    }

    private static int? BuscarDetailPlanIdEnVariantes(JsonElement plan, int idPlan)
    {
        if (!plan.TryGetProperty(ClavesJsonInfra.Variantes, out var variantesElement) || 
            variantesElement.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var tiposVariante = new[] { ClavesJsonInfra.Contenido, ClavesJsonInfra.Estructura, ClavesJsonInfra.ContenidoEstructura };
        foreach (var tipoVariante in tiposVariante)
        {
            var detailPlanId = BuscarDetailPlanIdEnVarianteTipo(variantesElement, tipoVariante, idPlan);
            if (detailPlanId.HasValue)
            {
                return detailPlanId;
            }
        }
        return null;
    }

    private static int? BuscarDetailPlanIdEnVarianteTipo(JsonElement variantesElement, string tipoVariante, int idPlan)
    {
        if (!variantesElement.TryGetProperty(tipoVariante, out var varianteElement) || 
            varianteElement.ValueKind != JsonValueKind.Object ||
            !varianteElement.TryGetProperty(ClavesJsonInfra.Planes, out var planesVariante) || 
            planesVariante.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        foreach (var planVariante in planesVariante.EnumerateArray())
        {
            var planIdVariante = ObtenerPlanIdDesdeVariante(planVariante);
            if (planIdVariante.HasValue && planIdVariante.Value == (long)idPlan)
            {
                var detailPlanId = BuscarDetailPlanIdDirecto(planVariante) ?? BuscarDetailPlanIdEnMetadata(planVariante);
                if (detailPlanId.HasValue)
                {
                    return detailPlanId;
                }
            }
        }
        return null;
    }

    private static long? ObtenerPlanIdDesdeElementoCompleto(JsonElement plan)
    {
        // Buscar planId (camelCase)
        if (plan.TryGetProperty(ClavesJsonInfra.PlanId, out var planIdElement) &&
            planIdElement.ValueKind == JsonValueKind.Number)
        {
            return planIdElement.GetInt64();
        }
        
        // Buscar plan_id (snake_case) - IMPORTANTE: esto es lo que viene de Affinity
        if (plan.TryGetProperty(ClavesJsonInfra.PlanIdSnakeCase, out var planIdSnakeElement) &&
            planIdSnakeElement.ValueKind == JsonValueKind.Number)
        {
            return planIdSnakeElement.GetInt64();
        }
        
        // Buscar id (genérico)
        if (plan.TryGetProperty(ClavesJsonInfra.Id, out var idElement) &&
            idElement.ValueKind == JsonValueKind.Number)
        {
            return idElement.GetInt64();
        }
        
        return null;
    }

    private static long? ObtenerPlanIdDesdeVariante(JsonElement planVariante)
    {
        if (planVariante.TryGetProperty(ClavesJsonInfra.PlanId, out var planIdElement) &&
            planIdElement.ValueKind == JsonValueKind.Number)
        {
            return planIdElement.GetInt64();
        }
        if (planVariante.TryGetProperty(ClavesJsonInfra.Id, out var idElement) &&
            idElement.ValueKind == JsonValueKind.Number)
        {
            return idElement.GetInt64();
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
                    { ClavesLoggingInfra.StatusCode, rpcEx.StatusCode.ToString() }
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
            var planIdAffinity = BuscarPlanIdAffinityEnPlan(plan, idPlanInterno);
            if (planIdAffinity.HasValue)
            {
                return planIdAffinity;
            }
            
            var planIdAffinityEnVariantes = BuscarPlanIdAffinityEnVariantes(plan, idPlanInterno);
            if (planIdAffinityEnVariantes.HasValue)
            {
                return planIdAffinityEnVariantes;
            }
        }

        return null;
    }

    private static int? BuscarPlanIdAffinityEnPlan(JsonElement plan, int idPlanInterno)
    {
        var planIdInterno = ObtenerPlanIdDesdeElementoCompleto(plan);
        if (!planIdInterno.HasValue || planIdInterno.Value != (long)idPlanInterno)
        {
            return null;
        }

        if (plan.TryGetProperty(ClavesJsonInfra.PlanIdAlt, out var planIdAffinityElement) &&
            planIdAffinityElement.ValueKind == JsonValueKind.Number)
        {
            return planIdAffinityElement.GetInt32();
        }

        return BuscarPlanIdAffinityEnMetadata(plan);
    }

    private static int? BuscarPlanIdAffinityEnMetadata(JsonElement plan)
    {
        if (!plan.TryGetProperty(ClavesJsonInfra.Metadata, out var metadataElement) || 
            metadataElement.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (metadataElement.TryGetProperty(ClavesJsonInfra.PlanIdAlt, out var planIdFromMetadata) &&
            planIdFromMetadata.ValueKind == JsonValueKind.Number)
        {
            return planIdFromMetadata.GetInt32();
        }
        return null;
    }

    private static int? BuscarPlanIdAffinityEnVariantes(JsonElement plan, int idPlanInterno)
    {
        if (!plan.TryGetProperty(ClavesJsonInfra.Variantes, out var variantesElement) || 
            variantesElement.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var tiposVariante = new[] { ClavesJsonInfra.Contenido, ClavesJsonInfra.Estructura, ClavesJsonInfra.ContenidoEstructura };
        foreach (var tipoVariante in tiposVariante)
        {
            var planIdAffinity = BuscarPlanIdAffinityEnVarianteTipo(variantesElement, tipoVariante, idPlanInterno);
            if (planIdAffinity.HasValue)
            {
                return planIdAffinity;
            }
        }
        return null;
    }

    private static int? BuscarPlanIdAffinityEnVarianteTipo(JsonElement variantesElement, string tipoVariante, int idPlanInterno)
    {
        if (!variantesElement.TryGetProperty(tipoVariante, out var varianteElement) || 
            varianteElement.ValueKind != JsonValueKind.Object ||
            !varianteElement.TryGetProperty(ClavesJsonInfra.Planes, out var planesVariante) || 
            planesVariante.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        foreach (var planVariante in planesVariante.EnumerateArray())
        {
            var planIdVariante = ObtenerPlanIdDesdeVariante(planVariante);
            if (planIdVariante.HasValue && planIdVariante.Value == (long)idPlanInterno)
            {
                if (planVariante.TryGetProperty(ClavesJsonInfra.PlanIdAlt, out var planIdVarAffinity) &&
                    planIdVarAffinity.ValueKind == JsonValueKind.Number)
                {
                    return planIdVarAffinity.GetInt32();
                }
            }
        }
        return null;
    }

    private static bool BuscarSiPlanExisteEnRespuesta(JsonElement planesResponse, int idPlan)
    {
        var planesArray = ObtenerArrayDePlanes(planesResponse);
        if (!planesArray.HasValue)
        {
            return false;
        }

        return BuscarPlanEnArray(planesArray.Value, idPlan);
    }

    private static JsonElement? ObtenerArrayDePlanes(JsonElement planesResponse)
    {
        if (planesResponse.ValueKind == JsonValueKind.Array)
        {
            return planesResponse;
        }
        
        if (planesResponse.ValueKind == JsonValueKind.Object)
        {
            if (planesResponse.TryGetProperty("data", out var dataElement) && dataElement.ValueKind == JsonValueKind.Array)
            {
                return dataElement;
            }
            if (planesResponse.TryGetProperty("datos", out var datosElement) && datosElement.ValueKind == JsonValueKind.Array)
            {
                return datosElement;
            }
        }
        
        return null;
    }

    private static bool BuscarPlanEnArray(JsonElement planesArray, int idPlan)
    {
        foreach (var plan in planesArray.EnumerateArray())
        {
            var planId = ObtenerPlanIdDesdeElemento(plan);
            if (planId.HasValue && planId.Value == (long)idPlan)
            {
                return true;
            }
        }
        return false;
    }

    private static long? ObtenerPlanIdDesdeElemento(JsonElement plan)
    {
        if (plan.TryGetProperty(ClavesJsonInfra.PlanIdAlt, out var planIdElement))
        {
            return planIdElement.GetInt64();
        }
        if (plan.TryGetProperty("id", out var idElement))
        {
            return idElement.GetInt64();
        }
        return null;
    }

    private JsonElement? DeserializarRespuestaPlanes(string datosJson, long idSponsor, int idGrupoProducto, int idPlan)
    {
        try
        {
            var planesResponse = JsonSerializer.Deserialize<JsonElement>(datosJson);
            if (planesResponse.ValueKind == JsonValueKind.Null || planesResponse.ValueKind == JsonValueKind.Undefined)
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
            return planesResponse;
        }
        catch (JsonException jsonEx)
        {
            var previewJson = datosJson.Length > 2000 ? string.Concat(datosJson.AsSpan(0, 2000), "...") : datosJson;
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
            return null;
        }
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
