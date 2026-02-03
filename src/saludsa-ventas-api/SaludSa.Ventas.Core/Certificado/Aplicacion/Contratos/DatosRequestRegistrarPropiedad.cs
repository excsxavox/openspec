using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

/// <summary>
/// Datos para construir request de registrar propiedad
/// </summary>
public sealed record DatosRequestRegistrarPropiedad(
    DatosCliente DatosTitular,
    Venta Venta,
    int ProvinciaIdAffinity,
    int CiudadIdAffinity,
    int VendedorIdAffinity,
    int TipoCuentaIdAffinity,
    bool TieneCoberturaContenido,
    bool TieneCoberturaEstructura,
    int? EstructuraIdValor,
    string? NombreNegocioValor,
    string Direccion,
    string Email,
    string Telefono,
    int TipoTelefonoId,
    Inmueble Inmueble,
    string CodigoIdentificacion,
    int DetailPlanIdAffinity,
    DatosFacturacionAffinity? DatosFacturacion = null,
    string? NumeroCuenta = null);
