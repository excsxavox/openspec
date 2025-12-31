using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Perfil.Core.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Puertos;
using PerfilEntidad = SaludSa.Perfil.Core.Dominio.Entidades.Perfil;

namespace SaludSa.Perfil.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para cambiar el estado de un perfil (activar o inactivar)
/// </summary>
public class CambiarEstadoPerfilCasoDeUso
{
    private readonly IRepositorioPerfil _repositorio;
    private readonly ILogger<CambiarEstadoPerfilCasoDeUso> _logger;

    public CambiarEstadoPerfilCasoDeUso(
        IRepositorioPerfil repositorio,
        ILogger<CambiarEstadoPerfilCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta el cambio de estado del perfil (activar o inactivar)
    /// </summary>
    /// <param name="idPerfil">ID del perfil a cambiar de estado</param>
    /// <param name="activo">True para activar, False para inactivar</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la operación</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>DTO con información del perfil con su nuevo estado</returns>
    /// <exception cref="EntidadNoEncontradaExcepcion">Si el perfil no existe</exception>
    public async Task<PerfilEstadoCambiadoDto> EjecutarAsync(
        Guid idPerfil,
        bool activo,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        var accion = activo ? "activar" : "inactivar";
        _logger.LogInformation(
            "{Accion} perfil con ID: {IdPerfil}, Usuario: {Usuario}",
            accion,
            idPerfil,
            usuarioAuditoria);

        // 1. Obtener perfil existente
        var perfil = await _repositorio.ObtenerPorIdAsync(idPerfil, cancellationToken);

        if (perfil == null)
        {
            _logger.LogWarning("Perfil no encontrado para cambiar estado: {IdPerfil}", idPerfil);
            throw new EntidadNoEncontradaExcepcion("Perfil", idPerfil);
        }

        // 2. Verificar si el estado ya es el deseado
        if (perfil.Activo == activo)
        {
            _logger.LogInformation(
                "El perfil {IdPerfil} ({CodigoPerfil}) ya está {Estado}",
                idPerfil,
                perfil.CodigoPerfil,
                activo ? "activo" : "inactivo");
        }
        else
        {
            // 3. Cambiar el estado del perfil
            if (activo)
            {
                perfil.Reactivar(usuarioAuditoria);
                _logger.LogInformation(
                    "Perfil activado: {CodigoPerfil} con ID {IdPerfil}",
                    perfil.CodigoPerfil,
                    perfil.IdPerfil);
            }
            else
            {
                perfil.Eliminar(usuarioAuditoria);
                _logger.LogInformation(
                    "Perfil inactivado: {CodigoPerfil} con ID {IdPerfil}",
                    perfil.CodigoPerfil,
                    perfil.IdPerfil);
            }
        }

        // 4. Guardar cambios
        await _repositorio.GuardarPerfilAsync(perfil, cancellationToken);

        _logger.LogInformation(
            "Estado del perfil cambiado exitosamente: {CodigoPerfil} con ID {IdPerfil}, Estado: {Estado}",
            perfil.CodigoPerfil,
            perfil.IdPerfil,
            perfil.Activo ? "Activo" : "Inactivo");

        // 5. Retornar respuesta
        return new PerfilEstadoCambiadoDto(
            perfil.IdPerfil,
            perfil.CodigoPerfil,
            perfil.NombrePerfil,
            perfil.IdCompania,
            perfil.Activo
        );
    }
}

