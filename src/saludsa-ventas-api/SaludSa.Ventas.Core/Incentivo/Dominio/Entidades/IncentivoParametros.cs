using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;

/// <summary>
/// Datos para crear o actualizar un parámetro de incentivo (agrupa los 10 campos para cumplir S107).
/// </summary>
/// <param name="IdIncentivo">Identificador del incentivo</param>
/// <param name="Tipo">Tipo REGLA | API</param>
/// <param name="VigenciaDesde">Fecha de inicio de vigencia</param>
/// <param name="Descripcion">Descripción opcional</param>
/// <param name="Valor">Valor (meta/nivel o puntos)</param>
/// <param name="Parametro">Nombre del parámetro o ID producto</param>
/// <param name="TipoParametro">Tipo del parámetro (int, string)</param>
/// <param name="CalculoExtra">JSON opcional</param>
/// <param name="VigenciaHasta">Fecha fin de vigencia (null = vigente)</param>
/// <param name="RelacionId">FK opcional a otra fila IncentivoParametros</param>
public record DatosIncentivoParametros(
    Guid IdIncentivo,
    string Tipo,
    DateOnly VigenciaDesde,
    string? Descripcion = null,
    string? Valor = null,
    string? Parametro = null,
    string? TipoParametro = null,
    string? CalculoExtra = null,
    DateOnly? VigenciaHasta = null,
    Guid? RelacionId = null);

/// <summary>
/// Entidad que representa los parámetros de un incentivo del esquema Incentivo.IncentivoParametros
/// </summary>
public class IncentivoParametros : EntidadAuditable
{
    /// <summary>Identificador único del parámetro</summary>
    public Guid     IdIncentivoParametros { get; private set; }
    /// <summary>Identificador del incentivo</summary>
    public Guid     IdIncentivo           { get; private set; }
    /// <summary>Descripción (ej. Nivel 0, Familia Protegida)</summary>
    public string? Descripcion            { get; private set; }
    /// <summary>Tipo: REGLA | API</summary>
    public string   Tipo                  { get; private set; } = string.Empty;
    /// <summary>Valor (meta/nivel o puntos por producto)</summary>
    public string? Valor                  { get; private set; }
    /// <summary>Nombre del parámetro de regla o ID de producto</summary>
    public string? Parametro               { get; private set; }
    /// <summary>Tipo del parámetro (int, string)</summary>
    public string? TipoParametro          { get; private set; }
    /// <summary>JSON opcional para cálculo extra</summary>
    public string? CalculoExtra           { get; private set; }
    /// <summary>Fecha de inicio de vigencia</summary>
    public DateOnly VigenciaDesde         { get; private set; }
    /// <summary>Fecha fin de vigencia (NULL = vigente)</summary>
    public DateOnly? VigenciaHasta         { get; private set; }
    /// <summary>NULL o FK a otra fila IncentivoParametros</summary>
    public Guid?    RelacionId            { get; private set; }

    // Constructor privado para Entity Framework
    private IncentivoParametros() { }

    /// <summary>
    /// Constructor para crear nuevos parámetros de incentivo
    /// </summary>
    /// <param name="datos">Datos del parámetro (idIncentivo, tipo, vigencia, descripción, valor, etc.)</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la creación</param>
    public IncentivoParametros(DatosIncentivoParametros datos, string usuarioAuditoria)
    {
        ArgumentNullException.ThrowIfNull(datos);
        if (datos.IdIncentivo == Guid.Empty)
            throw new ArgumentException("El IdIncentivo no puede ser un Guid vacío", nameof(datos));
        ArgumentException.ThrowIfNullOrWhiteSpace(datos.Tipo);
        if (datos.VigenciaHasta.HasValue && datos.VigenciaHasta.Value < datos.VigenciaDesde)
            throw new ArgumentException("La VigenciaHasta no puede ser anterior a la VigenciaDesde", nameof(datos));

        IdIncentivoParametros = Guid.NewGuid();
        IdIncentivo           = datos.IdIncentivo;
        Tipo                  = datos.Tipo.Trim();
        Valor                 = datos.Valor;
        VigenciaDesde         = datos.VigenciaDesde;
        Descripcion           = datos.Descripcion?.Trim();
        Parametro             = datos.Parametro;
        TipoParametro         = datos.TipoParametro;
        CalculoExtra          = datos.CalculoExtra;
        VigenciaHasta         = datos.VigenciaHasta;
        RelacionId            = datos.RelacionId;

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza los parámetros del incentivo
    /// </summary>
    /// <param name="datos">Datos actualizados del parámetro</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la modificación</param>
    public void Actualizar(DatosIncentivoParametros datos, string usuarioAuditoria)
    {
        ArgumentNullException.ThrowIfNull(datos);
        if (datos.IdIncentivo == Guid.Empty)
            throw new ArgumentException("El IdIncentivo no puede ser un Guid vacío", nameof(datos));
        ArgumentException.ThrowIfNullOrWhiteSpace(datos.Tipo);
        if (datos.VigenciaHasta.HasValue && datos.VigenciaHasta.Value < datos.VigenciaDesde)
            throw new ArgumentException("La VigenciaHasta no puede ser anterior a la VigenciaDesde", nameof(datos));

        IdIncentivo   = datos.IdIncentivo;
        Tipo          = datos.Tipo.Trim();
        Valor         = datos.Valor;
        VigenciaDesde = datos.VigenciaDesde;
        Descripcion   = datos.Descripcion?.Trim();
        Parametro     = datos.Parametro;
        TipoParametro = datos.TipoParametro;
        CalculoExtra  = datos.CalculoExtra;
        VigenciaHasta = datos.VigenciaHasta;
        RelacionId    = datos.RelacionId;

        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Realiza soft delete de los parámetros del incentivo
    /// </summary>
    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }
}
