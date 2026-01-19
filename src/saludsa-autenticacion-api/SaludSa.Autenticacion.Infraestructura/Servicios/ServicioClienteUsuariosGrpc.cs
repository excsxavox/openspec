using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using SaludSa.Usuarios.Api.Grpc;
using Microsoft.Extensions.Logging;

namespace SaludSa.Autenticacion.Infraestructura.Servicios;

/// <summary>
/// Cliente gRPC para comunicarse con el microservicio de Usuarios
/// </summary>
public class ServicioClienteUsuariosGrpc : IServicioClienteUsuarios
{
    private readonly UsuariosGrpc.UsuariosGrpcClient _cliente;
    private readonly ILogger<ServicioClienteUsuariosGrpc> _logger;

    public ServicioClienteUsuariosGrpc(
        UsuariosGrpc.UsuariosGrpcClient cliente,
        ILogger<ServicioClienteUsuariosGrpc> logger)
    {
        _cliente = cliente;
        _logger = logger;
    }

    public async Task<UsuarioDto?> ObtenerPorCorreoAsync(
        string correo,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var solicitud = new ObtenerPorCorreoSolicitud
            {
                Correo = correo
            };

            var respuesta = await _cliente.ObtenerPorCorreoAsync(solicitud, cancellationToken: cancellationToken);

            if (respuesta == null)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("Usuarios.Service no devolvió datos para el correo proporcionado");
                }
                return null;
            }

            return new UsuarioDto(
                IdUsuario: Guid.Parse(respuesta.IdUsuario),
                Correo: respuesta.Correo,
                Nombre: respuesta.Nombre,
                Apellido: respuesta.Apellido,
                NombreCompleto: !string.IsNullOrWhiteSpace(respuesta.Nombre) && !string.IsNullOrWhiteSpace(respuesta.Apellido) 
                    ? $"{respuesta.Nombre} {respuesta.Apellido}" 
                    : null,
                TipoUsuario: respuesta.Tipo == 1 ? "INTERNO" : "EXTERNO",
                IdCompania: !string.IsNullOrEmpty(respuesta.IdCompania) ? Guid.Parse(respuesta.IdCompania) : null, // IdTenant de CompaniaNegocio
                Activo: respuesta.EsActivo,
                IdAffinity: respuesta.IdAffinity > 0 ? respuesta.IdAffinity : null // Si es 0, se convierte a null
            );
        }
        catch (Grpc.Core.RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.NotFound)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("Usuario no encontrado en Usuarios.Service");
            }
            return null;
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al comunicarse con Usuarios.Service vía gRPC: {Mensaje}", mensaje);
            }
            throw;
        }
    }

    public async Task<UsuarioDto?> ObtenerPorIdAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var solicitud = new ObtenerPorIdSolicitud
            {
                IdUsuario = idUsuario.ToString()
            };

            var respuesta = await _cliente.ObtenerPorIdAsync(solicitud, cancellationToken: cancellationToken);

            if (respuesta == null)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("Usuarios.Service no devolvió datos para el ID proporcionado");
                }
                return null;
            }

            return new UsuarioDto(
                IdUsuario: Guid.Parse(respuesta.IdUsuario),
                Correo: respuesta.Correo,
                Nombre: respuesta.Nombre,
                Apellido: respuesta.Apellido,
                NombreCompleto: !string.IsNullOrWhiteSpace(respuesta.Nombre) && !string.IsNullOrWhiteSpace(respuesta.Apellido) 
                    ? $"{respuesta.Nombre} {respuesta.Apellido}" 
                    : null,
                TipoUsuario: respuesta.Tipo == 1 ? "INTERNO" : "EXTERNO",
                IdCompania: !string.IsNullOrEmpty(respuesta.IdCompania) ? Guid.Parse(respuesta.IdCompania) : null, // IdTenant de CompaniaNegocio
                Activo: respuesta.EsActivo,
                IdAffinity: respuesta.IdAffinity > 0 ? respuesta.IdAffinity : null // Si es 0, se convierte a null
            );
        }
        catch (Grpc.Core.RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.NotFound)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("Usuario no encontrado en Usuarios.Service");
            }
            return null;
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al comunicarse con Usuarios.Service vía gRPC: {Mensaje}", mensaje);
            }
            throw;
        }
    }
}
