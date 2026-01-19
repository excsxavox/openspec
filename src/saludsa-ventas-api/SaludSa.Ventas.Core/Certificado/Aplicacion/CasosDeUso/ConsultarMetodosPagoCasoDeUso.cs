using System;
using System.Linq;
using System.Text.Json;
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
        CancellationToken cancellationToken = default)
    {
        var metodosPago = await _repositorio.ObtenerPorVentaAsync(
            request.IdVentas,
            cancellationToken);

        var metodosPagoDto = metodosPago.Select(mp =>
        {
            TarjetaCreditoDto? tarjetaCredito = null;
            TransferenciaBancariaDto? transferenciaBancaria = null;

            // Intentar deserializar la información del método de pago
            if (!string.IsNullOrWhiteSpace(mp.InformacionMetodoPago))
            {
                try
                {
                    // Intentar deserializar como tarjeta de crédito
                    var tarjetaInfo = JsonSerializer.Deserialize<JsonElement>(mp.InformacionMetodoPago);
                    if (tarjetaInfo.TryGetProperty("NumeroTarjeta", out _))
                    {
                        tarjetaCredito = JsonSerializer.Deserialize<TarjetaCreditoDto>(mp.InformacionMetodoPago);
                    }
                    // Intentar deserializar como transferencia bancaria
                    else if (tarjetaInfo.TryGetProperty("NombreBanco", out _))
                    {
                        transferenciaBancaria = JsonSerializer.Deserialize<TransferenciaBancariaDto>(mp.InformacionMetodoPago);
                    }
                }
                catch
                {
                    // Si falla la deserialización, se dejan como null
                }
            }

            return new MetodoPagoDto
            {
                IdMetodosPago = mp.IdMetodosPago,
                IdVentas = mp.IdVentas,
                IdCatTipoMetodoPago = mp.IdCatTipoMetodoPago,
                InformacionMetodoPago = mp.InformacionMetodoPago,
                Observaciones = mp.Observaciones,
                Activo = mp.Activo,
                FechaCreacion = mp.FechaCreacion,
                TarjetaCredito = tarjetaCredito,
                TransferenciaBancaria = transferenciaBancaria
            };
        }).ToList();

        var response = new ConsultarMetodosPagoResponse
        {
            MetodosPago = metodosPagoDto
        };

        return Resultado<ConsultarMetodosPagoResponse>.Exito(response);
    }
}
