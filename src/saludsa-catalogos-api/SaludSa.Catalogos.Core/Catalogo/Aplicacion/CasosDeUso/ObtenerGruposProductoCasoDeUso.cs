using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using System.Text.Json;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener grupos de productos disponibles según sponsor y tipo de cliente
/// </summary>
public class ObtenerGruposProductoCasoDeUso : IObtenerGruposProductoCasoDeUso
{
    private readonly IServicioCache _cache;
    private readonly ILogger<ObtenerGruposProductoCasoDeUso> _logger;

    // Tipos de documento que identifican personas naturales
    private static readonly HashSet<string> TiposDocumentoPersonaNatural = new(StringComparer.OrdinalIgnoreCase)
    {
        "CEDULA",
        "CED",
        "PASAPORTE",
        "PAS",
        "IDENTIFICACION"
    };

    // Tipos de documento que identifican personas jurídicas
    private static readonly HashSet<string> TiposDocumentoPersonaJuridica = new(StringComparer.OrdinalIgnoreCase)
    {
        "RUC",
        "NIT",
        "TAX_ID"
    };

    public ObtenerGruposProductoCasoDeUso(
        IServicioCache cache,
        ILogger<ObtenerGruposProductoCasoDeUso> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    /// <summary>
    /// Ejecuta el caso de uso para obtener grupos de productos filtrados
    /// </summary>
    public async Task<ObtenerGruposProductoResultado> EjecutarAsync(
        ObtenerGruposProductoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Obteniendo grupos de productos para Sponsor {SponsorId}, TipoDocId: {TipoDocId}",
                request.SponsorId, request.TipoDocumentoId);

            // 1. Validar que el sponsor existe y está activo
            var validacionSponsor = await ValidarSponsorAsync(request.SponsorId, cancellationToken);
            if (!validacionSponsor.esValido)
            {
                return new ObtenerGruposProductoResultado(
                    Exitoso: false,
                    MensajeError: validacionSponsor.mensaje,
                    Errores: new List<string> { validacionSponsor.mensaje }
                );
            }

            // 2. Determinar tipo de cliente (persona natural o jurídica)
            var (exitoso, tipoCliente, mensajeError) = await DeterminarTipoClienteAsync(request.TipoDocumentoId, cancellationToken);
            
            if (!exitoso || string.IsNullOrEmpty(tipoCliente))
            {
                return new ObtenerGruposProductoResultado(
                    Exitoso: false,
                    MensajeError: mensajeError ?? "No se pudo determinar el tipo de cliente",
                    Errores: new List<string> { mensajeError ?? "Tipo de documento inválido" }
                );
            }
            
            _logger.LogInformation(
                "Tipo de cliente determinado: {TipoCliente} para tipo documento ID {TipoDocId}",
                tipoCliente, request.TipoDocumentoId);

            // 3. Obtener planes del sponsor desde caché
            var claveRedis = $"affinity:catalogos:planes:sponsor_id={request.SponsorId}";
            var jsonPlanes = await _cache.ObtenerRawAsync(claveRedis, cancellationToken);

            if (string.IsNullOrEmpty(jsonPlanes))
            {
                _logger.LogWarning(
                    "No se encontraron planes en caché para Sponsor {SponsorId}",
                    request.SponsorId);

                return new ObtenerGruposProductoResultado(
                    Exitoso: false,
                    MensajeError: $"No se encontraron planes disponibles para el sponsor {request.SponsorId}",
                    Errores: new List<string> 
                    { 
                        "Los planes no están precargados en caché",
                        "Verifique que el sponsor tenga planes configurados en Affinity"
                    }
                );
            }

            // 4. Parsear y procesar los planes
            var planesArray = JsonSerializer.Deserialize<JsonElement>(jsonPlanes);
            
            if (planesArray.ValueKind != JsonValueKind.Array)
            {
                _logger.LogError("Formato inválido de planes en Redis para Sponsor {SponsorId}", request.SponsorId);
                return new ObtenerGruposProductoResultado(
                    Exitoso: false,
                    MensajeError: "Error al procesar datos de planes",
                    Errores: new List<string> { "Formato de datos inválido en caché" }
                );
            }

            // 5. Extraer y filtrar grupos de productos
            var grupos = ExtraerGruposDeProductos(planesArray, tipoCliente, validacionSponsor.nombreSponsor);

            _logger.LogInformation(
                "Se encontraron {CantidadGrupos} grupos de productos para Sponsor {SponsorId}, TipoCliente: {TipoCliente}",
                grupos.Count, request.SponsorId, tipoCliente);

            // 6. Construir respuesta
            var respuesta = new ObtenerGruposProductoResponse
            {
                SponsorId = request.SponsorId,
                NombreSponsor = validacionSponsor.nombreSponsor,
                TipoCliente = tipoCliente,
                Grupos = grupos,
                TotalGrupos = grupos.Count
            };

            return new ObtenerGruposProductoResultado(
                Exitoso: true,
                Data: respuesta
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Error al obtener grupos de productos para Sponsor {SponsorId}",
                request.SponsorId);

            return new ObtenerGruposProductoResultado(
                Exitoso: false,
                MensajeError: "Error interno al procesar la solicitud",
                Errores: new List<string> { ex.Message }
            );
        }
    }

    /// <summary>
    /// Valida que el sponsor existe y está activo en el sistema
    /// </summary>
    private async Task<(bool esValido, string mensaje, string? nombreSponsor)> ValidarSponsorAsync(
        int sponsorId,
        CancellationToken cancellationToken)
    {
        try
        {
            // Obtener catálogo de empresas/sponsors desde caché
            var claveEmpresas = "affinity:catalogos:empresas";
            var jsonEmpresas = await _cache.ObtenerRawAsync(claveEmpresas, cancellationToken);

            if (string.IsNullOrEmpty(jsonEmpresas))
            {
                _logger.LogWarning("Catálogo de empresas no disponible en caché");
                return (false, "Sistema temporalmente no disponible. Intente nuevamente.", null);
            }

            var empresasArray = JsonSerializer.Deserialize<JsonElement>(jsonEmpresas);

            // Buscar el sponsor específico
            foreach (var empresa in empresasArray.EnumerateArray())
            {
                if (empresa.TryGetProperty("id", out var companyId))
                {
                    var id = ObtenerValorEntero(companyId);
                    
                    if (id == sponsorId)
                    {
                        // Verificar que esté activo
                        if (empresa.TryGetProperty("status", out var status))
                        {
                            var estadoStr = status.GetString();
                            if (estadoStr != null && !estadoStr.Equals("ACTIVO", StringComparison.OrdinalIgnoreCase))
                            {
                                return (false, $"El sponsor {sponsorId} no está activo", null);
                            }
                        }

                        // Verificar que sea sponsor (classification_id == 4)
                        if (empresa.TryGetProperty("classification_id", out var classification))
                        {
                            var classId = ObtenerValorEntero(classification);
                            if (classId != 4)
                            {
                                return (false, $"La empresa {sponsorId} no es un sponsor válido", null);
                            }
                        }

                        // Obtener nombre del sponsor
                        string? nombreSponsor = null;
                        if (empresa.TryGetProperty("name", out var nombre))
                        {
                            nombreSponsor = nombre.GetString();
                        }

                        return (true, "Sponsor válido", nombreSponsor);
                    }
                }
            }

            return (false, $"El sponsor {sponsorId} no existe en el sistema", null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al validar sponsor {SponsorId}", sponsorId);
            return (false, "Error al validar sponsor", null);
        }
    }

    /// <summary>
    /// Determina si el cliente es persona natural o jurídica según tipo de documento
    /// Busca el tipo de documento por ID en el catálogo de tipos de identificación
    /// </summary>
    /// <returns>Tupla con: (exitoso, tipoCliente, mensajeError)</returns>
    private async Task<(bool exitoso, string? tipoCliente, string? mensajeError)> DeterminarTipoClienteAsync(
        int tipoDocumentoId, 
        CancellationToken cancellationToken)
    {
        try
        {
            // Obtener catálogo de tipos de identificación desde Redis
            var claveTiposId = "affinity:catalogos:tiposIdentificacion";
            var jsonTiposId = await _cache.ObtenerRawAsync(claveTiposId, cancellationToken);
            
            if (string.IsNullOrEmpty(jsonTiposId))
            {
                _logger.LogError("El catálogo de tipos de identificación no está disponible en Redis");
                return (false, null, "El catálogo de tipos de identificación no está disponible");
            }

            var tiposArray = JsonSerializer.Deserialize<JsonElement>(jsonTiposId);
            
            // Buscar el tipo de documento por ID
            foreach (var tipo in tiposArray.EnumerateArray())
            {
                if (tipo.TryGetProperty("id", out var idProp))
                {
                    var id = ObtenerValorEntero(idProp);
                    if (id == tipoDocumentoId)
                    {
                        // ENCONTRADO - Determinar tipo de cliente
                        
                        // Intentar determinar por campo client_type si existe
                        if (tipo.TryGetProperty("client_type", out var clientType))
                        {
                            var tipoStr = clientType.GetString()?.ToUpperInvariant();
                            if (tipoStr != null)
                            {
                                if (tipoStr.Contains("JURIDICO") || tipoStr.Contains("JURIDICA"))
                                    return (true, "JURIDICO", null);
                                if (tipoStr.Contains("NATURAL"))
                                    return (true, "NATURAL", null);
                            }
                        }
                        
                        // Determinar por código del tipo de documento
                        if (tipo.TryGetProperty("code", out var code))
                        {
                            var codeStr = code.GetString()?.ToUpperInvariant();
                            if (codeStr != null)
                            {
                                if (TiposDocumentoPersonaJuridica.Contains(codeStr))
                                    return (true, "JURIDICO", null);
                                if (TiposDocumentoPersonaNatural.Contains(codeStr))
                                    return (true, "NATURAL", null);
                            }
                        }
                        
                        // Determinar por nombre del tipo de documento
                        if (tipo.TryGetProperty("name", out var nombre))
                        {
                            var nombreStr = nombre.GetString()?.ToUpperInvariant();
                            if (nombreStr != null)
                            {
                                if (TiposDocumentoPersonaJuridica.Contains(nombreStr))
                                    return (true, "JURIDICO", null);
                                if (TiposDocumentoPersonaNatural.Contains(nombreStr))
                                    return (true, "NATURAL", null);
                            }
                        }
                        
                        // El tipo existe pero no se pudo determinar el tipo de cliente
                        // Por defecto asumir NATURAL solo si el tipo SÍ EXISTE
                        _logger.LogWarning(
                            "Tipo de documento ID {TipoDocId} encontrado pero sin tipo de cliente definido. Asumiendo NATURAL",
                            tipoDocumentoId);
                        return (true, "NATURAL", null);
                    }
                }
            }
            
            // NO ENCONTRADO - El tipo de documento NO EXISTE en el catálogo
            _logger.LogWarning(
                "El tipo de documento con ID {TipoDocId} no existe en el catálogo de tipos de identificación",
                tipoDocumentoId);
            return (false, null, $"El tipo de documento con ID {tipoDocumentoId} no existe en el catálogo");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al buscar tipo de documento en catálogo. TipoDocId: {TipoDocId}", tipoDocumentoId);
            return (false, null, "Error al validar el tipo de documento");
        }
    }

    /// <summary>
    /// Extrae y agrupa los productos desde los planes, aplicando filtros
    /// </summary>
    private List<GrupoProductoDto> ExtraerGruposDeProductos(
        JsonElement planesArray,
        string tipoCliente,
        string? nombreSponsor)
    {
        var gruposDict = new Dictionary<int, GrupoProductoDto>();

        foreach (var plan in planesArray.EnumerateArray())
        {
            try
            {
                // Validar que el plan esté activo
                if (!EsPlanActivo(plan))
                {
                    continue;
                }

                // Validar que el plan aplique al tipo de cliente
                if (!AplicaAlTipoCliente(plan, tipoCliente))
                {
                    continue;
                }

                // Extraer información del grupo de producto
                var grupo = ExtraerInformacionGrupo(plan);
                
                if (grupo == null)
                {
                    continue;
                }

                // Agregar o actualizar el grupo (agregar productos del mismo grupo)
                if (gruposDict.ContainsKey(grupo.Id))
                {
                    gruposDict[grupo.Id].CantidadProductos++;
                }
                else
                {
                    grupo.CantidadProductos = 1;
                    gruposDict[grupo.Id] = grupo;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error al procesar un plan individual");
                // Continuar con los demás planes
                continue;
            }
        }

        // Ordenar grupos por el campo Orden y retornar
        return gruposDict.Values
            .OrderBy(g => g.Orden)
            .ThenBy(g => g.Nombre)
            .ToList();
    }

    /// <summary>
    /// Verifica si un plan está disponible para formularios (activo)
    /// </summary>
    private bool EsPlanActivo(JsonElement plan)
    {
        if (plan.TryGetProperty("is_available_for_form", out var isAvailable))
        {
            if (isAvailable.ValueKind == JsonValueKind.True)
                return true;
            if (isAvailable.ValueKind == JsonValueKind.False)
                return false;
                
            // Si es string
            var availableStr = isAvailable.GetString();
            return availableStr != null && availableStr.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        // Si no tiene el campo, asumir que no está disponible
        return false;
    }

    /// <summary>
    /// Verifica si el plan aplica al tipo de cliente especificado
    /// Affinity usa: plan_product_type_code = "P" (PERSONA) para NATURAL, "B" (BIENES) para JURIDICO
    /// </summary>
    private bool AplicaAlTipoCliente(JsonElement plan, string tipoCliente)
    {
        // En Affinity:
        // plan_product_type_code = "P" (PERSONA) → Persona NATURAL
        // plan_product_type_code = "B" (BIENES) → Persona JURIDICA (empresas)
        
        if (plan.TryGetProperty("plan_product_type_code", out var productTypeCode))
        {
            var code = productTypeCode.GetString()?.ToUpperInvariant();
            
            if (code == "P" && tipoCliente == "NATURAL")
            {
                return true;
            }
            
            if (code == "B" && tipoCliente == "JURIDICO")
            {
                return true;
            }
            
            return false;
        }

        // Si no tiene el campo, revisar por nombre
        if (plan.TryGetProperty("plan_product_type_name", out var productTypeName))
        {
            var nombre = productTypeName.GetString()?.ToUpperInvariant();
            
            if (nombre == "PERSONA" && tipoCliente == "NATURAL")
            {
                return true;
            }
            
            if (nombre == "BIENES" && tipoCliente == "JURIDICO")
            {
                return true;
            }
        }

        // Si no está especificado, no asumir nada (más seguro)
        return false;
    }

    /// <summary>
    /// Extrae la información del grupo de producto desde un plan
    /// Usa los campos reales que vienen de Affinity API
    /// </summary>
    private GrupoProductoDto? ExtraerInformacionGrupo(JsonElement plan)
    {
        try
        {
            // Extraer el ID del grupo (campo real en Affinity)
            if (!plan.TryGetProperty("product_group_id", out var groupIdProp))
            {
                return null;
            }

            var grupoId = ObtenerValorEntero(groupIdProp);
            if (!grupoId.HasValue || grupoId.Value <= 0)
            {
                return null;
            }

            // Extraer nombre del grupo (campo real en Affinity)
            string nombreGrupo = "Grupo sin nombre";
            if (plan.TryGetProperty("product_group_name", out var groupName))
            {
                nombreGrupo = groupName.GetString() ?? $"Grupo {grupoId}";
            }

            // Código del grupo: No viene en Affinity, usar el product_code como referencia
            string? codigoGrupo = null;
            if (plan.TryGetProperty("product_code", out var productCode))
            {
                codigoGrupo = productCode.GetString();
            }

            // Descripción del grupo: No viene en Affinity, dejar null
            string? descripcion = null;

            // Orden: No viene en Affinity, usar el ID del grupo como orden
            int orden = grupoId.Value;

            // Extraer tipo de cliente permitido basado en plan_product_type_code
            string? tipoClientePermitido = null;
            if (plan.TryGetProperty("plan_product_type_code", out var typeCode))
            {
                var code = typeCode.GetString();
                tipoClientePermitido = code == "P" ? "NATURAL" : code == "B" ? "JURIDICO" : null;
            }

            // Construir metadata adicional con información relevante de Affinity
            var metadata = new Dictionary<string, object>();
            
            // Agregar tipo de producto
            if (plan.TryGetProperty("plan_product_type_name", out var typeName))
            {
                var typeNameStr = typeName.GetString();
                if (!string.IsNullOrEmpty(typeNameStr))
                {
                    metadata["tipoProducto"] = typeNameStr;
                }
            }

            // Agregar si requiere digitalización
            if (plan.TryGetProperty("is_digitalization_required", out var requiresDigit))
            {
                if (requiresDigit.ValueKind == JsonValueKind.True || requiresDigit.ValueKind == JsonValueKind.False)
                {
                    metadata["requiereDigitalizacion"] = requiresDigit.GetBoolean();
                }
            }

            return new GrupoProductoDto
            {
                Id = grupoId.Value,
                Codigo = codigoGrupo,
                Nombre = nombreGrupo,
                Descripcion = descripcion,
                Orden = orden,
                Activo = true, // Si llegó aquí es porque is_available_for_form = true
                TipoCliente = tipoClientePermitido,
                CantidadProductos = 0, // Se actualizará después al agrupar
                Metadata = metadata.Any() ? metadata : null
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al extraer información de grupo de producto");
            return null;
        }
    }

    /// <summary>
    /// Obtiene un valor entero de un JsonElement que puede ser int o double
    /// </summary>
    private int? ObtenerValorEntero(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Number)
        {
            if (element.TryGetInt32(out var intValue))
            {
                return intValue;
            }

            if (element.TryGetDouble(out var doubleValue))
            {
                return (int)doubleValue;
            }
        }

        return null;
    }
}

