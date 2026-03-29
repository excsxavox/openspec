namespace Reportes.Aplicacion.Contratos;

/// <summary>
/// Columnas fijas de identificación de persona en el Excel de detalle internacional.
/// </summary>
/// <param name="Identificacion">Identificación de la persona.</param>
/// <param name="Nombre">Nombre completo.</param>
/// <param name="Cargo">Cargo o perfil.</param>
/// <param name="CodigoAgente">Código de agente u otro identificador operativo.</param>
/// <param name="Ubicacion">Ubicación o agencias.</param>
public readonly record struct DatosPersonaFilaDetalleIncentivosInternacional(
    string Identificacion,
    string Nombre,
    string Cargo,
    string CodigoAgente,
    string Ubicacion);
