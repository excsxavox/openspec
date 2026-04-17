using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Grpc.VentasIncentivosPuntos;
using SaludSa.Compartido.Grpc.VentasIncentivosReporte;

namespace SaludSa.Compartido.Grpc.Incentivos;

/// <summary>
/// Mapea la colección <c>perfiles</c> del contrato HTTP/DTO a mensajes protobuf (paquetes distintos de puntos y reporte).
/// </summary>
public static class IncentivosExportacionPerfilesGrpcMapeador
{
    /// <summary>
    /// Rellena el campo repetido de la solicitud gRPC de incentivos por puntos.
    /// </summary>
    public static void AsignarAPuntos(
        IReadOnlyList<PerfilIncentivoExportacionEntrada> perfiles,
        IncentivosPuntosExportacionSolicitud solicitud)
    {
        solicitud.Perfiles.Clear();
        foreach (var p in perfiles)
        {
            solicitud.Perfiles.Add(new global::SaludSa.Compartido.Grpc.VentasIncentivosPuntos.PerfilIncentivoExportacion
            {
                IdPerfil = p.IdPerfil.ToString("D"),
                CodigoPerfil = p.CodigoPerfil?.Trim() ?? string.Empty
            });
        }
    }

    /// <summary>
    /// Rellena el campo repetido de la solicitud gRPC de resumen incentivos ventas mensual.
    /// </summary>
    public static void AsignarAReporte(
        IReadOnlyList<PerfilIncentivoExportacionEntrada> perfiles,
        ConsultarResumenIncentivosVentasMensualExportacionSolicitud solicitud)
    {
        solicitud.Perfiles.Clear();
        foreach (var p in perfiles)
        {
            solicitud.Perfiles.Add(new global::SaludSa.Compartido.Grpc.VentasIncentivosReporte.PerfilIncentivoExportacion
            {
                IdPerfil = p.IdPerfil.ToString("D"),
                CodigoPerfil = p.CodigoPerfil?.Trim() ?? string.Empty
            });
        }
    }
}
