using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.CasosDeUso;

public class AgregarMetodoPagoClienteCasoDeUso : IAgregarMetodoPagoClienteCasoDeUso
{
    private readonly IMetodoPagoClienteRepositorio _repositorio;
    private readonly ISeguridadGrpcClient _seguridadGrpcClient;
    private readonly ILogger<AgregarMetodoPagoClienteCasoDeUso> _logger;

    public AgregarMetodoPagoClienteCasoDeUso(
        IMetodoPagoClienteRepositorio repositorio,
        ISeguridadGrpcClient seguridadGrpcClient,
        ILogger<AgregarMetodoPagoClienteCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _seguridadGrpcClient = seguridadGrpcClient ?? throw new ArgumentNullException(nameof(seguridadGrpcClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<Resultado<AgregarMetodoPagoClienteResponse>> EjecutarAsync(
        AgregarMetodoPagoClienteRequest request,
        CancellationToken cancellationToken = default)
    {
        // Validaciones
        if (request.IdClientes == Guid.Empty)
        {
            return Resultado<AgregarMetodoPagoClienteResponse>.Fallo(
                "El ID de cliente es requerido");
        }

        if (string.IsNullOrWhiteSpace(request.IdCatTipoMetodoPago))
        {
            return Resultado<AgregarMetodoPagoClienteResponse>.Fallo(
                "El tipo de método de pago es requerido");
        }

        // Extraer últimos 4 dígitos desencriptando si es necesario
        string? ultimos4DigitosTarjeta = null;
        string? ultimos4DigitosCuenta = null;

        if (request.TarjetaCredito != null && !string.IsNullOrWhiteSpace(request.TarjetaCredito.NumeroTarjeta))
        {
            try
            {
                // Desencriptar el número de tarjeta cifrado con RSA
                var numeroPlano = await _seguridadGrpcClient.DesencriptarRSAAsync(
                    request.TarjetaCredito.NumeroTarjeta, cancellationToken);
                
                // Extraer los últimos 4 dígitos del número desencriptado
                ultimos4DigitosTarjeta = MetodoPagoJsonHelper.ExtraerUltimos4Digitos(numeroPlano);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, 
                    "No se pudo desencriptar el número de tarjeta para extraer los últimos 4 dígitos. " +
                    "Se intentará extraer del número cifrado directamente.");
                // Si falla la desencriptación, intentar extraer del número cifrado (puede no funcionar correctamente)
                ultimos4DigitosTarjeta = MetodoPagoJsonHelper.ExtraerUltimos4Digitos(request.TarjetaCredito.NumeroTarjeta);
            }
        }

        if (request.TransferenciaBancaria != null && !string.IsNullOrWhiteSpace(request.TransferenciaBancaria.NumeroCuenta))
        {
            try
            {
                // Desencriptar el número de cuenta cifrado con RSA
                var numeroPlano = await _seguridadGrpcClient.DesencriptarRSAAsync(
                    request.TransferenciaBancaria.NumeroCuenta, cancellationToken);
                
                // Extraer los últimos 4 dígitos del número desencriptado
                ultimos4DigitosCuenta = MetodoPagoJsonHelper.ExtraerUltimos4Digitos(numeroPlano);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, 
                    "No se pudo desencriptar el número de cuenta para extraer los últimos 4 dígitos. " +
                    "Se intentará extraer del número cifrado directamente.");
                // Si falla la desencriptación, intentar extraer del número cifrado (puede no funcionar correctamente)
                ultimos4DigitosCuenta = MetodoPagoJsonHelper.ExtraerUltimos4Digitos(request.TransferenciaBancaria.NumeroCuenta);
            }
        }

        // Serializar información específica a JSON usando helper compartido con los últimos 4 dígitos
        string informacionMetodoPagoJson = MetodoPagoJsonHelper.SerializarInformacionMetodoPago(
            request.TarjetaCredito,
            request.TransferenciaBancaria,
            ultimos4DigitosTarjeta,
            ultimos4DigitosCuenta);

        // Crear entidad MetodoPagoCliente
        var metodoPago = new MetodoPagoCliente
        {
            IdMetodosPago = Guid.NewGuid(),
            IdClientes = request.IdClientes,
            IdCatTipoMetodoPago = request.IdCatTipoMetodoPago,
            InformacionMetodoPago = informacionMetodoPagoJson,
            Observaciones = request.Observaciones,
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            UsuarioCreacion = request.UsuarioCreacion
        };

        // Guardar en repositorio
        var metodoPagoGuardado = await _repositorio.AgregarAsync(metodoPago, cancellationToken);

        var response = new AgregarMetodoPagoClienteResponse
        {
            IdMetodosPago = metodoPagoGuardado.IdMetodosPago,
            FechaCreacion = metodoPagoGuardado.FechaCreacion
        };

        return Resultado<AgregarMetodoPagoClienteResponse>.Exito(response);
    }
}
