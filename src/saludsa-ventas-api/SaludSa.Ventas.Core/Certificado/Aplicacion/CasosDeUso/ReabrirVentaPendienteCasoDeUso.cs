using System.Threading;
using System.Threading.Tasks;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

public sealed class ReabrirVentaPendienteCasoDeUso
    : IReabrirVentaPendienteCasoDeUso
{
    private readonly IServicioVentasPendientes _servicio;

    public ReabrirVentaPendienteCasoDeUso(
        IServicioVentasPendientes servicio)
    {
        _servicio = servicio;
    }

    public async Task<Resultado<ReabrirVentaPendienteResponse>> EjecutarAsync(
        ReabrirVentaPendienteRequest request,
        CancellationToken cancellationToken = default)
    {
        var ok = await _servicio.ReabrirAsync(
            request.VentaId,
            request.UsuarioId,
            cancellationToken);

        if (!ok)
            return Resultado<ReabrirVentaPendienteResponse>
                .Fallo("No se pudo reabrir la venta");

        return Resultado<ReabrirVentaPendienteResponse>.Exito(
            new ReabrirVentaPendienteResponse
            {
                VentaId = request.VentaId,
                Reabierta = true
            });
    }
}
