using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.CasosDeUso;

public class ConsultarMetodosPagoClienteCasoDeUso : IConsultarMetodosPagoClienteCasoDeUso
{
    private readonly IMetodoPagoClienteRepositorio _repositorio;

    public ConsultarMetodosPagoClienteCasoDeUso(IMetodoPagoClienteRepositorio repositorio)
    {
        _repositorio = repositorio ?? throw new System.ArgumentNullException(nameof(repositorio));
    }

    public async Task<Resultado<ConsultarMetodosPagoClienteResponse>> EjecutarAsync(
        ConsultarMetodosPagoClienteRequest request,
        CancellationToken cancellationToken = default)
    {
        var filtros = new ConsultarMetodosPagoClienteFiltros
        {
            IdClientes = request.IdClientes,
            IdCatTipoMetodoPago = request.IdCatTipoMetodoPago,
            Activo = request.Activo
        };

        var metodosPago = await _repositorio.ConsultarTodosAsync(filtros, cancellationToken);

        var metodosPagoDto = metodosPago.Select(mp =>
        {
            TarjetaCreditoClienteDto? tarjetaCredito = null;
            TransferenciaBancariaClienteDto? transferenciaBancaria = null;

            // Intentar deserializar la información del método de pago
            if (!string.IsNullOrWhiteSpace(mp.InformacionMetodoPago))
            {
                try
                {
                    // Intentar deserializar como tarjeta de crédito
                    var tarjetaInfo = JsonSerializer.Deserialize<JsonElement>(mp.InformacionMetodoPago);
                    if (tarjetaInfo.TryGetProperty("NumeroTarjeta", out _))
                    {
                        var tarjetaData = JsonSerializer.Deserialize<JsonElement>(mp.InformacionMetodoPago);
                        tarjetaCredito = new TarjetaCreditoClienteDto
                        {
                            NumeroTarjeta = tarjetaData.GetProperty("NumeroTarjeta").GetString() ?? string.Empty,
                            TitularTarjeta = tarjetaData.GetProperty("TitularTarjeta").GetString() ?? string.Empty,
                            FechaExpiracion = tarjetaData.GetProperty("FechaExpiracion").GetString() ?? string.Empty,
                            TipoTarjeta = tarjetaData.GetProperty("TipoTarjeta").GetString() ?? string.Empty
                        };
                    }
                    // Intentar deserializar como transferencia bancaria
                    else if (tarjetaInfo.TryGetProperty("NombreBanco", out _))
                    {
                        var transferenciaData = JsonSerializer.Deserialize<JsonElement>(mp.InformacionMetodoPago);
                        transferenciaBancaria = new TransferenciaBancariaClienteDto
                        {
                            NombreBanco = transferenciaData.GetProperty("NombreBanco").GetString() ?? string.Empty,
                            NumeroCuenta = transferenciaData.GetProperty("NumeroCuenta").GetString() ?? string.Empty,
                            TipoCuenta = transferenciaData.GetProperty("TipoCuenta").GetString() ?? string.Empty
                        };
                    }
                }
                catch
                {
                    // Si falla la deserialización, se dejan como null
                }
            }

            return new MetodoPagoClienteDto
            {
                IdMetodosPago = mp.IdMetodosPago,
                IdClientes = mp.IdClientes,
                IdCatTipoMetodoPago = mp.IdCatTipoMetodoPago,
                InformacionMetodoPago = mp.InformacionMetodoPago,
                Observaciones = mp.Observaciones,
                Activo = mp.Activo,
                FechaCreacion = mp.FechaCreacion,
                TarjetaCredito = tarjetaCredito,
                TransferenciaBancaria = transferenciaBancaria
            };
        }).ToList();

        var response = new ConsultarMetodosPagoClienteResponse
        {
            MetodosPago = metodosPagoDto
        };

        return Resultado<ConsultarMetodosPagoClienteResponse>.Exito(response);
    }
}
