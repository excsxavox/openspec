using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

/// <summary>
/// Datos para construir request enriquecido desde venta
/// </summary>
public sealed record DatosRequestEnriquecidoDesdeVenta(
    GenerarCertificadoDesdeVentaRequest Request,
    Venta Venta,
    int? IdEmpresa,
    long IdTipoCliente,
    DatosCliente DatosTitular,
    DatosCliente? DatosContratante,
    Interviniente? IntervinienteFacturacion,
    long IdTipoPago,
    string? TipoCuenta,
    string? NumeroCuenta,
    string? NombrePlan,
    string? NumeroPoliza,
    string? NumeroCertificado,
    Guid? IdGeneradoPorUsuario,
    // Datos adicionales del asegurado (titular para personas, representante legal para bienes)
    string? AseguradoNombresCompletos = null,
    string? AseguradoEmail = null,
    string? AseguradoTelefono = null,
    string? AseguradoCiudad = null,
    string? AseguradoIdentificacion = null,
    // Datos adicionales del solicitante (contratante)
    string? SolicitanteDireccion = null,
    string? SolicitanteEmail = null,
    /// <summary>Dirección asegurada del inmueble (desde Ventas.Inmuebles). Aplica solo para planes de bienes.</summary>
    string? DireccionAsegurada = null,
    /// <summary>Los 7 campos del inmueble por separado (para plantillas con variable por campo, incl. Número de casa y Numeración).</summary>
    string? DireccionCallePrincipal = null,
    string? DireccionCalleSecundaria = null,
    string? DireccionSector = null,
    string? DireccionNombreConjunto = null,
    string? DireccionNumeroManzana = null,
    string? DireccionNumeroCasa = null,
    string? DireccionNumeracion = null,
    // Propiedades de cobertura del plan (is_content_covered e is_structure_covered del catálogo)
    bool? IsContentCovered = null,
    bool? IsStructureCovered = null,
    string? HtmlCoberturas = null,
    // Datos de agencia/asesor/inmueble
    string? CiudadAgencia = null,
    string? NombreAsesor = null,
    string? TipoEstructura = null,
    // Datos adicionales resueltos desde catálogos
    string? Genero = null,
    string? Provincia = null,
    DateTime? FechaFinVigencia = null);
