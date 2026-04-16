namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Mapas de usuario y jerarquía de lugares (Usuarios) para armar las filas del resumen, más las filas agregadas ordenadas.
/// </summary>
public class ConsultarResumenIncentivosVentasMensualMapasUsuarioGeografiaDto
{
    /// <summary>Información de usuarios por id.</summary>
    public Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)> InfoUsuarios { get; set; } =
        new();

    /// <summary>
    /// Por cada id de lugar presente en ventas del periodo: nombre del lugar e id del padre (jerarquía recursiva <c>Lugar</c>).
    /// </summary>
    public Dictionary<Guid, (string NombreLugar, Guid? IdLugarPadre)> DetalleLugarVentaPorId { get; set; } = new();

    /// <summary>Nombre por id de lugar (lugares de venta y padres necesarios para ciudad).</summary>
    public Dictionary<Guid, string> NombresLugarPorId { get; set; } = new();

    /// <summary>Filas agregadas ordenadas por usuario.</summary>
    public List<ResumenIncentivosVentasMensualFilaAgregadaDto> FilasOrdenadas { get; set; } = new();
}
