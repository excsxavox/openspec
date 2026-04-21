using Grpc.Core;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Incentivos;

namespace SaludSa.Ventas.Api.Grpc;

/// <summary>
/// Valida <c>perfiles</c> en la frontera gRPC y lanza <see cref="RpcException"/> con <see cref="StatusCode.InvalidArgument"/> si no cumplen el contrato.
/// </summary>
public static class IncentivosExportacionPerfilesGrpcValidador
{
    /// <summary>
    /// Valida la colección y lanza <see cref="RpcException"/> si es inválida.
    /// </summary>
    public static void AsegurarValidosOThrowRpc(IReadOnlyList<PerfilIncentivoExportacionEntrada> perfiles)
    {
        var mensaje = IncentivosExportacionPerfilesValidador.ObtenerMensajeErrorSiInvalido(perfiles);
        if (mensaje is not null)
            throw new RpcException(new Status(StatusCode.InvalidArgument, mensaje));
    }
}
