using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;
using SaludSa.Ventas.Infraestructura.Constantes;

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
        CancellationToken cancellationToken = default)
    {
        (long _, string? tipoCuenta, string? numeroCuenta, int? idAffinityDelJson) = _obtencionMetodosPagoServicio.ExtraerDatosMetodoPago(metodoPagoActivo);
        
        if (string.IsNullOrWhiteSpace(numeroCuenta))
        {
            throw new InvalidOperationException("No se puede registrar: el número de cuenta es requerido");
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
        (long _, string? tipoCuenta, string? numeroCuenta, int? _) = _obtencionMetodosPagoServicio.ExtraerDatosMetodoPago(metodoPagoActivo);
        
        if (string.IsNullOrWhiteSpace(numeroCuenta))
        {
            numeroCuenta = ValoresAdicionales.NumeroCuentaFallback;
        }

        var tipoCuentaIdAffinityNullable = await _conversionCodigosAffinityServicio.ConvertirCodigoTipoCuentaAIdAffinityAsync(tipoCuenta, cancellationToken);
        int tipoCuentaIdAffinity;
        
        if (!tipoCuentaIdAffinityNullable.HasValue)
        {
            tipoCuentaIdAffinity = ValoresAdicionales.TipoCuentaIdAffinityFallbackValor;
        }
        else
        {
            tipoCuentaIdAffinity = tipoCuentaIdAffinityNullable.Value;
        }

        return (tipoCuenta, numeroCuenta, tipoCuentaIdAffinity);
    }
}
