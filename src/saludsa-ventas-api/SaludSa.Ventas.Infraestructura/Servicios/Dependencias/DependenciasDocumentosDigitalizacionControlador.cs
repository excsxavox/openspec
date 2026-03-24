using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;

namespace SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

/// <summary>
/// Casos de uso de documentos y estructura Blob usados por <c>DigitalizacionControlador</c>.
/// Agrupa dependencias para cumplir la regla S107 (máximo 7 parámetros en constructor).
/// </summary>
public class DependenciasDocumentosDigitalizacionControlador
{
    /// <summary>
    /// Caso de uso para consultar documentos por venta.
    /// </summary>
    public ConsultarDocumentosCasoDeUso ConsultarDocumentosCasoDeUso { get; }

    /// <summary>
    /// Caso de uso para crear documento.
    /// </summary>
    public CrearDocumentoCasoDeUso CrearDocumentoCasoDeUso { get; }

    /// <summary>
    /// Caso de uso para eliminar documento.
    /// </summary>
    public EliminarDocumentoCasoDeUso EliminarDocumentoCasoDeUso { get; }

    /// <summary>
    /// Puerto para obtener el PDF de un documento por id.
    /// </summary>
    public IObtenerPdfDocumentoPorIdDocumentoCasoDeUso ObtenerPdfDocumentoPorIdDocumentoCasoDeUso { get; }

    /// <summary>
    /// Caso de uso para crear la estructura virtual de carpetas en Blob.
    /// </summary>
    public ICrearEstructuraCarpetasBlobDigitalizacionCasoDeUso CrearEstructuraCarpetasBlobDigitalizacionCasoDeUso { get; }

    /// <summary>
    /// Inicializa las dependencias de documentos del controlador de digitalización.
    /// </summary>
    /// <param name="consultarDocumentosCasoDeUso">Consulta de documentos.</param>
    /// <param name="crearDocumentoCasoDeUso">Creación de documento.</param>
    /// <param name="eliminarDocumentoCasoDeUso">Eliminación de documento.</param>
    /// <param name="obtenerPdfDocumentoPorIdDocumentoCasoDeUso">Descarga de PDF.</param>
    /// <param name="crearEstructuraCarpetasBlobDigitalizacionCasoDeUso">Estructura Blob digitalización.</param>
    public DependenciasDocumentosDigitalizacionControlador(
        ConsultarDocumentosCasoDeUso consultarDocumentosCasoDeUso,
        CrearDocumentoCasoDeUso crearDocumentoCasoDeUso,
        EliminarDocumentoCasoDeUso eliminarDocumentoCasoDeUso,
        IObtenerPdfDocumentoPorIdDocumentoCasoDeUso obtenerPdfDocumentoPorIdDocumentoCasoDeUso,
        ICrearEstructuraCarpetasBlobDigitalizacionCasoDeUso crearEstructuraCarpetasBlobDigitalizacionCasoDeUso)
    {
        ConsultarDocumentosCasoDeUso = consultarDocumentosCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarDocumentosCasoDeUso));
        CrearDocumentoCasoDeUso = crearDocumentoCasoDeUso
            ?? throw new ArgumentNullException(nameof(crearDocumentoCasoDeUso));
        EliminarDocumentoCasoDeUso = eliminarDocumentoCasoDeUso
            ?? throw new ArgumentNullException(nameof(eliminarDocumentoCasoDeUso));
        ObtenerPdfDocumentoPorIdDocumentoCasoDeUso = obtenerPdfDocumentoPorIdDocumentoCasoDeUso
            ?? throw new ArgumentNullException(nameof(obtenerPdfDocumentoPorIdDocumentoCasoDeUso));
        CrearEstructuraCarpetasBlobDigitalizacionCasoDeUso = crearEstructuraCarpetasBlobDigitalizacionCasoDeUso
            ?? throw new ArgumentNullException(nameof(crearEstructuraCarpetasBlobDigitalizacionCasoDeUso));
    }
}
