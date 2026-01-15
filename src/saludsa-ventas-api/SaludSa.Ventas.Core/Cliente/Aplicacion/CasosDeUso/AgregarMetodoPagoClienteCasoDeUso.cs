using System;
using System.Threading;
using System.Threading.Tasks;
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

    public AgregarMetodoPagoClienteCasoDeUso(IMetodoPagoClienteRepositorio repositorio)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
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

        // Serializar información específica a JSON usando helper compartido
        string informacionMetodoPagoJson = MetodoPagoJsonHelper.SerializarInformacionMetodoPago(
            request.TarjetaCredito,
            request.TransferenciaBancaria);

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
