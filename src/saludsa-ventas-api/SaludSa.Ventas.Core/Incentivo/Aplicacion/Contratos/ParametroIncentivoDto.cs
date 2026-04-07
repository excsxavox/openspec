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

    /// <summary>Referencia opaca opcional (p. ej. id de plan legacy como texto)</summary>
    public string? RelacionId { get; set; }

    /// <summary>Valor mínimo opcional (p. ej. rango o porcentaje)</summary>
    public string? ValorMinimo { get; set; }

    /// <summary>Valor máximo opcional</summary>
    public string? ValorMaximo { get; set; }

    /// <summary>Códigos de perfil admitidos (p. ej. separados por comas)</summary>
    public string? CodigoPerfil { get; set; }

    /// <summary>Identificador de perfil Nexsa opcional</summary>
    public Guid? IdPerfil { get; set; }

    /// <summary>Identificador de compañía Nexsa opcional</summary>
    public Guid? IdCompania { get; set; }

    /// <summary>Inicio de vigencia del parámetro en BD (opcional si el origen no la expone).</summary>
    public DateOnly? VigenciaDesde { get; set; }

    /// <summary>Fin de vigencia en BD; null = vigencia abierta.</summary>
    public DateOnly? VigenciaHasta { get; set; }
}
