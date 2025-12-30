using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Perfil.Core.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Puertos;
using PerfilEntidad = SaludSa.Perfil.Core.Dominio.Entidades.Perfil;

namespace SaludSa.Perfil.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para inactivar un perfil existente (soft delete)
/// </summary>
public class InactivarPerfilCasoDeUso
{
    private readonly IRepositorioPerfil _repositorio;
    private readonly ILogger<InactivarPerfilCasoDeUso> _logger;

    public InactivarPerfilCasoDeUso(
        IRepositorioPerfil repositorio,
        ILogger<InactivarPerfilCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la inactivación del perfil (soft delete)
    /// </summary>
    /// <param name="idPerfil">ID del perfil a inactivar</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la operación</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>DTO con información del perfil inactivado</returns>
    /// <exception cref="EntidadNoEncontradaExcepcion">Si el perfil no existe</exception>
    public async Task<PerfilInactivadoDto> EjecutarAsync(
        Guid idPerfil,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Inactivando perfil con ID: {IdPerfil}, Usuario: {Usuario}",
            idPerfil,
            usuarioAuditoria);

        // 1. Obtener perfil existente
        var perfil = await _repositorio.ObtenerPorIdAsync(idPerfil, cancellationToken);

        if (perfil == null)
        {
            _logger.LogWarning("Perfil no encontrado para inactivar: {IdPerfil}", idPerfil);
            throw new EntidadNoEncontradaExcepcion("Perfil", idPerfil);
        }

        // 2. Verificar si ya está inactivo
        if (!perfil.Activo)
        {
            _logger.LogInformation(
                "El perfil {IdPerfil} ({CodigoPerfil}) ya está inactivo",
                idPerfil,
                perfil.CodigoPerfil);
        }
        else
        {
            // 3. Inactivar el perfil (soft delete)
            perfil.Eliminar(usuarioAuditoria);
            _logger.LogInformation(
                "Perfil marcado como inactivo: {CodigoPerfil} con ID {IdPerfil}",
                perfil.CodigoPerfil,
                perfil.IdPerfil);
        }

        // 4. Guardar cambios
        await _repositorio.GuardarPerfilAsync(perfil, cancellationToken);

        _logger.LogInformation(
            "Perfil inactivado exitosamente: {CodigoPerfil} con ID {IdPerfil}",
            perfil.CodigoPerfil,
            perfil.IdPerfil);

        // 5. Retornar respuesta
        return new PerfilInactivadoDto(
            perfil.IdPerfil,
            perfil.CodigoPerfil,
            perfil.NombrePerfil,
            perfil.IdCompania,
            perfil.Activo
        );
    }
}

