using Grpc.Net.Client;
using SaludSa.Autenticacion.Nucleo.Autenticacion.Dominio.Servicios;
using SaludSa.Usuarios.Api.Grpc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;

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

    public async Task<UsuarioDto?> ObtenerPorHashCorreoAsync(
        string hashCorreo,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Llamando a Usuarios.Service gRPC para obtener usuario por hash de correo");

            var solicitud = new ObtenerPorHashCorreoSolicitud
            {
                HashCorreo = hashCorreo
            };

            var respuesta = await _cliente.ObtenerPorHashCorreoAsync(solicitud, cancellationToken: cancellationToken);

            if (respuesta == null)
            {
                _logger.LogWarning("Usuarios.Service no devolvió datos para el hash proporcionado");
                return null;
            }

            _logger.LogInformation("Usuario obtenido exitosamente desde Usuarios.Service: {IdUsuario}", respuesta.IdUsuario);

            return new UsuarioDto(
                IdUsuario: Guid.Parse(respuesta.IdUsuario),
                Correo: respuesta.Correo,
                HashCorreo: respuesta.HashCorreo,
                Nombre: respuesta.Nombre,
                Apellido: respuesta.Apellido,
                NombreCompleto: !string.IsNullOrWhiteSpace(respuesta.Nombre) && !string.IsNullOrWhiteSpace(respuesta.Apellido) 
                    ? $"{respuesta.Nombre} {respuesta.Apellido}" 
                    : null,
                TipoUsuario: respuesta.Tipo == 1 ? "INTERNO" : "EXTERNO",
                IdEmpresa: !string.IsNullOrEmpty(respuesta.IdEmpresa) ? Guid.Parse(respuesta.IdEmpresa) : null,
                Activo: respuesta.EsActivo
            );
        }
        catch (Grpc.Core.RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.NotFound)
        {
            _logger.LogWarning("Usuario no encontrado en Usuarios.Service");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al comunicarse con Usuarios.Service vía gRPC");
            throw;
        }
    }

    public async Task<UsuarioDto?> ObtenerPorIdAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Llamando a Usuarios.Service gRPC para obtener usuario por ID");

            var solicitud = new ObtenerPorIdSolicitud
            {
                IdUsuario = idUsuario.ToString()
            };

            var respuesta = await _cliente.ObtenerPorIdAsync(solicitud, cancellationToken: cancellationToken);

            if (respuesta == null)
            {
                _logger.LogWarning("Usuarios.Service no devolvió datos para el ID proporcionado");
                return null;
            }

            _logger.LogInformation("Usuario obtenido exitosamente desde Usuarios.Service: {IdUsuario}", respuesta.IdUsuario);

            return new UsuarioDto(
                IdUsuario: Guid.Parse(respuesta.IdUsuario),
                Correo: respuesta.Correo,
                HashCorreo: respuesta.HashCorreo,
                Nombre: respuesta.Nombre,
                Apellido: respuesta.Apellido,
                NombreCompleto: !string.IsNullOrWhiteSpace(respuesta.Nombre) && !string.IsNullOrWhiteSpace(respuesta.Apellido) 
                    ? $"{respuesta.Nombre} {respuesta.Apellido}" 
                    : null,
                TipoUsuario: respuesta.Tipo == 1 ? "INTERNO" : "EXTERNO",
                IdEmpresa: !string.IsNullOrEmpty(respuesta.IdEmpresa) ? Guid.Parse(respuesta.IdEmpresa) : null,
                Activo: respuesta.EsActivo
            );
        }
        catch (Grpc.Core.RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.NotFound)
        {
            _logger.LogWarning("Usuario no encontrado en Usuarios.Service");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al comunicarse con Usuarios.Service vía gRPC");
            throw;
        }
    }
}
