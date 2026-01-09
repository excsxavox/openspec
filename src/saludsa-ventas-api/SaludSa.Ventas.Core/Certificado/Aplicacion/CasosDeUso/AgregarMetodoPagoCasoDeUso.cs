using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;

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
        CancellationToken cancellationToken)
    {
        // Validaciones
        if (string.IsNullOrWhiteSpace(request.Tipo))
        {
            return Resultado<AgregarMetodoPagoResponse>.Fallo(
                "El tipo de método de pago es requerido");
        }

        if (request.Tipo == "TARJETA_CREDITO" && request.TarjetaCredito == null)
        {
            return Resultado<AgregarMetodoPagoResponse>.Fallo(
                "Los datos de tarjeta de crédito son requeridos");
        }

        if (request.Tipo == "TRANSFERENCIA_BANCARIA" && request.TransferenciaBancaria == null)
        {
            return Resultado<AgregarMetodoPagoResponse>.Fallo(
                "Los datos de transferencia bancaria son requeridos");
        }

        // Crear entidad MetodoPago
        var metodoPago = new Core.Certificado.Entidades.MetodoPago
        {
            IdCompania = request.IdCompania,
            IdClienteTipo = request.IdClienteTipo,
            Tipo = request.Tipo,
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            UsuarioCreacion = request.UsuarioCreacion
        };

        // Agregar datos específicos según el tipo
        if (request.Tipo == "TARJETA_CREDITO" && request.TarjetaCredito != null)
        {
            metodoPago.TarjetaCredito = new Core.Certificado.Entidades.TarjetaCredito
            {
                NumeroTarjeta = request.TarjetaCredito.NumeroTarjeta,
                TitularTarjeta = request.TarjetaCredito.TitularTarjeta,
                FechaExpiracion = request.TarjetaCredito.FechaExpiracion,
                TipoTarjeta = request.TarjetaCredito.TipoTarjeta,
                Activo = true,
                FechaCreacion = DateTime.UtcNow,
                UsuarioCreacion = request.UsuarioCreacion
            };
        }
        else if (request.Tipo == "TRANSFERENCIA_BANCARIA" && request.TransferenciaBancaria != null)
        {
            metodoPago.TransferenciaBancaria = new Core.Certificado.Entidades.TransferenciaBancaria
            {
                NombreBanco = request.TransferenciaBancaria.NombreBanco,
                NumeroCuenta = request.TransferenciaBancaria.NumeroCuenta,
                TipoCuenta = request.TransferenciaBancaria.TipoCuenta,
                Activo = true,
                FechaCreacion = DateTime.UtcNow,
                UsuarioCreacion = request.UsuarioCreacion
            };
        }

        // Guardar en repositorio
        var metodoPagoGuardado = await _repositorio.AgregarAsync(metodoPago, cancellationToken);

        var response = new AgregarMetodoPagoResponse
        {
            Id = metodoPagoGuardado.Id,
            Tipo = metodoPagoGuardado.Tipo,
            Activo = metodoPagoGuardado.Activo,
            FechaCreacion = metodoPagoGuardado.FechaCreacion
        };

        return Resultado<AgregarMetodoPagoResponse>.Exito(response);
    }
}
