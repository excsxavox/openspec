using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio para preparar datos de facturación
/// </summary>
public interface IPreparacionDatosFacturacionServicio
{
    /// <summary>
    /// Prepara los datos de facturación convirtiendo códigos a IDs de Affinity
    /// </summary>
    Task<DatosFacturacionAffinity?> PrepararDatosFacturacionAsync(
        Interviniente intervinienteFacturacion,
        CancellationToken cancellationToken = default);
}
