using System.Threading;
using System.Threading.Tasks;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

public class ConsultarVentasPendientesCasoDeUso
    : IConsultarVentasPendientesCasoDeUso
{
    private readonly IServicioVentasPendientes _servicio;

    public ConsultarVentasPendientesCasoDeUso(
        IServicioVentasPendientes servicio)
    {
        _servicio = servicio;
    }

    public async Task<Resultado<ConsultarVentasPendientesResponse>> EjecutarAsync(
        ConsultarVentasPendientesRequest request,
        CancellationToken cancellationToken = default)
    {
        var ventas = await _servicio.ObtenerPendientesAsync(
            request.UsuarioId,
            cancellationToken);

        var response = new ConsultarVentasPendientesResponse
        {
            Ventas = ventas.Select(v => new VentaPendienteDto
            {
                VentaId = v.VentaId,
                Estado = v.Estado,
                FechaCreacion = v.FechaCreacion
            }).ToList()
        };

        return Resultado<ConsultarVentasPendientesResponse>.Exito(response);
    }

}
