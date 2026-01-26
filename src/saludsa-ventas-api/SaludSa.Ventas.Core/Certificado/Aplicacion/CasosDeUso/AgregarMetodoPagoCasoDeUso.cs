using System;
using System.Threading;
using System.Threading.Tasks;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

public class AgregarMetodoPagoCasoDeUso : IAgregarMetodoPagoCasoDeUso
{
    private readonly IMetodoPagoRepositorio _repositorio;

    public AgregarMetodoPagoCasoDeUso(IMetodoPagoRepositorio repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<Resultado<AgregarMetodoPagoResponse>> EjecutarAsync(
        AgregarMetodoPagoRequest request,
        CancellationToken cancellationToken = default)
    {
        // Validaciones
        if (request.IdVentas == Guid.Empty)
        {
            return Resultado<AgregarMetodoPagoResponse>.Fallo(
                "El ID de venta es requerido");
        }

        if (string.IsNullOrWhiteSpace(request.IdCatTipoMetodoPago))
        {
            return Resultado<AgregarMetodoPagoResponse>.Fallo(
                "El tipo de método de pago es requerido");
        }

        // Serializar información específica a JSON usando helper compartido
        string informacionMetodoPagoJson = MetodoPagoJsonHelper.SerializarInformacionMetodoPago(
            request.TarjetaCredito,
            request.TransferenciaBancaria,
            request.IdCatTipoMetodoPago);

        // Crear entidad MetodoPago
        var metodoPago = new Core.Certificado.Entidades.MetodoPago
        {
            IdMetodosPago = Guid.NewGuid(),
            IdVentas = request.IdVentas,
            IdCatTipoMetodoPago = request.IdCatTipoMetodoPago,
            InformacionMetodoPago = informacionMetodoPagoJson,
            Observaciones = request.Observaciones,
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            UsuarioCreacion = request.UsuarioCreacion
        };

        // Guardar en repositorio
        var metodoPagoGuardado = await _repositorio.AgregarAsync(metodoPago, cancellationToken);

        var response = new AgregarMetodoPagoResponse
        {
            IdMetodosPago = metodoPagoGuardado.IdMetodosPago,
            IdVentas = metodoPagoGuardado.IdVentas,
            IdCatTipoMetodoPago = metodoPagoGuardado.IdCatTipoMetodoPago,
            Activo = metodoPagoGuardado.Activo,
            FechaCreacion = metodoPagoGuardado.FechaCreacion
        };

        return Resultado<AgregarMetodoPagoResponse>.Exito(response);
    }
}
