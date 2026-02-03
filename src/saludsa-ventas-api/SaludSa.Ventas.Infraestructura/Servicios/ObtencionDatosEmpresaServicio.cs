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
    private readonly ILoggerPort _logger;

    public ObtencionDatosEmpresaServicio(
        DependenciasGrpcClientes grpcClientes,
        ILoggerPort logger)
    {
        _grpcClientes = grpcClientes ?? throw new ArgumentNullException(nameof(grpcClientes));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<int?> ObtenerIdEmpresaDesdeCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default)
    {
        try
        {
            var (idAffinity, encontrado) = await _grpcClientes.UsuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(
                idCompania, cancellationToken);

            if (encontrado && idAffinity.HasValue)
            {
                return idAffinity.Value;
            }
        }
        catch (RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.NotFound || ex.StatusCode == Grpc.Core.StatusCode.Unavailable)
        {
            _logger.Warning(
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

        _logger.Warning(
            "No se pudo obtener IdAffinity desde CompaniaNegocio mediante gRPC, usando valor por defecto 9",
            new Dictionary<string, string>
            {
                { ClavesLoggingInfra.IdCompania, idCompania.ToString() },
                { ClavesLoggingCore.IdVentas, idVentas.ToString() }
            });

        return 9; // Valor por defecto para pruebas
    }
}
