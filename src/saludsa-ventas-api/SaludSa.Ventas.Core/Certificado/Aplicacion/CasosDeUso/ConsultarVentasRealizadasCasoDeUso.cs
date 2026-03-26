using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

public sealed class ConsultarVentasRealizadasCasoDeUso
    : IConsultarVentasRealizadasCasoDeUso
{
    private readonly IServicioVentasRealizadas _servicio;

    public ConsultarVentasRealizadasCasoDeUso(
        IServicioVentasRealizadas servicio)
    {
        _servicio = servicio;
    }

    public async Task<Resultado<ConsultarVentasRealizadasResponse>> EjecutarAsync(
        ConsultarVentasRealizadasRequest request,
        CancellationToken cancellationToken = default)
    {
        var ventas = await _servicio.ObtenerAsync(
            request.UsuarioId,
            cancellationToken);

        var response = new ConsultarVentasRealizadasResponse
        {
            Ventas = ventas.Select(v => new VentaRealizadaDto
            {
                VentaId = v.VentaId,
                Estado = v.Estado,
                FechaRealizacion = v.FechaRealizacion,
                Monto = v.Monto
            }).ToList()
        };

        return Resultado<ConsultarVentasRealizadasResponse>.Exito(response);
    }
}
