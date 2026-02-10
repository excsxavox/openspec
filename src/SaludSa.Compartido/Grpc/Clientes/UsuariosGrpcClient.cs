using Grpc.Core;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Grpc.Usuarios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Implementación del cliente gRPC para consumir el servicio de Usuarios
/// Actúa como adaptador puro: traduce llamadas gRPC a DTOs sin lógica de negocio
/// </summary>
public class UsuariosGrpcClient : IUsuariosGrpcClient
{
    private readonly UsuariosGrpc.UsuariosGrpcClient _cliente;
    private readonly ILoggerPort _loggerEventGrid;

    public UsuariosGrpcClient(
        UsuariosGrpc.UsuariosGrpcClient cliente,
        ILoggerPort loggerEventGrid)
    {
        _cliente = cliente ?? throw new ArgumentNullException(nameof(cliente));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<LugarRespuestaDto> ObtenerLugarPorIdAsync(
        Guid idLugar,
        CancellationToken cancellationToken = default)
    {
        try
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
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al obtener lugar por ID",
                ex,
                new Dictionary<string, string>
                {
                    { "IdLugar", idLugar.ToString() },
                    { "Status", ex.StatusCode.ToString() }
                });
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<ZonaRespuestaDto> ObtenerZonaPorIdAsync(
        Guid idZona,
        CancellationToken cancellationToken = default)
    {
        try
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
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al obtener zona por ID",
                ex,
                new Dictionary<string, string>
                {
                    { "IdZona", idZona.ToString() },
                    { "Status", ex.StatusCode.ToString() }
                });
            throw;
        }
    }

    public async Task<(int? IdAffinity, bool Encontrado, Guid? IdCodigoRol, string? CodigoRol, string? NombreCompania)> ObtenerIdAffinityPorCompaniaAsync(
        Guid idTenant,
        CancellationToken cancellationToken = default)
    {
        try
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
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al obtener IdAffinity por compañía",
                ex,
                new Dictionary<string, string>
                {
                    { "IdTenant", idTenant.ToString() },
                    { "StatusCode", ex.StatusCode.ToString() },
                    { "StatusDetail", ex.Status.Detail ?? string.Empty }
                });
            throw;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al obtener IdAffinity por compañía",
                ex,
                new Dictionary<string, string>
                {
                    { "IdTenant", idTenant.ToString() }
                });
            throw;
        }
    }
}
