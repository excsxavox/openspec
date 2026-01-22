namespace SaludSa.Requerimientos.Core.Dominio.Estados;

/// <summary>
/// Factory estático para crear instancias de estados de solicitud
/// </summary>
public static class EstadoSolicitudFactory
{
    private const string CodigoCatalogoProceso = "PROCESO";
    private const string CodigoCatalogoResuelto = "RESUELTO";

    /// <summary>
    /// Crea una instancia del estado basado en el enum proporcionado
    /// </summary>
    /// <param name="estado">Enum que representa el estado deseado</param>
    /// <returns>Instancia de ISolicitudState correspondiente al estado</returns>
    /// <exception cref="ArgumentException">Si el estado no es reconocido</exception>
    public static ISolicitudState Crear(EstadoSolicitudEnum estado)
    {
        return estado switch
        {
            EstadoSolicitudEnum.PROCESO => new EstadoProcesoState(),
            EstadoSolicitudEnum.RESUELTO => throw new NotImplementedException("EstadoResueltoState será implementado en otro hito"),
            _ => throw new ArgumentException($"Estado no reconocido: {estado}", nameof(estado))
        };
    }

    /// <summary>
    /// Crea una instancia del estado basado en el código del catálogo
    /// </summary>
    /// <param name="codigoCatalogo">Código del catálogo (ej: "PROCESO", "RESUELTO")</param>
    /// <returns>Instancia de ISolicitudState correspondiente al código</returns>
    /// <exception cref="ArgumentException">Si el código no es reconocido</exception>
    public static ISolicitudState CrearDesdeCodigo(string codigoCatalogo)
    {
        if (string.IsNullOrWhiteSpace(codigoCatalogo))
        {
            throw new ArgumentException("El código del catálogo no puede ser nulo o vacío", nameof(codigoCatalogo));
        }

        return codigoCatalogo.ToUpperInvariant() switch
        {
            CodigoCatalogoProceso => new EstadoProcesoState(),
            CodigoCatalogoResuelto => throw new NotImplementedException("EstadoResueltoState será implementado en otro hito"),
            _ => throw new ArgumentException($"Código de catálogo no reconocido: {codigoCatalogo}", nameof(codigoCatalogo))
        };
    }
}
