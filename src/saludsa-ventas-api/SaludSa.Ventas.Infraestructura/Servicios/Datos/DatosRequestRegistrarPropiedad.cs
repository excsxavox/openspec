using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Infraestructura.Servicios.Datos;

/// <summary>
/// Datos para construir request de registrar propiedad
/// </summary>
internal sealed record DatosRequestRegistrarPropiedad(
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
    DatosFacturacionAffinity? DatosFacturacion = null,
    string? NumeroCuenta = null);

/// <summary>
/// Datos de facturación convertidos a IDs de Affinity
/// </summary>
internal sealed record DatosFacturacionAffinity(
    string CodigoIdentificacion,
    string Identificacion,
    string Nombre,
    string Apellido,
    int CiudadIdAffinity,
    string Direccion,
    string Email,
    int? ProvinciaTelefonoIdAffinity,
    string Telefono);
