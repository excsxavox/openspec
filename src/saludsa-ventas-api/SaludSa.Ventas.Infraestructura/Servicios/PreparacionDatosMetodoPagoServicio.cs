using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio para preparar datos de método de pago para Affinity
/// </summary>
public class PreparacionDatosMetodoPagoServicio : IPreparacionDatosMetodoPagoServicio
{
    private readonly IConversionCodigosAffinityServicio _conversionCodigosAffinityServicio;
    private readonly IObtencionMetodosPagoServicio _obtencionMetodosPagoServicio;

    public PreparacionDatosMetodoPagoServicio(
        IConversionCodigosAffinityServicio conversionCodigosAffinityServicio,
        IObtencionMetodosPagoServicio obtencionMetodosPagoServicio)
    {
        _conversionCodigosAffinityServicio = conversionCodigosAffinityServicio ?? throw new ArgumentNullException(nameof(conversionCodigosAffinityServicio));
        _obtencionMetodosPagoServicio = obtencionMetodosPagoServicio ?? throw new ArgumentNullException(nameof(obtencionMetodosPagoServicio));
    }

    public async Task<(string? tipoCuenta, string numeroCuenta, int tipoCuentaId)> PrepararDatosMetodoPagoAsync(
        MetodoPagoCliente? metodoPagoActivo,
        CancellationToken cancellationToken = default,
        bool usarCuentaPorDefectoRegistroNominaSiSinMetodoPago = false)
    {
        if (usarCuentaPorDefectoRegistroNominaSiSinMetodoPago && metodoPagoActivo == null)
        {
            var idTipoNullable = await _conversionCodigosAffinityServicio.ConvertirCodigoTipoCuentaAIdAffinityAsync(
                ValoresAdicionales.TipoCuentaRegistroPersonaSinMetodoPagoNomina,
                cancellationToken).ConfigureAwait(false);
            if (!idTipoNullable.HasValue)
            {
                throw new InvalidOperationException(
                    $"No se pudo resolver el tipo de cuenta '{ValoresAdicionales.TipoCuentaRegistroPersonaSinMetodoPagoNomina}' " +
                    "para registro en Affinity sin método de pago (nómina). Verifique el catálogo de tipos de cuenta.");
            }

            return (
                ValoresAdicionales.TipoCuentaRegistroPersonaSinMetodoPagoNomina,
                ValoresAdicionales.NumeroCuentaRegistroPersonaSinMetodoPagoNomina,
                idTipoNullable.Value);
        }

        (long _, string? tipoCuenta, string? numeroCuenta, int? idAffinityDelJson) = await _obtencionMetodosPagoServicio.ExtraerDatosMetodoPagoAsync(metodoPagoActivo, cancellationToken);

        if (string.IsNullOrWhiteSpace(numeroCuenta))
        {
            throw new InvalidOperationException("No se puede registrar: el número de cuenta es requerido.");
        }

        int tipoCuentaId;
        
        // Si IdAffinity viene en el JSON, usarlo directamente
        if (idAffinityDelJson.HasValue)
        {
            tipoCuentaId = idAffinityDelJson.Value;
        }
        else
        {
            // Fallback: convertir código de tipo de cuenta a ID de Affinity
            var tipoCuentaIdNullable = await _conversionCodigosAffinityServicio.ConvertirCodigoTipoCuentaAIdAffinityAsync(tipoCuenta, cancellationToken);
            if (!tipoCuentaIdNullable.HasValue)
            {
                throw new InvalidOperationException($"No se pudo convertir el código de tipo de cuenta '{tipoCuenta}' a ID de Affinity");
            }
            tipoCuentaId = tipoCuentaIdNullable.Value;
        }
        
        return (tipoCuenta, numeroCuenta, tipoCuentaId);
    }

    public async Task<(string? tipoCuenta, string numeroCuenta, int tipoCuentaIdAffinity)> PrepararDatosMetodoPagoParaBienesAsync(
        MetodoPagoCliente? metodoPagoActivo,
        CancellationToken cancellationToken = default)
    {
        (long _, string? tipoCuenta, string? numeroCuenta, int? _) = await _obtencionMetodosPagoServicio.ExtraerDatosMetodoPagoAsync(metodoPagoActivo, cancellationToken);
        
        if (string.IsNullOrWhiteSpace(numeroCuenta))
        {
            throw new InvalidOperationException("No se puede registrar: el número de cuenta es requerido para bienes");
        }

        var tipoCuentaIdAffinityNullable = await _conversionCodigosAffinityServicio.ConvertirCodigoTipoCuentaAIdAffinityAsync(tipoCuenta, cancellationToken);
        
        if (!tipoCuentaIdAffinityNullable.HasValue)
        {
            throw new InvalidOperationException($"No se pudo convertir el código de tipo de cuenta '{tipoCuenta}' a ID de Affinity para bienes");
        }
        
        int tipoCuentaIdAffinity = tipoCuentaIdAffinityNullable.Value;

        return (tipoCuenta, numeroCuenta, tipoCuentaIdAffinity);
    }
}
