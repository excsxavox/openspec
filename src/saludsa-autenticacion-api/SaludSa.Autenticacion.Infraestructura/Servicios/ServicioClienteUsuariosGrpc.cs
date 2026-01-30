using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using SaludSa.Compartido.Grpc.Usuarios;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Dominio.Excepciones;

namespace SaludSa.Autenticacion.Infraestructura.Servicios;

/// <summary>
/// Cliente gRPC para comunicarse con el microservicio de Usuarios
/// </summary>
public class ServicioClienteUsuariosGrpc : IServicioClienteUsuarios
{
    private readonly UsuariosGrpc.UsuariosGrpcClient _cliente;
    private readonly ILoggerPort _loggerEventGrid;

    public ServicioClienteUsuariosGrpc(
        UsuariosGrpc.UsuariosGrpcClient cliente,
        ILoggerPort loggerEventGrid)
    {
        _cliente = cliente;
        _loggerEventGrid = loggerEventGrid;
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
            return null;
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            _loggerEventGrid.Error($"Error al comunicarse con Usuarios.Service vía gRPC: {mensaje}", ex);
            throw new ValidacionDominioExcepcion($"Error al comunicarse con Usuarios.Service vía gRPC: {mensaje}");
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
            return null;
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            _loggerEventGrid.Error($"Error al comunicarse con Usuarios.Service vía gRPC: {mensaje}", ex);
            throw new ValidacionDominioExcepcion($"Error al comunicarse con Usuarios.Service vía gRPC: {mensaje}");
        }
    }

    public async Task<(int? IdAffinity, bool Encontrado)> ObtenerIdAffinityPorCompaniaAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var solicitud = new ObtenerIdAffinityPorCompaniaSolicitud
            {
                IdCompania = idCompania.ToString()
            };

            var respuesta = await _cliente.ObtenerIdAffinityPorCompaniaAsync(
                solicitud,
                cancellationToken: cancellationToken);

            // Convertir 0 a null (gRPC no acepta null en int32)
            int? idAffinity = respuesta.IdAffinity == 0 ? null : respuesta.IdAffinity;

            return (idAffinity, respuesta.Encontrado);
        }
        catch (Grpc.Core.RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.NotFound)
        {
            return (null, false);
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            _loggerEventGrid.Error($"Error al obtener IdAffinity de CompaniaNegocio vía gRPC: {mensaje}", ex);
            throw new ValidacionDominioExcepcion($"Error al obtener IdAffinity de CompaniaNegocio vía gRPC: {mensaje}");
        }
    }
}
