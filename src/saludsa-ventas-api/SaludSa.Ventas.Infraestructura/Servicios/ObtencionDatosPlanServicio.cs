using System.Text.Json;
using Grpc.Core;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.Constantes;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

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
                    { ClavesLogging.IdPlan, idPlan.ToString() },
                    { ClavesLogging.IdEmpresa, idEmpresa.Value.ToString() }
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
                    { ClavesLogging.IdSponsor, idSponsor.ToString() },
                    { ClavesLogging.IdGrupoProducto, idGrupoProducto.ToString() },
                    { ClavesLogging.IdPlan, idPlan.ToString() }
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
                        { ClavesLogging.IdSponsor, idSponsor.ToString() },
                        { ClavesLogging.IdGrupoProducto, idGrupoProducto.ToString() },
                        { ClavesLogging.IdPlan, idPlan.ToString() }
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
                        { ClavesLogging.IdSponsor, idSponsor.ToString() },
                        { ClavesLogging.IdGrupoProducto, idGrupoProducto.ToString() },
                        { ClavesLogging.IdPlan, idPlan.ToString() },
                        { ClavesLogging.ResponseContent, respuestaGrpc.DatosJson != null && respuestaGrpc.DatosJson.Length > 500 ? string.Concat(respuestaGrpc.DatosJson.AsSpan(0, 500), "...") : respuestaGrpc.DatosJson ?? "null" }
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
                    { ClavesLogging.IdSponsor, idSponsor.ToString() },
                    { ClavesLogging.IdGrupoProducto, idGrupoProducto.ToString() },
                    { ClavesLogging.IdPlan, idPlan.ToString() },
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
                    { ClavesLogging.IdSponsor, idSponsor.ToString() },
                    { ClavesLogging.IdGrupoProducto, idGrupoProducto.ToString() },
                    { ClavesLogging.IdPlan, idPlan.ToString() }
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
                    { ClavesLogging.IdSponsor, idSponsor.ToString() },
                    { ClavesLogging.IdGrupoProducto, idGrupoProducto.ToString() },
                    { ClavesLogging.IdPlan, idPlan.ToString() },
                    { ClavesLogging.ResponseContent, responseContent.Length > 500 ? string.Concat(responseContent.AsSpan(0, 500), "...") : responseContent }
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
                    { ClavesLogging.IdSponsor, idSponsor.ToString() },
                    { ClavesLogging.IdPlan, idPlan.ToString() },
                    { ClavesLogging.EsPersona, esPersonaValue.ToString() },
                    { ClavesLogging.NombrePlan, resultado.nombrePlan ?? "null" }
                });
            
            return (esPersonaValue, resultado.nombrePlan);
        }
        else if (resultado.encontrado && !resultado.esPersona.HasValue)
        {
            _logger.Warning(
                "Plan encontrado en planes-con-precios pero no se pudo determinar el tipo (esPersona es null). El plan no tiene información de tipo (tipoProducto, plan_product_type_name, tipoCliente).",
                new Dictionary<string, string>
                {
                    { ClavesLogging.IdSponsor, idSponsor.ToString() },
                    { ClavesLogging.IdPlan, idPlan.ToString() },
                    { ClavesLogging.NombrePlan, resultado.nombrePlan ?? "null" }
                });
            
            return await ManejarFallbackTipoPlanAsync(idSponsor, idPlan, resultado.nombrePlan, idVentas, cancellationToken);
        }

        // Si no encontramos el plan, usar fallback
        _logger.Warning(
            $"Plan con IdPlan={idPlan} no encontrado en la respuesta de planes-con-precios.",
            new Dictionary<string, string>
            {
                { ClavesLogging.IdSponsor, idSponsor.ToString() },
                { ClavesLogging.IdPlan, idPlan.ToString() }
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
                { ClavesLogging.IdSponsor, idSponsor.ToString() },
                { ClavesLogging.IdPlan, idPlan.ToString() },
                { ClavesLogging.NombrePlan, nombrePlanDesdeCatalogo ?? "null" },
                { ClavesLogging.IdVentas, idVentas.ToString() }
            });
        
        if (idSponsor == 9)
        {
            _logger.Info(
                "IdSponsor = 9 detectado. Verificando inmuebles de la venta para determinar tipo de plan.",
                new Dictionary<string, string>
                {
                    { ClavesLogging.IdSponsor, idSponsor.ToString() },
                    { ClavesLogging.IdVentas, idVentas.ToString() },
                    { ClavesLogging.IdPlan, idPlan.ToString() }
                });
            
            var tieneInmuebles = await VerificarSiVentaTieneInmueblesAsync(idVentas, cancellationToken);
            var esPersona = !tieneInmuebles; // Si tiene inmuebles = BIENES (false), si no = PERSONA (true)
            
            _logger.Info(
                $"Tipo de plan determinado por verificación de inmuebles (idSponsor=9): {(esPersona ? "PERSONA" : "BIENES")}",
                new Dictionary<string, string>
                {
                    { ClavesLogging.IdSponsor, idSponsor.ToString() },
                    { ClavesLogging.IdVentas, idVentas.ToString() },
                    { ClavesLogging.IdPlan, idPlan.ToString() },
                    { ClavesLogging.EsPersona, esPersona.ToString() },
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
                { ClavesLogging.IdSponsor, idSponsor.ToString() },
                { ClavesLogging.IdPlan, idPlan.ToString() },
                { ClavesLogging.IdVentas, idVentas.ToString() }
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
                    { ClavesLogging.IdVentas, idVentas.ToString() }
                });
            
            // En caso de error, asumir que NO tiene inmuebles (es persona) para evitar errores
            return false;
        }
    }


    private static bool? BuscarTipoPlanEnRespuesta(JsonElement planesResponse, int idPlan)
    {
        var planesArray = ExtraerArrayPlanes(planesResponse);
        return planesArray.HasValue ? BuscarTipoPlanEnArray(planesArray.Value, idPlan) : null;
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
            (ClavesJson.PlanesAgrupados, "raíz.planesAgrupados"),
            (ClavesJson.Productos, "raíz.productos"),
            (ClavesJson.Planes, "raíz.planes")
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
        if (!planesResponse.TryGetProperty(ClavesJson.Data, out var dataElement))
            return null;

        var resultado = BuscarArrayEnPropiedad(dataElement, ClavesJson.PlanesAgrupados);
        if (resultado.HasValue)
            return resultado.Value;

        resultado = BuscarArrayEnPropiedad(dataElement, ClavesJson.Productos);
        if (resultado.HasValue)
            return resultado.Value;

        resultado = BuscarArrayEnPropiedad(dataElement, ClavesJson.Planes);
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
        if (!planesResponse.TryGetProperty(ClavesJson.Datos, out var datosElement))
            return null;

        var resultado = BuscarArrayEnPropiedad(datosElement, ClavesJson.PlanesAgrupados);
        if (resultado.HasValue)
            return resultado.Value;

        resultado = BuscarArrayEnPropiedad(datosElement, ClavesJson.Productos);
        if (resultado.HasValue)
            return resultado.Value;

        resultado = BuscarArrayEnPropiedad(datosElement, ClavesJson.Planes);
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
        if (plan.TryGetProperty(ClavesJson.Id, out var planIdElement))
        {
            planId = planIdElement.GetInt64();
        }
        else if (plan.TryGetProperty(ClavesJson.PlanIdAlt, out var planIdElement2))
        {
            planId = planIdElement2.GetInt64();
        }
        else if (plan.TryGetProperty(ClavesJson.PlanId, out var planIdElement3))
        {
            planId = planIdElement3.GetInt64();
        }

        if (!planId.HasValue || planId.Value != (long)idPlan)
        {
            return (false, null, null);
        }

        string? nombrePlan = null;
        if (plan.TryGetProperty(ClavesJson.NombrePlanJson, out var nombrePlanElement))
        {
            nombrePlan = nombrePlanElement.GetString();
        }
        else if (plan.TryGetProperty(ClavesJson.ClaveNombre, out var nombreElement))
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

    private static (bool encontrado, bool? esPersona, string? nombrePlan) BuscarPlanEnEstructuraAgrupada(JsonElement planAgrupado, int idPlan)
    {
        // Buscar en variantes
        if (!planAgrupado.TryGetProperty(ClavesJson.Variantes, out var variantesElement) || 
            variantesElement.ValueKind != JsonValueKind.Object)
        {
            return (false, null, null);
        }

        // Buscar en cada tipo de variante: contenido, estructura, contenidoEstructura
        var tiposVariante = new[] { ClavesJson.Contenido, ClavesJson.Estructura, ClavesJson.ContenidoEstructura };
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
        var periodicidades = new[] { ClavesJson.Mensual, ClavesJson.Anual };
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
        if (!precioElement.TryGetProperty(ClavesJson.PlanId, out var planIdElement) &&
            !precioElement.TryGetProperty(ClavesJson.PlanIdAlt, out planIdElement))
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
        if (precioElement.TryGetProperty(ClavesJson.NombrePlanJson, out var nombrePlanElement))
        {
            return nombrePlanElement.GetString();
        }
        
        if (planAgrupado.TryGetProperty(ClavesJson.NombrePlanJson, out var nombrePlanAgrupado))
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
        if (!plan.TryGetProperty(ClavesJson.Metadata, out var metadataElement))
            return null;

        if (!metadataElement.TryGetProperty(ClavesJson.TipoProducto, out var tipoProductoElement))
            return null;

        var tipoProducto = tipoProductoElement.GetString();
        if (string.IsNullOrWhiteSpace(tipoProducto))
            return null;

        return ConvertirTipoProductoATipoPlan(tipoProducto);
    }

    private static bool? BuscarTipoPlanPorPlanProductTypeName(JsonElement plan)
    {
        if (!plan.TryGetProperty(ClavesJson.PlanProductTypeName, out var planProductTypeElement))
            return null;

        var planProductType = planProductTypeElement.GetString();
        if (string.IsNullOrWhiteSpace(planProductType))
            return null;

        return ConvertirTipoProductoATipoPlan(planProductType);
    }

    private static bool? BuscarTipoPlanPorTipoCliente(JsonElement plan)
    {
        if (!plan.TryGetProperty(ClavesJson.TipoCliente, out var tipoClienteElement))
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
        if (!plan.TryGetProperty(ClavesJson.TipoProducto, out var tipoProductoDirecto))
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

    private static bool? BuscarTipoPlanEnArray(JsonElement planesArray, int idPlan)
    {
        foreach (var plan in planesArray.EnumerateArray())
        {
            var planId = ObtenerPlanIdDelElemento(plan);
            if (planId.HasValue && planId.Value == (long)idPlan)
            {
                return BuscarTipoPlanEnPlan(plan);
            }
        }
        return null;
    }

    private static long? ObtenerPlanIdDelElemento(JsonElement plan)
    {
        if (plan.TryGetProperty(ClavesJson.Id, out var planIdElement))
        {
            return planIdElement.GetInt64();
        }
        if (plan.TryGetProperty(ClavesJson.PlanIdAlt, out var planIdElement2))
        {
            return planIdElement2.GetInt64();
        }
        return null;
    }
}
