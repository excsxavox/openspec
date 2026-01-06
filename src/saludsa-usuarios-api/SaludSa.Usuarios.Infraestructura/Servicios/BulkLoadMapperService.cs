using Microsoft.Extensions.Logging;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

/// <summary>
/// Servicio para mapear FilaCargaMasivaDto a CrearUsuarioSolicitud
/// </summary>
public class BulkLoadMapperService
{
    private readonly IServicioPerfilUsuario _servicioPerfilUsuario;
    private readonly IJerarquiaZonaRepositorio _jerarquiaZonaRepositorio;
    private readonly ILugarRepositorio _lugarRepositorio;
    private readonly ILogger<BulkLoadMapperService> _logger;

    public BulkLoadMapperService(
        IServicioPerfilUsuario servicioPerfilUsuario,
        IJerarquiaZonaRepositorio jerarquiaZonaRepositorio,
        ILugarRepositorio lugarRepositorio,
        ILogger<BulkLoadMapperService> logger)
    {
        _servicioPerfilUsuario = servicioPerfilUsuario ?? throw new ArgumentNullException(nameof(servicioPerfilUsuario));
        _jerarquiaZonaRepositorio = jerarquiaZonaRepositorio ?? throw new ArgumentNullException(nameof(jerarquiaZonaRepositorio));
        _lugarRepositorio = lugarRepositorio ?? throw new ArgumentNullException(nameof(lugarRepositorio));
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

            // Mapear lugares por códigos de zonificación
            var lugares = new List<LugarSolicitud>();
            if (!string.IsNullOrWhiteSpace(fila.CodZonificacionNivel1))
            {
                var idLugar = await ObtenerIdLugarPorCodigoAsync(fila.CodZonificacionNivel1, idCompania, cancellationToken);
                if (idLugar.HasValue)
                {
                    lugares.Add(new LugarSolicitud(idLugar.Value));
                }
            }

            // Mapear tipo de identificación (string a Guid)
            // TODO: Necesitarás un catálogo o servicio para convertir "CEDULA" -> Guid
            // Por ahora, asumimos que TipoIdentificacion viene como Guid en string o necesitas un servicio de catálogo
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
                
                // TODO: Obtener Guid del tipo de identificación desde catálogo
                // tipoIdentificacion = await ObtenerTipoIdentificacionPorCodigoAsync(codigoIdentificacion, cancellationToken);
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
                TipoIdentificacion: tipoIdentificacion, // TODO: Obtener desde catálogo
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
        // TODO: Necesitas un método en IServicioPerfilUsuario para buscar por código
        // Por ahora, intentamos obtener todos los perfiles y buscar por código
        // Esto no es eficiente, pero funciona. Mejor implementar un método específico en el servicio.
        
        // Nota: El servicio de perfil usa gRPC, necesitarías agregar un método para buscar por código
        // Por ahora retornamos null y el usuario deberá implementar este método
        _logger.LogWarning("Búsqueda de perfil por código no implementada. Código: {Codigo}", codigoPerfil);
        return null;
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
}

