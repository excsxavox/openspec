namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Fila del resumen de incentivos por puntos imputada a un mes calendario y vendedor (o gerente).
/// </summary>
public class IncentivosPuntosResumenMesFilaDto
{
    /// <summary>Año del mes imputado.</summary>
    public int Anio { get; set; }

    /// <summary>Mes (1–12).</summary>
    public int Mes { get; set; }

    /// <summary>Etiqueta para UI (p. ej. ENE - 2026).</summary>
    public string EtiquetaMes { get; set; } = string.Empty;

    /// <summary>Vendedor o identificador de fila en informe gerente.</summary>
    public Guid IdVendedor { get; set; }

    /// <summary>Suma de puntos ganados imputados al mes.</summary>
    public decimal TotalPuntosGanados { get; set; }

    /// <summary>Suma de puntos por digitalización imputados al mes.</summary>
    public decimal TotalPuntosDigitalizados { get; set; }

    /// <summary>Solo informe gerente: tamaño del equipo.</summary>
    public int NumeroVendedores { get; set; }

    /// <summary>Comisión mensual calculada por el motor de reglas según META y puntos del vendedor (0 si no aplica).</summary>
    public decimal Comision { get; set; }
}
