using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Grpc.VentasIncentivosPuntos;
using SaludSa.Compartido.Grpc.VentasIncentivosReporte;
using PuntosPerfil = SaludSa.Compartido.Grpc.VentasIncentivosPuntos.PerfilIncentivoExportacion;
using ReportePerfil = SaludSa.Compartido.Grpc.VentasIncentivosReporte.PerfilIncentivoExportacion;

namespace SaludSa.Ventas.Api.Grpc;

/// <summary>
/// Construye entradas de dominio a partir de los mensajes protobuf <c>perfiles</c> de exportación.
/// </summary>
public static class IncentivosExportacionPerfilesGrpcEntradaFabrica
{
    /// <summary>
    /// Mapea los perfiles recibidos en el RPC de incentivos por puntos.
    /// </summary>
    public static List<PerfilIncentivoExportacionEntrada> DesdeGrpcPuntos(
        Google.Protobuf.Collections.RepeatedField<PuntosPerfil> perfiles)
    {
        var lista = new List<PerfilIncentivoExportacionEntrada>(perfiles.Count);
        foreach (var p in perfiles)
        {
            _ = Guid.TryParse(p.IdPerfil, out var id);
            lista.Add(new PerfilIncentivoExportacionEntrada
            {
                IdPerfil = id,
                CodigoPerfil = p.CodigoPerfil
            });
        }

        return lista;
    }

    /// <summary>
    /// Mapea los perfiles recibidos en el RPC de reporte de incentivos (resumen ventas mensual).
    /// </summary>
    public static List<PerfilIncentivoExportacionEntrada> DesdeGrpcReporte(
        Google.Protobuf.Collections.RepeatedField<ReportePerfil> perfiles)
    {
        var lista = new List<PerfilIncentivoExportacionEntrada>(perfiles.Count);
        foreach (var p in perfiles)
        {
            _ = Guid.TryParse(p.IdPerfil, out var id);
            lista.Add(new PerfilIncentivoExportacionEntrada
            {
                IdPerfil = id,
                CodigoPerfil = p.CodigoPerfil
            });
        }

        return lista;
    }
}
