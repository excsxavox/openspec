namespace SaludSa.Ventas.Infraestructura.Servicios.Datos;

/// <summary>
/// Datos de ubicación para Affinity
/// </summary>
internal sealed record DatosUbicacionAffinity(int ProvinciaId, int CiudadId);

/// <summary>
/// Datos de contacto para Affinity
/// </summary>
internal sealed record DatosContactoAffinity(string Telefono, string TipoTelefonoAcronimo, string Email);

/// <summary>
/// Datos de método de pago para Affinity
/// </summary>
internal sealed record DatosMetodoPagoAffinity(int TipoCuentaId, string NumeroCuenta);

/// <summary>
/// Datos de vendedor y zona para Affinity
/// </summary>
internal sealed record DatosVendedorZonaAffinity(int VendedorId, int? ZonificacionId);
