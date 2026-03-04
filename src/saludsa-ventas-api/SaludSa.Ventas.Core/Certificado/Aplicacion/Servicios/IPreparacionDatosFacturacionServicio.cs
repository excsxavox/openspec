using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio para preparar datos de facturación
/// </summary>
public interface IPreparacionDatosFacturacionServicio
{
    /// <summary>
    /// Prepara los datos de facturación convirtiendo códigos a IDs de Affinity.
    /// Teléfono: celular → casa → oficina (telefonoTrabajo si se proporciona).
    /// </summary>
    /// <param name="telefonoTrabajo">Opcional. Cliente.TelefonoTrabajo del facturador para usar si no hay celular ni casa.</param>
    Task<DatosFacturacionAffinity?> PrepararDatosFacturacionAsync(
        Interviniente intervinienteFacturacion,
        string? telefonoTrabajo = null,
        CancellationToken cancellationToken = default);
}
