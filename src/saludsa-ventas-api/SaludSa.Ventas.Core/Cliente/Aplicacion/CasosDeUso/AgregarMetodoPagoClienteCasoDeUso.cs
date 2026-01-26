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

        // Extraer últimos 4 dígitos desencriptando si es necesario
        var ultimos4Digitos = await ExtraerUltimos4DigitosAsync(
            request.TarjetaCredito,
            request.TransferenciaBancaria,
            _seguridadGrpcClient,
            _logger,
            cancellationToken);

        // Serializar información específica a JSON usando helper compartido con los últimos 4 dígitos
        string informacionMetodoPagoJson = MetodoPagoJsonHelper.SerializarInformacionMetodoPago(
            request.TarjetaCredito,
            request.TransferenciaBancaria,
            request.IdCatTipoMetodoPago,
            ultimos4Digitos.Tarjeta,
            ultimos4Digitos.Cuenta);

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
