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
using static SaludSa.Ventas.Core.Shared.Aplicacion.Helpers.MetodoPagoValidacionHelper;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para agregar un método de pago a un cliente
/// </summary>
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

    /// <summary>
    /// Ejecuta el caso de uso para agregar un método de pago al cliente
    /// </summary>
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

        // Procesar y serializar método de pago usando helper compartido
        string informacionMetodoPagoJson = await MetodoPagoProcesamientoHelper.ProcesarYSerializarMetodoPagoAsync(
            request.TarjetaCredito,
            request.TransferenciaBancaria,
            request.IdCatTipoMetodoPago,
            _seguridadGrpcClient,
            _logger,
            cancellationToken);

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
