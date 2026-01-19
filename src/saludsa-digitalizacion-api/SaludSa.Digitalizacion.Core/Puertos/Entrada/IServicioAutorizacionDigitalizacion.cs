namespace SaludSa.Digitalizacion.Core.Puertos.Entrada;

/// <summary>
/// Puerto de entrada para servicios de autorización
/// </summary>
public interface IServicioAutorizacionDigitalizacion
{
    /// <summary>
    /// Valida y aplica filtros según el perfil del usuario
    /// </summary>
    /// <param name="idUsuario">ID del usuario autenticado</param>
    /// <param name="idSponsorSolicitado">ID de Sponsor enviado por el frontend (puede ser ignorado)</param>
    /// <returns>Tupla con (IdSponsor a usar, IdAgencia a usar, PuedeFiltrarSponsor)</returns>
    Task<(Guid? idSponsor, Guid? idAgencia, bool puedeFiltrarSponsor)> AplicarReglasPerfilAsync(
        Guid idUsuario,
        Guid? idSponsorSolicitado,
        CancellationToken cancellationToken = default);
}
