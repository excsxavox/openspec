using Grpc.Core;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;
using ClavesLoggingInfra = SaludSa.Ventas.Infraestructura.Constantes.ClavesLogging;
using ClavesLoggingCore = SaludSa.Ventas.Core.Certificado.Dominio.Constantes.ClavesLogging;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio para obtener datos de empresa (IdAffinity)
/// </summary>
public class ObtencionDatosEmpresaServicio : IObtencionDatosEmpresaServicio
{
    private readonly DependenciasGrpcClientes _grpcClientes;
    private readonly ILoggerPort _loggerEventGrid;

    public ObtencionDatosEmpresaServicio(
        DependenciasGrpcClientes grpcClientes,
        ILoggerPort loggerEventGrid)
    {
        _grpcClientes = grpcClientes ?? throw new ArgumentNullException(nameof(grpcClientes));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<int?> ObtenerIdEmpresaDesdeCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default)
    {
        try
        {
            var (idAffinity, encontrado, _, _, _) = await _grpcClientes.UsuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(
                idCompania, cancellationToken);

            if (encontrado && idAffinity.HasValue)
            {
                return idAffinity.Value;
            }
        }
        catch (RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.NotFound || ex.StatusCode == Grpc.Core.StatusCode.Unavailable)
        {
            _loggerEventGrid.Warning(
                "No se pudo obtener IdAffinity desde CompaniaNegocio mediante gRPC",
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.IdCompania, idCompania.ToString() },
                    { ClavesLoggingInfra.StatusCode, ex.StatusCode.ToString() }
                });
        }

        return null;
    }

    public async Task<int> ObtenerIdEmpresaConFallbackAsync(Guid idCompania, Guid idVentas, CancellationToken cancellationToken = default)
    {
        var idEmpresa = await ObtenerIdEmpresaDesdeCompaniaAsync(idCompania, cancellationToken);
        
        if (idEmpresa.HasValue)
        {
            return idEmpresa.Value;
        }

        var excepcion = new InvalidOperationException(
            $"No se pudo obtener el idSponsor (IdAffinity) para la compañía {idCompania}. " +
            "El idSponsor debe estar configurado en CompaniaNegocio y obtenerse del token del usuario.");
        
        _loggerEventGrid.Error(
            "No se pudo obtener IdAffinity desde CompaniaNegocio mediante gRPC",
            excepcion,
            new Dictionary<string, string>
            {
                { ClavesLoggingInfra.IdCompania, idCompania.ToString() },
                { ClavesLoggingCore.IdVentas, idVentas.ToString() }
            });

        throw excepcion;
    }
}
