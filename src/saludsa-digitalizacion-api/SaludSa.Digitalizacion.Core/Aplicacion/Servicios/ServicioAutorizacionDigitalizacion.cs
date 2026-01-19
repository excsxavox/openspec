using Microsoft.Extensions.Logging;
using SaludSa.Digitalizacion.Core.Puertos.Entrada;
using SaludSa.Digitalizacion.Core.Puertos.Salida;

namespace SaludSa.Digitalizacion.Core.Aplicacion.Servicios;

/// <summary>
/// Servicio de autorización que aplica reglas según el perfil del usuario
/// </summary>
public class ServicioAutorizacionDigitalizacion : IServicioAutorizacionDigitalizacion
{
    private const string PerfilAdminSaludsaTPA = "AdminSaludsaTPA";
    private const string PerfilDigitador = "Digitador";

    private readonly IServicioUsuarioExterno _servicioUsuarioExterno;
    private readonly ILogger<ServicioAutorizacionDigitalizacion> _logger;

    public ServicioAutorizacionDigitalizacion(
        IServicioUsuarioExterno servicioUsuarioExterno,
        ILogger<ServicioAutorizacionDigitalizacion> logger)
    {
        _servicioUsuarioExterno = servicioUsuarioExterno;
        _logger = logger;
    }

    public async Task<(Guid? idSponsor, Guid? idAgencia, bool puedeFiltrarSponsor)> AplicarReglasPerfilAsync(
        Guid idUsuario,
        Guid? idSponsorSolicitado,
        CancellationToken cancellationToken = default)
    {
        var nombrePerfil = await _servicioUsuarioExterno.ObtenerNombrePerfilAsync(idUsuario, cancellationToken);
        
        if (string.IsNullOrEmpty(nombrePerfil))
        {
            _logger.LogWarning("Usuario {IdUsuario} no tiene perfil asignado", idUsuario);
            throw new UnauthorizedAccessException("El usuario no tiene un perfil asignado");
        }

        var idSponsorUsuario = await _servicioUsuarioExterno.ObtenerIdSponsorAsync(idUsuario, cancellationToken);
        var idAgenciaUsuario = await _servicioUsuarioExterno.ObtenerIdAgenciaAsync(idUsuario, cancellationToken);

        // AdminSaludsaTPA: puede filtrar por Sponsor y elegir uno o "todos"
        if (nombrePerfil.Equals(PerfilAdminSaludsaTPA, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogInformation(
                "Usuario {IdUsuario} con perfil {Perfil} - Puede filtrar por Sponsor. Sponsor solicitado: {SponsorSolicitado}",
                idUsuario, nombrePerfil, idSponsorSolicitado);

            return (idSponsorSolicitado, null, puedeFiltrarSponsor: true);
        }

        // Digitadores: el Sponsor viene precargado y NO se puede editar
        if (nombrePerfil.Equals(PerfilDigitador, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogInformation(
                "Usuario {IdUsuario} con perfil {Perfil} - Sponsor precargado: {SponsorUsuario}, Agencia: {AgenciaUsuario}",
                idUsuario, nombrePerfil, idSponsorUsuario, idAgenciaUsuario);

            // Ignorar el Sponsor enviado por el frontend y usar el del usuario
            return (idSponsorUsuario, idAgenciaUsuario, puedeFiltrarSponsor: false);
        }

        // Perfil no reconocido - usar Sponsor del usuario por defecto
        _logger.LogWarning(
            "Usuario {IdUsuario} con perfil desconocido {Perfil} - Usando Sponsor del usuario: {SponsorUsuario}",
            idUsuario, nombrePerfil, idSponsorUsuario);

        return (idSponsorUsuario, idAgenciaUsuario, puedeFiltrarSponsor: false);
    }
}
