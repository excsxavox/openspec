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
using static SaludSa.Ventas.Core.Shared.Aplicacion.Helpers.MetodoPagoDesencriptacionHelper;
using static SaludSa.Ventas.Core.Shared.Aplicacion.Helpers.MetodoPagoValidacionHelper;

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
        var errorValidacion = ValidarRequestAgregar(request);
        if (errorValidacion != null)
        {
            return Resultado<AgregarMetodoPagoClienteResponse>.Fallo(errorValidacion);
        }

        // Los últimos 4 dígitos ahora vienen desde el frontend en el request
        // Solo intentar desencriptar si no están presentes en el request
        string? ultimos4DigitosTarjeta = null;
        string? ultimos4DigitosCuenta = null;

        if (request.TarjetaCredito != null && string.IsNullOrWhiteSpace(request.TarjetaCredito.Ultimos4Digitos))
        {
            // Solo desencriptar si no vienen los últimos 4 dígitos desde el frontend
            var ultimos4Digitos = await ExtraerUltimos4DigitosAsync(
                request.TarjetaCredito,
                null,
                _seguridadGrpcClient,
                _logger,
                cancellationToken);
            ultimos4DigitosTarjeta = ultimos4Digitos.Tarjeta;
        }
        else if (request.TarjetaCredito != null)
        {
            ultimos4DigitosTarjeta = request.TarjetaCredito.Ultimos4Digitos;
        }

        if (request.TransferenciaBancaria != null && string.IsNullOrWhiteSpace(request.TransferenciaBancaria.Ultimos4Digitos))
        {
            // Solo desencriptar si no vienen los últimos 4 dígitos desde el frontend
            var ultimos4Digitos = await ExtraerUltimos4DigitosAsync(
                null,
                request.TransferenciaBancaria,
                _seguridadGrpcClient,
                _logger,
                cancellationToken);
            ultimos4DigitosCuenta = ultimos4Digitos.Cuenta;
        }
        else if (request.TransferenciaBancaria != null)
        {
            ultimos4DigitosCuenta = request.TransferenciaBancaria.Ultimos4Digitos;
        }

        // Serializar información específica a JSON usando helper compartido con los últimos 4 dígitos
        string informacionMetodoPagoJson = MetodoPagoJsonHelper.SerializarInformacionMetodoPago(
            request.TarjetaCredito,
            request.TransferenciaBancaria,
            request.IdCatTipoMetodoPago,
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
