namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Elemento de validación para el motor de reglas (meta, ganancia, nivel).
/// </summary>
public class ValidacionReglaItemDto
{
    /// <summary>Valor de meta</summary>
    public decimal Meta { get; set; }

    /// <summary>Valor de ganancia asociada</summary>
    public decimal Ganancia { get; set; }

    /// <summary>Descripción del nivel (ej. Nivel 0)</summary>
    public string Nivel { get; set; } = string.Empty;
}
