using Microsoft.Extensions.Logging;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Grpc.Clientes;
using GrpcContratos = SaludSa.Compartido.Grpc.Contratos;
using System.Text.Json;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

/// <summary>
/// Servicio para mapear FilaCargaMasivaDto a CrearUsuarioSolicitud
/// </summary>
public class BulkLoadMapperService
{
    private static readonly JsonSerializerOptions JsonOptionsCaseInsensitive = new JsonSerializerOptions
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IServicioPerfilUsuario _servicioPerfilUsuario;
    private readonly IJerarquiaZonaRepositorio _jerarquiaZonaRepositorio;
    private readonly ILugarRepositorio _lugarRepositorio;
    private readonly ICatalogosGrpcClient _catalogosGrpcClient;
    private readonly ILogger<BulkLoadMapperService> _logger;

    public BulkLoadMapperService(
        IServicioPerfilUsuario servicioPerfilUsuario,
        IJerarquiaZonaRepositorio jerarquiaZonaRepositorio,
        ILugarRepositorio lugarRepositorio,
        ICatalogosGrpcClient catalogosGrpcClient,
        ILogger<BulkLoadMapperService> logger)
    {
        _servicioPerfilUsuario = servicioPerfilUsuario ?? throw new ArgumentNullException(nameof(servicioPerfilUsuario));
        _jerarquiaZonaRepositorio = jerarquiaZonaRepositorio ?? throw new ArgumentNullException(nameof(jerarquiaZonaRepositorio));
        _lugarRepositorio = lugarRepositorio ?? throw new ArgumentNullException(nameof(lugarRepositorio));
        _catalogosGrpcClient = catalogosGrpcClient ?? throw new ArgumentNullException(nameof(catalogosGrpcClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Mapea una fila del Excel a CrearUsuarioSolicitud
    /// </summary>
    /// <param name="fila">Fila del Excel con datos del usuario</param>
    /// <param name="idCompania">ID de la compañía a la que pertenece el usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>CrearUsuarioSolicitud si el mapeo fue exitoso, null en caso contrario</returns>
    public async Task<CrearUsuarioSolicitud?> MapearFilaAUsuarioAsync(
        FilaCargaMasivaDto fila,
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idPerfil = await ValidarYObtenerPerfilAsync(fila, cancellationToken);
            if (!idPerfil.HasValue)
                return null;

            var idZonaJerarquia = await ObtenerZonaJerarquicaAsync(fila, idCompania, cancellationToken);
            var lugares = await MapearLugaresAsync(fila, idCompania, cancellationToken);
            var (tipoIdentificacion, codigoIdentificacion) = await MapearTipoIdentificacionAsync(fila, cancellationToken);

            var codigoUsuario = ObtenerCodigoUsuario(fila);

            return new CrearUsuarioSolicitud(
                Nombres: fila.Nombres ?? string.Empty,
                Apellidos: fila.Apellidos ?? string.Empty,
                Identificacion: fila.Identificacion ?? string.Empty,
                Correo: fila.Email ?? string.Empty,
                Estado: true, // Por defecto activo
                IdPerfil: idPerfil.Value,
                IdCompania: idCompania,
                IdZonaJerarquia: idZonaJerarquia,
                Lugares: lugares.Count > 0 ? lugares : null,
                TipoIdentificacion: tipoIdentificacion,
                CodigoIdentificacion: codigoIdentificacion,
                CodigoUsuario: codigoUsuario
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al mapear fila {Fila} a CrearUsuarioSolicitud", fila.NumeroFila);
            return null;
        }
    }

    /// <summary>
    /// Valida y obtiene el ID de perfil de la fila
    /// </summary>
    /// <param name="fila">Fila con el ID de perfil a validar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>ID de perfil si es válido y existe, null en caso contrario</returns>
    private async Task<Guid?> ValidarYObtenerPerfilAsync(FilaCargaMasivaDto fila, CancellationToken cancellationToken)
    {
        if (!fila.IdPerfil.HasValue)
        {
            _logger.LogWarning("El campo IdPerfil es requerido para la fila {Fila}", fila.NumeroFila);
            return null;
        }

        var perfilExiste = await _servicioPerfilUsuario.VerificarPerfilActivoAsync(fila.IdPerfil.Value, cancellationToken);
        if (!perfilExiste)
        {
            _logger.LogWarning("No se encontró perfil activo con ID '{IdPerfil}' para la fila {Fila}", 
                fila.IdPerfil.Value, fila.NumeroFila);
            return null;
        }

        return fila.IdPerfil.Value;
    }

    /// <summary>
    /// Obtiene la zona jerárquica de la fila, ya sea por ID o por código de zonificación
    /// </summary>
    /// <param name="fila">Fila con información de zona</param>
    /// <param name="idCompania">ID de la compañía</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>ID de zona jerárquica si se encuentra, null en caso contrario</returns>
    private async Task<Guid?> ObtenerZonaJerarquicaAsync(FilaCargaMasivaDto fila, Guid idCompania, CancellationToken cancellationToken)
    {
        // Si viene IdJerarquia, validar que existe y pertenece a la compañía
        if (fila.IdJerarquia.HasValue)
            return await ValidarYRetornarZonaAsync(fila.IdJerarquia.Value, idCompania, cancellationToken);
        
        // Si no viene IdJerarquia pero viene al menos un código de zonificación, buscar la zona por código
        if (fila.CodigosZonificacion != null && fila.CodigosZonificacion.Count > 0)
        {
            // Buscar zona por código del primer nivel de zonificación
            var zonas = await _jerarquiaZonaRepositorio.ObtenerPorCompaniaAsync(idCompania, cancellationToken);
            var zona = zonas.FirstOrDefault(z => 
                (z.NombreZona?.Equals(fila.CodigosZonificacion[0], StringComparison.OrdinalIgnoreCase) == true ||
                 z.TipoZona?.Equals(fila.CodigosZonificacion[0], StringComparison.OrdinalIgnoreCase) == true) &&
                z.Activo);
            
            return zona?.IdZona;
        }
        
        return null;
    }

    /// <summary>
    /// Valida que la zona exista y pertenezca a la compañía, retornando su ID si es válida
    /// </summary>
    /// <param name="idZona">ID de la zona a validar</param>
    /// <param name="idCompania">ID de la compañía</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>ID de zona si es válida y activa, null en caso contrario</returns>
    private async Task<Guid?> ValidarYRetornarZonaAsync(Guid idZona, Guid idCompania, CancellationToken cancellationToken)
    {
        var zonas = await _jerarquiaZonaRepositorio.ObtenerPorCompaniaAsync(idCompania, cancellationToken);
        var zona = zonas.FirstOrDefault(z => z.IdZona == idZona && z.Activo);
        
        if (zona == null)
        {
            _logger.LogWarning("No se encontró zona activa con ID '{IdZona}' para la compañía '{IdCompania}'", 
                idZona, idCompania);
            return null;
        }
        
        return zona.IdZona;
    }

    /// <summary>
    /// Mapea los lugares de zonificación, retornando solo el último nivel (el más específico).
    /// Por ejemplo, si tiene [COD_PICHINCHA, COD_QUITO, COD_SECTOR], solo retorna COD_SECTOR.
    /// </summary>
    /// <param name="fila">Fila con códigos de zonificación</param>
    /// <param name="idCompania">ID de la compañía</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista con el lugar más específico encontrado, o lista vacía si no se encuentra ninguno</returns>
    private async Task<List<LugarSolicitud>> MapearLugaresAsync(FilaCargaMasivaDto fila, Guid idCompania, CancellationToken cancellationToken)
    {
        if (fila.CodigosZonificacion == null || fila.CodigosZonificacion.Count == 0)
        {
            return new List<LugarSolicitud>();
        }

        // Recorrer los niveles de atrás hacia adelante (del más específico al menos específico)
        // para encontrar el último nivel con datos válidos
        for (int i = fila.CodigosZonificacion.Count - 1; i >= 0; i--)
        {
            var codigoZonificacion = fila.CodigosZonificacion[i];

            // Buscar lugar por código
            var lugares = await _lugarRepositorio.ObtenerPorCompaniaAsync(idCompania, cancellationToken);
            var lugar = lugares.FirstOrDefault(l => 
                l.CodigoLugar?.Equals(codigoZonificacion, StringComparison.OrdinalIgnoreCase) == true &&
                l.Activo);

            if (lugar != null)
            {
                // Retornar solo el último lugar válido encontrado (el más específico)
                return new List<LugarSolicitud> { new LugarSolicitud(lugar.IdLugar) };
            }
        }

        // Si no se encontró ningún lugar válido, retornar lista vacía
        return new List<LugarSolicitud>();
    }

    /// <summary>
    /// Mapea el tipo de identificación de la fila a GUID y código normalizado
    /// </summary>
    /// <param name="fila">Fila con tipo de identificación</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con GUID del tipo de identificación y código normalizado (CED, PAS, RUC)</returns>
    private async Task<(Guid tipoIdentificacion, string codigoIdentificacion)> MapearTipoIdentificacionAsync(
        FilaCargaMasivaDto fila, 
        CancellationToken cancellationToken)
    {
        const string codigoPorDefecto = "CED";
        
        if (string.IsNullOrWhiteSpace(fila.TipoIdentificacion))
            return (Guid.Empty, codigoPorDefecto);

        var tipoNormalizado = fila.TipoIdentificacion.Trim().ToUpperInvariant();
        var codigoIdentificacion = tipoNormalizado switch
        {
            "CEDULA" or "CÉDULA" or "CED" => "CED",
            "PASAPORTE" or "PAS" => "PAS",
            "RUC" => "RUC",
            _ => codigoPorDefecto
        };
        
        var tipoIdentificacion = await ObtenerTipoIdentificacionPorCodigoAsync(codigoIdentificacion, cancellationToken);
        
        if (tipoIdentificacion == Guid.Empty)
        {
            _logger.LogWarning("No se encontró TipoIdentificacion con código '{Codigo}' para la fila {Fila}", 
                codigoIdentificacion, fila.NumeroFila);
        }

        return (tipoIdentificacion, codigoIdentificacion);
    }

    /// <summary>
    /// Obtiene el código de usuario de la fila, usando CodUsuario si está disponible,
    /// de lo contrario usa el Email como fallback, o string.Empty si ambos están vacíos
    /// </summary>
    /// <param name="fila">Fila con datos del usuario</param>
    /// <returns>Código de usuario a utilizar</returns>
    private static string ObtenerCodigoUsuario(FilaCargaMasivaDto fila)
    {
        if (!string.IsNullOrWhiteSpace(fila.CodUsuario))
        {
            return fila.CodUsuario;
        }

        if (!string.IsNullOrWhiteSpace(fila.Email))
        {
            return fila.Email;
        }

        return string.Empty;
    }

    private async Task<Guid?> ObtenerIdZonaPorCodigoAsync(string codigoZona, Guid idCompania, CancellationToken cancellationToken)
    {
        // Buscar zona por nombre en la compañía (JerarquiaZona no tiene CodigoZona, solo NombreZona)
        var zonas = await _jerarquiaZonaRepositorio.ObtenerPorCompaniaAsync(idCompania, cancellationToken);
        var zona = zonas.FirstOrDefault(z => 
            z.NombreZona?.Equals(codigoZona, StringComparison.OrdinalIgnoreCase) == true ||
            z.TipoZona?.Equals(codigoZona, StringComparison.OrdinalIgnoreCase) == true);
        
        return zona?.IdZona;
    }

    private async Task<Guid?> ObtenerIdLugarPorCodigoAsync(string codigoLugar, Guid idCompania, CancellationToken cancellationToken)
    {
        // Buscar lugar por código en la compañía
        var lugares = await _lugarRepositorio.ObtenerPorCompaniaAsync(idCompania, cancellationToken);
        var lugar = lugares.FirstOrDefault(l => 
            l.CodigoLugar?.Equals(codigoLugar, StringComparison.OrdinalIgnoreCase) == true);
        
        return lugar?.IdLugar;
    }

    /// <summary>
    /// Obtiene el GUID del tipo de identificación desde el catálogo vía gRPC
    /// </summary>
    /// <param name="codigoIdentificacion">Código del tipo de identificación (CED, PAS, RUC)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>GUID del tipo de identificación si se encuentra, Guid.Empty en caso contrario</returns>
    private async Task<Guid> ObtenerTipoIdentificacionPorCodigoAsync(string codigoIdentificacion, CancellationToken cancellationToken)
    {
        try
        {
            // Obtener catálogo de tipos de identificación vía gRPC
            var respuesta = await _catalogosGrpcClient.ObtenerCatalogoPorCodigoAsync("TIPOS_IDENTIFICACION", null, cancellationToken);

            if (!respuesta.Exito || string.IsNullOrEmpty(respuesta.DatosJson))
            {
                _logger.LogWarning("No se pudo obtener el catálogo TIPOS_IDENTIFICACION vía gRPC. Mensaje: {Mensaje}", 
                    respuesta.Mensaje);
                return Guid.Empty;
            }

            // Deserializar el catálogo completo
            var catalogoCompleto = JsonSerializer.Deserialize<SaludSa.Compartido.Grpc.Contratos.CatalogoCompletoDto>(respuesta.DatosJson, JsonOptionsCaseInsensitive);

            if (catalogoCompleto?.Detalles == null || catalogoCompleto.Detalles.Count == 0)
            {
                _logger.LogWarning("El catálogo TIPOS_IDENTIFICACION no contiene detalles");
                return Guid.Empty;
            }

            // Buscar el detalle que coincida con el código (case-insensitive)
            var codigoNormalizado = codigoIdentificacion.Trim().ToUpperInvariant();
            var detalle = catalogoCompleto.Detalles.FirstOrDefault(d => 
                d.Codigo?.Trim().Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) == true &&
                d.Activo);

            if (detalle != null)
            {
                return detalle.IdCatalogoDetalles;
            }

            _logger.LogWarning("No se encontró tipo de identificación activo con código '{Codigo}' en el catálogo", 
                codigoIdentificacion);
            return Guid.Empty;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener tipo de identificación por código '{Codigo}' desde catálogo gRPC", 
                codigoIdentificacion);
            return Guid.Empty;
        }
    }
}

