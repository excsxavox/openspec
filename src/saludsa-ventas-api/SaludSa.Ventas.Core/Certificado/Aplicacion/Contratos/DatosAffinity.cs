namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

/// <summary>
/// Datos de ubicación convertidos a IDs de Affinity
/// </summary>
public sealed record DatosUbicacionAffinity(int ProvinciaId, int CiudadId);

/// <summary>
/// Datos de contacto para Affinity
/// </summary>
public sealed record DatosContactoAffinity(string Telefono, string TipoTelefonoAcronimo, string Email);

/// <summary>
/// Datos de método de pago convertidos a IDs de Affinity
/// </summary>
public sealed record DatosMetodoPagoAffinity(int TipoCuentaId, string NumeroCuenta);

/// <summary>
/// Datos de vendedor y zona para Affinity
/// </summary>
public sealed record DatosVendedorZonaAffinity(int VendedorId, int? ZonificacionId);

/// <summary>
/// Datos de facturación convertidos a IDs de Affinity
/// </summary>
public sealed record DatosFacturacionAffinity(
    string CodigoIdentificacion,
    string Identificacion,
    string Nombre,
    string Apellido,
    int CiudadIdAffinity,
    string Direccion,
    string Email,
    int? ProvinciaTelefonoIdAffinity,
    string Telefono);
