using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;

namespace SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

/// <summary>
/// Casos de uso y puertos de consulta usados por <c>DigitalizacionControlador</c> (búsqueda de ventas, nombre de archivo, contrato Affinity).
/// Agrupa dependencias para cumplir la regla S107 (máximo 7 parámetros en constructor).
/// </summary>
public class DependenciasConsultaDigitalizacionControlador
{
    /// <summary>
    /// Caso de uso de consulta de ventas para digitalización.
    /// </summary>
    public IConsultarDigitalizacionCasoDeUso ConsultarDigitalizacionCasoDeUso { get; }

    /// <summary>
    /// Puerto para obtener el nombre de archivo de digitalización por id de venta.
    /// </summary>
    public IObtenerNombreArchivoPorIdVentaCasoDeUso ObtenerNombreArchivoPorIdVentaCasoDeUso { get; }

    /// <summary>
    /// Puerto para obtener IdContratoAffinity por id de venta.
    /// </summary>
    public IObtenerIdContratoAffinityPorIdVentaCasoDeUso ObtenerIdContratoAffinityPorIdVentaCasoDeUso { get; }

    /// <summary>
    /// Inicializa las dependencias de consulta del controlador de digitalización.
    /// </summary>
    /// <param name="consultarDigitalizacionCasoDeUso">Caso de uso de consulta de digitalización.</param>
    /// <param name="obtenerNombreArchivoPorIdVentaCasoDeUso">Puerto nombre de archivo por venta.</param>
    /// <param name="obtenerIdContratoAffinityPorIdVentaCasoDeUso">Puerto contrato Affinity por venta.</param>
    public DependenciasConsultaDigitalizacionControlador(
        IConsultarDigitalizacionCasoDeUso consultarDigitalizacionCasoDeUso,
        IObtenerNombreArchivoPorIdVentaCasoDeUso obtenerNombreArchivoPorIdVentaCasoDeUso,
        IObtenerIdContratoAffinityPorIdVentaCasoDeUso obtenerIdContratoAffinityPorIdVentaCasoDeUso)
    {
        ConsultarDigitalizacionCasoDeUso = consultarDigitalizacionCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarDigitalizacionCasoDeUso));
        ObtenerNombreArchivoPorIdVentaCasoDeUso = obtenerNombreArchivoPorIdVentaCasoDeUso
            ?? throw new ArgumentNullException(nameof(obtenerNombreArchivoPorIdVentaCasoDeUso));
        ObtenerIdContratoAffinityPorIdVentaCasoDeUso = obtenerIdContratoAffinityPorIdVentaCasoDeUso
            ?? throw new ArgumentNullException(nameof(obtenerIdContratoAffinityPorIdVentaCasoDeUso));
    }
}
