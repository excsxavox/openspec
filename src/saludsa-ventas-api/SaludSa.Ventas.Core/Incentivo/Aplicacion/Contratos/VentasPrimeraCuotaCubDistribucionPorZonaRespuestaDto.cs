namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Distribución en respuesta HTTP: cantidad de filas CUB por zona en el periodo (después del filtro por zona si aplica).
/// </summary>
public class VentasPrimeraCuotaCubDistribucionPorZonaRespuestaDto
{
    /// <summary>Identificador de zona en el servicio de Usuarios.</summary>
    public Guid IdZona { get; set; }

    /// <summary>Nombre o ruta jerárquica mostrable.</summary>
    public string? NombreZona { get; set; }

    /// <summary>Cantidad de filas ventas + CUB en esa zona.</summary>
    public int Cantidad { get; set; }
}
