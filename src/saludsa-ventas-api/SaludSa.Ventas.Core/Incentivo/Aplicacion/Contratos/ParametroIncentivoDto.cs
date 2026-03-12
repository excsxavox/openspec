namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// DTO que representa un parámetro de incentivo (meta/ganancia o parámetro de regla) con vigencia.
/// </summary>
public class ParametroIncentivoDto
{
    /// <summary>Identificador único del parámetro</summary>
    public Guid Id { get; set; }

    /// <summary>Descripción (ej. Nivel 0, Nivel 1)</summary>
    public string Descripcion { get; set; } = string.Empty;

    /// <summary>Tipo: REGLA o API (para validaciones se usa REGLA con Parametro META/GANANCIA)</summary>
    public string Tipo { get; set; } = string.Empty;

    /// <summary>Valor como texto (meta, ganancia o valor de parámetro)</summary>
    public string Valor { get; set; } = string.Empty;

    /// <summary>Nombre del parámetro de regla o identificador (ej. META, GANANCIA)</summary>
    public string? Parametro { get; set; }

    /// <summary>Tipo del parámetro (int, string)</summary>
    public string? TipoParametro { get; set; }

    /// <summary>JSON opcional para cálculo extra</summary>
    public string? CalculoExtra { get; set; }

    /// <summary>Identificador de la fila relacionada (GANANCIA apunta a META)</summary>
    public Guid? RelacionId { get; set; }
}
