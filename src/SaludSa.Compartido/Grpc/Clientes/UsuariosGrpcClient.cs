using Grpc.Core;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Grpc.Usuarios;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Implementación del cliente gRPC para consumir el servicio de Usuarios
/// Actúa como adaptador puro: traduce llamadas gRPC a DTOs sin lógica de negocio
/// </summary>
public class UsuariosGrpcClient : IUsuariosGrpcClient
{
    private readonly UsuariosGrpc.UsuariosGrpcClient _cliente;

    public UsuariosGrpcClient(
        UsuariosGrpc.UsuariosGrpcClient cliente)
    {
        _cliente = cliente ?? throw new ArgumentNullException(nameof(cliente));
    }

    /// <inheritdoc />
    public async Task<LugarRespuestaDto> ObtenerLugarPorIdAsync(
        Guid idLugar,
        CancellationToken cancellationToken = default)
    {
        var solicitud = new ObtenerLugarPorIdSolicitud
        {
            IdLugar = idLugar.ToString()
        };

        var respuesta = await _cliente.ObtenerLugarPorIdAsync(solicitud, cancellationToken: cancellationToken);

        return new LugarRespuestaDto(
            IdLugar: Guid.Parse(respuesta.IdLugar),
            IdCompania: Guid.Parse(respuesta.IdCompania),
            IdZona: Guid.Parse(respuesta.IdZona),
            IdLugarPadre: string.IsNullOrEmpty(respuesta.IdLugarPadre) ? null : Guid.Parse(respuesta.IdLugarPadre),
            CodigoLugar: respuesta.CodigoLugar,
            NombreLugar: respuesta.NombreLugar,
            Activo: respuesta.Activo,
            IdAffinity: respuesta.IdAffinity == 0 ? null : respuesta.IdAffinity
        );
    }

    /// <inheritdoc />
    public async Task<ZonaRespuestaDto> ObtenerZonaPorIdAsync(
        Guid idZona,
        CancellationToken cancellationToken = default)
    {
        var solicitud = new ObtenerZonaPorIdSolicitud
        {
            IdZona = idZona.ToString()
        };

        var respuesta = await _cliente.ObtenerZonaPorIdAsync(solicitud, cancellationToken: cancellationToken);

        return new ZonaRespuestaDto(
            IdZona: Guid.Parse(respuesta.IdZona),
            IdCompania: Guid.Parse(respuesta.IdCompania),
            IdZonaPadre: string.IsNullOrEmpty(respuesta.IdZonaPadre) ? null : Guid.Parse(respuesta.IdZonaPadre),
            TipoZona: respuesta.TipoZona,
            NombreZona: respuesta.NombreZona,
            RutaZona: respuesta.RutaZona,
            Nivel: respuesta.Nivel,
            Activo: respuesta.Activo
        );
    }

    public async Task<(int? IdAffinity, bool Encontrado, Guid? IdCodigoRol, string? CodigoRol, string? NombreCompania)> ObtenerIdAffinityPorCompaniaAsync(
        Guid idTenant,
        CancellationToken cancellationToken = default)
    {
        var solicitud = new ObtenerIdAffinityPorCompaniaSolicitud
        {
            IdCompania = idTenant.ToString()
        };

        var respuesta = await _cliente.ObtenerIdAffinityPorCompaniaAsync(
            solicitud,
            cancellationToken: cancellationToken);

        // Convertir 0 a null (gRPC no acepta null en int32)
        int? idAffinity = respuesta.IdAffinity == 0 ? null : respuesta.IdAffinity;

        // Convertir strings vacíos a null
        Guid? idCodigoRol = Guid.TryParse(respuesta.IdCodigoRol, out var idCodigoRolParsed) 
            ? idCodigoRolParsed 
            : null;
        string? codigoRol = string.IsNullOrWhiteSpace(respuesta.CodigoRol) 
            ? null 
            : respuesta.CodigoRol;
        string? nombreCompania = string.IsNullOrWhiteSpace(respuesta.NombreCompania) 
            ? null
            : respuesta.NombreCompania;

        return (idAffinity, respuesta.Encontrado, idCodigoRol, codigoRol, nombreCompania);
    }
}
