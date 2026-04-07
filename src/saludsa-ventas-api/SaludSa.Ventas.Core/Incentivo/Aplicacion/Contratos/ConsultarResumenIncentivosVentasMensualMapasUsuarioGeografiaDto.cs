namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Mapas de usuario, lugar y zona resueltos para armar las filas del resumen, más las filas agregadas ordenadas.
/// </summary>
public class ConsultarResumenIncentivosVentasMensualMapasUsuarioGeografiaDto
{
    /// <summary>Información de usuarios por id.</summary>
    public Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)> InfoUsuarios { get; set; } =
        new();

    /// <summary>Mapeo lugar → zona.</summary>
    public Dictionary<Guid, Guid> MapaLugarZona { get; set; } = new();

    /// <summary>Zonas con nombre y ruta jerárquica.</summary>
    public Dictionary<Guid, (string? Nombre, string? RutaJerarquia)> ZonasConRuta { get; set; } = new();

    /// <summary>Nombre por id de zona.</summary>
    public Dictionary<Guid, string> NombresZonaPorId { get; set; } = new();

    /// <summary>Nombre por id de lugar.</summary>
    public Dictionary<Guid, string> NombresLugar { get; set; } = new();

    /// <summary>Filas agregadas ordenadas por usuario.</summary>
    public List<ResumenIncentivosVentasMensualFilaAgregadaDto> FilasOrdenadas { get; set; } = new();
}
