using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

/// <summary>
/// Implementación que agrupa los servicios de obtención de datos especializados para el enriquecimiento de certificados
/// </summary>
public class DependenciasServiciosEnriquecimientoCertificado : IDependenciasServiciosEnriquecimientoCertificado
{
    /// <inheritdoc />
    public IObtencionDatosAgenciaAsesorServicio ObtencionDatosAgenciaAsesor { get; }

    /// <inheritdoc />
    public IObtencionDatosCatalogoCertificadoServicio ObtencionDatosCatalogo { get; }

    /// <inheritdoc />
    public IObtencionDatosIntervinientesServicio ObtencionDatosIntervinientes { get; }

    /// <summary>
    /// Inicializa la agrupación de servicios de enriquecimiento de certificados
    /// </summary>
    /// <param name="obtencionDatosAgenciaAsesor">Servicio para obtener datos de agencia, asesor e inmueble</param>
    /// <param name="obtencionDatosCatalogo">Servicio para resolver datos de catálogos</param>
    /// <param name="obtencionDatosIntervinientes">Servicio para obtener datos de intervinientes</param>
    public DependenciasServiciosEnriquecimientoCertificado(
        IObtencionDatosAgenciaAsesorServicio obtencionDatosAgenciaAsesor,
        IObtencionDatosCatalogoCertificadoServicio obtencionDatosCatalogo,
        IObtencionDatosIntervinientesServicio obtencionDatosIntervinientes)
    {
        ObtencionDatosAgenciaAsesor = obtencionDatosAgenciaAsesor ?? throw new ArgumentNullException(nameof(obtencionDatosAgenciaAsesor));
        ObtencionDatosCatalogo = obtencionDatosCatalogo ?? throw new ArgumentNullException(nameof(obtencionDatosCatalogo));
        ObtencionDatosIntervinientes = obtencionDatosIntervinientes ?? throw new ArgumentNullException(nameof(obtencionDatosIntervinientes));
    }
}
