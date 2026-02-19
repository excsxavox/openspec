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
        CancellationToken cancellationToken = default)
    {
        // Logging detallado del método de pago recibido
        string metodoPagoInfo;
        if (metodoPagoActivo != null)
        {
            var informacionMetodoPago = metodoPagoActivo.InformacionMetodoPago != null && metodoPagoActivo.InformacionMetodoPago.Length > 200 
                ? string.Concat(metodoPagoActivo.InformacionMetodoPago.AsSpan(0, 200), "...") 
                : metodoPagoActivo.InformacionMetodoPago ?? "null";
            metodoPagoInfo = $"IdMetodosPago: {metodoPagoActivo.IdMetodosPago}, Activo: {metodoPagoActivo.Activo}, InformacionMetodoPago: {informacionMetodoPago}";
        }
        else
        {
            metodoPagoInfo = "null";
        }
        
        (long _, string? tipoCuenta, string? numeroCuenta, int? idAffinityDelJson) = await _obtencionMetodosPagoServicio.ExtraerDatosMetodoPagoAsync(metodoPagoActivo, cancellationToken);
        
        // Logging de los datos extraídos
        var datosExtraidos = $"TipoCuenta: {tipoCuenta ?? "null"}, NumeroCuenta: {(string.IsNullOrWhiteSpace(numeroCuenta) ? "null/vacío" : numeroCuenta)}, IdAffinity: {idAffinityDelJson?.ToString() ?? "null"}";
        
        if (string.IsNullOrWhiteSpace(numeroCuenta))
        {
            var mensajeError = $"No se puede registrar: el número de cuenta es requerido. MétodoPago: {metodoPagoInfo}, DatosExtraidos: {datosExtraidos}";
            throw new InvalidOperationException(mensajeError);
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
