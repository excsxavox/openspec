using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Interfaz base para obtener datos adicionales según el tipo de plan
/// </summary>
public interface IObtenerDatosAdicionalesCasoDeUso
{
    /// <summary>
    /// Obtiene los datos adicionales necesarios para el certificado
    /// </summary>
    Task<DatosAdicionalesCertificado> ObtenerDatosAdicionalesAsync(
        Venta venta,
        DatosCliente datosTitular,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Caso de uso de obtención de datos adicionales para planes de bienes.
/// </summary>
public interface IObtenerDatosAdicionalesBienesCasoDeUso : IObtenerDatosAdicionalesCasoDeUso
{
}

/// <summary>
/// Caso de uso de obtención de datos adicionales para planes de persona con contratante != titular.
/// </summary>
public interface IObtenerDatosAdicionalesPersonaContratanteDiferenteCasoDeUso : IObtenerDatosAdicionalesCasoDeUso
{
}

/// <summary>
/// Caso de uso de obtención de datos adicionales para planes de persona con contratante == titular.
/// </summary>
public interface IObtenerDatosAdicionalesPersonaContratanteIgualCasoDeUso : IObtenerDatosAdicionalesCasoDeUso
{
}

/// <summary>
/// Datos adicionales necesarios para el certificado
/// </summary>
public record DatosAdicionalesCertificado(
    DatosCliente? DatosContratante,
    string? AseguradoNombresCompletos,
    string? AseguradoEmail,
    string? AseguradoTelefono,
    string? AseguradoCiudad,
    string? AseguradoIdentificacion,
    string? SolicitanteDireccion,
    string? SolicitanteEmail);
