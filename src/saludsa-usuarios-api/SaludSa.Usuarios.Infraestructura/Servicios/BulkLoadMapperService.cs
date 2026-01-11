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
    private readonly IServicioPerfilUsuario _servicioPerfilUsuario;
    private readonly IJerarquiaZonaRepositorio _jerarquiaZonaRepositorio;
    private readonly ILugarRepositorio _lugarRepositorio;
    private readonly PerfilApiService _perfilApiService;
    private readonly ICatalogosGrpcClient _catalogosGrpcClient;
    private readonly ILogger<BulkLoadMapperService> _logger;

    public BulkLoadMapperService(
        IServicioPerfilUsuario servicioPerfilUsuario,
        IJerarquiaZonaRepositorio jerarquiaZonaRepositorio,
        ILugarRepositorio lugarRepositorio,
        PerfilApiService perfilApiService,
        ICatalogosGrpcClient catalogosGrpcClient,
        ILogger<BulkLoadMapperService> logger)
    {
        _servicioPerfilUsuario = servicioPerfilUsuario ?? throw new ArgumentNullException(nameof(servicioPerfilUsuario));
        _jerarquiaZonaRepositorio = jerarquiaZonaRepositorio ?? throw new ArgumentNullException(nameof(jerarquiaZonaRepositorio));
        _lugarRepositorio = lugarRepositorio ?? throw new ArgumentNullException(nameof(lugarRepositorio));
        _perfilApiService = perfilApiService ?? throw new ArgumentNullException(nameof(perfilApiService));
        _catalogosGrpcClient = catalogosGrpcClient ?? throw new ArgumentNullException(nameof(catalogosGrpcClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Mapea una fila del Excel a CrearUsuarioSolicitud
    /// </summary>
    public async Task<CrearUsuarioSolicitud?> MapearFilaAUsuarioAsync(
        FilaCargaMasivaDto fila,
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Mapear perfil por código
            Guid? idPerfil = null;
            if (!string.IsNullOrWhiteSpace(fila.CodPerfil))
            {
                idPerfil = await ObtenerIdPerfilPorCodigoAsync(fila.CodPerfil, idCompania, cancellationToken);
                if (!idPerfil.HasValue)
                {
                    _logger.LogWarning("No se encontró perfil con código '{CodPerfil}' para la fila {Fila}", 
                        fila.CodPerfil, fila.NumeroFila);
                    return null; // No podemos crear el usuario sin perfil
                }
            }

            // Mapear zona jerárquica por código (usar Jerarquia o CodZonificacionNivel1)
            Guid? idZonaJerarquia = null;
            if (!string.IsNullOrWhiteSpace(fila.Jerarquia))
            {
                idZonaJerarquia = await ObtenerIdZonaPorCodigoAsync(fila.Jerarquia, idCompania, cancellationToken);
            }
            else if (!string.IsNullOrWhiteSpace(fila.CodZonificacionNivel1))
            {
                idZonaJerarquia = await ObtenerIdZonaPorCodigoAsync(fila.CodZonificacionNivel1, idCompania, cancellationToken);
            }

            // Mapear lugares por códigos de zonificación (todos los niveles)
            var lugares = new List<LugarSolicitud>();
            
            // Mapear COD. ZONIFICACIÓN NIVEL 1
            if (!string.IsNullOrWhiteSpace(fila.CodZonificacionNivel1))
            {
                var idLugar = await ObtenerIdLugarPorCodigoAsync(fila.CodZonificacionNivel1, idCompania, cancellationToken);
                if (idLugar.HasValue)
                {
                    lugares.Add(new LugarSolicitud(idLugar.Value));
                }
            }
            
            // Mapear COD. ZONIFICACIÓN NIVEL 2
            if (!string.IsNullOrWhiteSpace(fila.CodZonificacionNivel2))
            {
                var idLugar = await ObtenerIdLugarPorCodigoAsync(fila.CodZonificacionNivel2, idCompania, cancellationToken);
                if (idLugar.HasValue)
                {
                    lugares.Add(new LugarSolicitud(idLugar.Value));
                }
            }
            
            // Mapear COD. ZONIFICACIÓN NIVEL 3
            if (!string.IsNullOrWhiteSpace(fila.CodZonificacionNivel3))
            {
                var idLugar = await ObtenerIdLugarPorCodigoAsync(fila.CodZonificacionNivel3, idCompania, cancellationToken);
                if (idLugar.HasValue)
                {
                    lugares.Add(new LugarSolicitud(idLugar.Value));
                }
            }
            
            // Mapear COD. ZONIFICACIÓN NIVEL 4
            if (!string.IsNullOrWhiteSpace(fila.CodZonificacionNivel4))
            {
                var idLugar = await ObtenerIdLugarPorCodigoAsync(fila.CodZonificacionNivel4, idCompania, cancellationToken);
                if (idLugar.HasValue)
                {
                    lugares.Add(new LugarSolicitud(idLugar.Value));
                }
            }

            // Mapear tipo de identificación (string a Guid desde catálogo vía gRPC)
            Guid tipoIdentificacion = Guid.Empty;
            string codigoIdentificacion = "CED"; // Por defecto

            if (!string.IsNullOrWhiteSpace(fila.TipoIdentificacion))
            {
                var tipoNormalizado = fila.TipoIdentificacion.Trim().ToUpperInvariant();
                codigoIdentificacion = tipoNormalizado switch
                {
                    "CEDULA" or "CÉDULA" or "CED" => "CED",
                    "PASAPORTE" or "PAS" => "PAS",
                    "RUC" => "RUC",
                    _ => "CED" // Por defecto
                };
                
                // Obtener Guid del tipo de identificación desde catálogo vía gRPC
                tipoIdentificacion = await ObtenerTipoIdentificacionPorCodigoAsync(codigoIdentificacion, cancellationToken);
                
                if (tipoIdentificacion == Guid.Empty)
                {
                    _logger.LogWarning("No se encontró TipoIdentificacion con código '{Codigo}' para la fila {Fila}", 
                        codigoIdentificacion, fila.NumeroFila);
                    // No retornamos null aquí, pero el caso de uso validará que no sea Guid.Empty
                }
            }

            return new CrearUsuarioSolicitud(
                Nombres: fila.Nombres ?? string.Empty,
                Apellidos: fila.Apellidos ?? string.Empty,
                Identificacion: fila.Identificacion ?? string.Empty,
                Correo: fila.Email ?? string.Empty,
                Estado: true, // Por defecto activo
                IdPerfil: idPerfil ?? Guid.Empty,
                IdCompania: idCompania,
                IdZonaJerarquia: idZonaJerarquia,
                Lugares: lugares.Any() ? lugares : null,
                TipoIdentificacion: tipoIdentificacion,
                CodigoIdentificacion: codigoIdentificacion
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al mapear fila {Fila} a CrearUsuarioSolicitud", fila.NumeroFila);
            return null;
        }
    }

    private async Task<Guid?> ObtenerIdPerfilPorCodigoAsync(string codigoPerfil, Guid idCompania, CancellationToken cancellationToken)
    {
        try
        {
            // Obtener todos los perfiles de la compañía
            var perfiles = await _perfilApiService.ObtenerPerfilesPorCompaniaAsync(idCompania, cancellationToken);
            
            // Buscar perfil por código (case-insensitive)
            var codigoNormalizado = codigoPerfil.Trim();
            var perfil = perfiles.FirstOrDefault(p => 
                p.CodigoPerfil?.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) == true &&
                p.Activo); // Solo perfiles activos
            
            if (perfil != null)
            {
                return perfil.IdPerfil;
            }
            
            _logger.LogWarning("No se encontró perfil activo con código '{Codigo}' para la compañía {IdCompania}", 
                codigoPerfil, idCompania);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al buscar perfil por código '{Codigo}' para la compañía {IdCompania}", 
                codigoPerfil, idCompania);
            return null;
        }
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
            var catalogoCompleto = JsonSerializer.Deserialize<SaludSa.Compartido.Grpc.Contratos.CatalogoCompletoDto>(respuesta.DatosJson, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (catalogoCompleto?.Detalles == null || !catalogoCompleto.Detalles.Any())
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

