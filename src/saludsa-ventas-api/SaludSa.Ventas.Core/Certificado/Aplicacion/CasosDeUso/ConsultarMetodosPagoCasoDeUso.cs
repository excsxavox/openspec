using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

public class ConsultarMetodosPagoCasoDeUso : IConsultarMetodosPagoCasoDeUso
{
    private readonly IMetodoPagoRepositorio _repositorio;

    public ConsultarMetodosPagoCasoDeUso(IMetodoPagoRepositorio repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<Resultado<ConsultarMetodosPagoResponse>> EjecutarAsync(
        ConsultarMetodosPagoRequest request,
        CancellationToken cancellationToken)
    {
        var metodosPago = await _repositorio.ObtenerPorClienteAsync(
            request.ClienteId,
            cancellationToken);

        var metodosPagoDto = metodosPago.Select(mp => new MetodoPagoDto
        {
            Id = mp.Id,
            Tipo = mp.Tipo,
            Activo = mp.Activo,
            FechaCreacion = mp.FechaCreacion,
            TarjetaCredito = mp.TarjetaCredito != null ? new TarjetaCreditoDto
            {
                Id = mp.TarjetaCredito.Id,
                NumeroTarjeta = mp.TarjetaCredito.NumeroTarjeta,
                TitularTarjeta = mp.TarjetaCredito.TitularTarjeta,
                FechaExpiracion = mp.TarjetaCredito.FechaExpiracion,
                TipoTarjeta = mp.TarjetaCredito.TipoTarjeta
            } : null,
            TransferenciaBancaria = mp.TransferenciaBancaria != null ? new TransferenciaBancariaDto
            {
                Id = mp.TransferenciaBancaria.Id,
                NombreBanco = mp.TransferenciaBancaria.NombreBanco,
                NumeroCuenta = mp.TransferenciaBancaria.NumeroCuenta,
                TipoCuenta = mp.TransferenciaBancaria.TipoCuenta
            } : null
        }).ToList();

        var response = new ConsultarMetodosPagoResponse
        {
            MetodosPago = metodosPagoDto
        };

        return Resultado<ConsultarMetodosPagoResponse>.Exito(response);
    }
}
