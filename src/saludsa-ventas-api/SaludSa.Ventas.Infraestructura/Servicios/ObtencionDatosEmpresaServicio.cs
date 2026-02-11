using Grpc.Core;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio para obtener datos de empresa (IdAffinity)
/// </summary>
public class ObtencionDatosEmpresaServicio : IObtencionDatosEmpresaServicio
{
    private readonly DependenciasGrpcClientes _grpcClientes;

    public ObtencionDatosEmpresaServicio(
        DependenciasGrpcClientes grpcClientes)
    {
        _grpcClientes = grpcClientes ?? throw new ArgumentNullException(nameof(grpcClientes));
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
            // Retornar null cuando el servicio no está disponible o no se encuentra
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

        throw new InvalidOperationException(
            $"No se pudo obtener el idSponsor (IdAffinity) para la compañía {idCompania}. " +
            "El idSponsor debe estar configurado en CompaniaNegocio y obtenerse del token del usuario.");
    }
}
