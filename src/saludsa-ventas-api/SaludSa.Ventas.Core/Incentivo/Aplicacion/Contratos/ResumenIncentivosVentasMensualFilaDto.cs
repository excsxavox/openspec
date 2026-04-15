namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Fila de respuesta del resumen mensual por ventas (lista paginada).
/// </summary>
public class ResumenIncentivosVentasMensualFilaDto
{
    /// <summary>Identificador del usuario (vendedor o gerente).</summary>
    public Guid IdUsuario { get; set; }

    /// <summary>Número de identificación del usuario.</summary>
    public string? Identificacion { get; set; }

    /// <summary>Nombre completo del usuario.</summary>
    public string? Nombre { get; set; }

    /// <summary>Etiqueta de perfil (servicio Perfil) cuando hay id de perfil en zonificación.</summary>
    public string? Perfil { get; set; }

    /// <summary>Ciudades concatenadas (jerarquía lugar).</summary>
    public string Ciudad { get; set; } = string.Empty;

    /// <summary>Departamentos concatenados.</summary>
    public string Departamento { get; set; } = string.Empty;

    /// <summary>Indicador de presupuesto; null si no aplica.</summary>
    public bool? ConPresupuesto { get; set; }

    /// <summary>Miembros del equipo en informe gerente; 0 si no aplica.</summary>
    public int NumeroVendedores { get; set; }

    /// <summary>Total de ventas en el mes.</summary>
    public int TotalVentas { get; set; }

    /// <summary>Ventas plan titular solo.</summary>
    public int VentasTitularSolo { get; set; }

    /// <summary>Ventas plan titular + familia.</summary>
    public int VentasTitularFamilia { get; set; }

    /// <summary>Comisión (motor de reglas); fase inicial en cero.</summary>
    public decimal TotalComision { get; set; }
}
