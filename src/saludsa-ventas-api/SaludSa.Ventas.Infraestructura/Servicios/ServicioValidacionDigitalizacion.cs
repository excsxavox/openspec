using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de validación de digitalización
/// </summary>
public class ServicioValidacionDigitalizacion : IServicioValidacionDigitalizacion
{
    public ServicioValidacionDigitalizacion()
    {
    }

    public async Task<(bool EsValido, string Mensaje)> ValidarModuloHabilitadoAsync(
        long idSponsor,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // La implementación actual permite todos los sponsors
            return (true, "Módulo de digitalización habilitado");
        }
        catch (Exception)
        {
            return (false, "Error al validar el módulo de digitalización");
        }
    }

    public async Task<(bool EsValido, string Mensaje)> ValidarPerfilUsuarioAsync(
        Guid idUsuario,
        long idSponsor,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // La implementación actual permite todos los usuarios autenticados
            return (true, "Perfil autorizado");
        }
        catch (Exception)
        {
            return (false, "Error al validar el perfil del usuario");
        }
    }
}

