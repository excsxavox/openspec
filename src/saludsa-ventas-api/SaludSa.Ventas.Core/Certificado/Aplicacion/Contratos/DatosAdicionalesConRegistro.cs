namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

/// <summary>
/// Representa los datos adicionales calculados durante el enriquecimiento de un certificado con registro en Affinity.
/// </summary>
internal sealed record DatosAdicionalesConRegistro(
    DatosCliente? DatosContratante,
    string? AseguradoNombresCompletos,
    string? AseguradoEmail,
    string? AseguradoTelefono,
    string? AseguradoCiudad,
    string? AseguradoIdentificacion,
    string? SolicitanteDireccion,
    string? SolicitanteEmail);

