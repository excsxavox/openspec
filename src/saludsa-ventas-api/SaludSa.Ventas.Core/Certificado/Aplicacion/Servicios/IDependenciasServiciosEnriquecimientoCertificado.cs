namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Agrupa los servicios de obtención de datos especializados para el enriquecimiento de certificados.
/// Reduce el número de parámetros del constructor del caso de uso (S107).
/// </summary>
public interface IDependenciasServiciosEnriquecimientoCertificado
{
    /// <summary>
    /// Servicio para obtener datos de agencia, asesor e inmueble
    /// </summary>
    IObtencionDatosAgenciaAsesorServicio ObtencionDatosAgenciaAsesor { get; }

    /// <summary>
    /// Servicio para resolver datos de catálogos (tipo contacto, ciudades)
    /// </summary>
    IObtencionDatosCatalogoCertificadoServicio ObtencionDatosCatalogo { get; }

    /// <summary>
    /// Servicio para obtener datos de intervinientes
    /// </summary>
    IObtencionDatosIntervinientesServicio ObtencionDatosIntervinientes { get; }
}
