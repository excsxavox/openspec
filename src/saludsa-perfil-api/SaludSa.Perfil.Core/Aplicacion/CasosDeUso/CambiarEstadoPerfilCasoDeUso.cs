using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Perfil.Core.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Aplicacion.Puertos;
using SaludSa.Perfil.Core.Puertos;
using PerfilEntidad = SaludSa.Perfil.Core.Dominio.Entidades.Perfil;

namespace SaludSa.Perfil.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para cambiar el estado de un perfil (activar o inactivar)
/// </summary>
public class CambiarEstadoPerfilCasoDeUso : ICambiarEstadoPerfilCasoDeUso
{
    private readonly IRepositorioPerfil _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del caso de uso
    /// </summary>
    /// <param name="repositorio">Repositorio para operaciones de perfil</param>
    /// <param name="loggerEventGrid">Logger para excepciones</param>
    public CambiarEstadoPerfilCasoDeUso(
        IRepositorioPerfil repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta el cambio de estado del perfil (activar o inactivar)
    /// </summary>
    /// <param name="idPerfil">ID del perfil a cambiar de estado</param>
    /// <param name="activo">True para activar, False para inactivar</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la operación</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>DTO con información del perfil con su nuevo estado</returns>
    /// <exception cref="EntidadNoEncontradaException">Si el perfil no existe</exception>
    public async Task<PerfilEstadoCambiadoDto> EjecutarAsync(
        Guid idPerfil,
        bool activo,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        // 1. Obtener perfil existente
        var perfil = await _repositorio.ObtenerPorIdAsync(idPerfil, cancellationToken);

        if (perfil == null)
        {
            throw new EntidadNoEncontradaException("Perfil", idPerfil);
        }

        // 2. Cambiar el estado del perfil si es necesario
        if (perfil.Activo != activo)
        {
            if (activo)
            {
                perfil.Reactivar(usuarioAuditoria);
            }
            else
            {
                perfil.Eliminar(usuarioAuditoria);
            }
        }

        // 3. Guardar cambios
        await _repositorio.GuardarPerfilAsync(perfil, cancellationToken);

        // 4. Retornar respuesta
        return new PerfilEstadoCambiadoDto(
            perfil.IdPerfil,
            perfil.CodigoPerfil,
            perfil.NombrePerfil,
            perfil.IdCompania,
            perfil.Activo
        );
    }
}

