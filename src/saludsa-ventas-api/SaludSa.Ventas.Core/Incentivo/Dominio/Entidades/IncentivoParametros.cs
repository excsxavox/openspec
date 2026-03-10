using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;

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
    /// <param name="idIncentivo">Identificador del incentivo</param>
    /// <param name="tipo">Tipo REGLA | API</param>
    /// <param name="vigenciaDesde">Fecha de inicio de vigencia</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la creación</param>
    /// <param name="descripcion">Descripción opcional</param>
    /// <param name="valor">Valor (meta/nivel o puntos)</param>
    /// <param name="parametro">Nombre del parámetro o ID producto</param>
    /// <param name="tipoParametro">Tipo del parámetro (int, string)</param>
    /// <param name="calculoExtra">JSON opcional</param>
    /// <param name="vigenciaHasta">Fecha fin de vigencia (null = vigente)</param>
    /// <param name="relacionId">FK opcional a otra fila IncentivoParametros</param>
    public IncentivoParametros(
        Guid     idIncentivo,
        string   tipo,
        DateOnly vigenciaDesde,
        string   usuarioAuditoria,
        string?  descripcion    = null,
        string?  valor          = null,
        string?  parametro      = null,
        string?  tipoParametro  = null,
        string?  calculoExtra   = null,
        DateOnly? vigenciaHasta = null,
        Guid?    relacionId     = null)
    {
        if (idIncentivo == Guid.Empty)
            throw new ArgumentException("El IdIncentivo no puede ser un Guid vacío", nameof(idIncentivo));
        ArgumentException.ThrowIfNullOrWhiteSpace(tipo);
        if (vigenciaHasta.HasValue && vigenciaHasta.Value < vigenciaDesde)
            throw new ArgumentException("La VigenciaHasta no puede ser anterior a la VigenciaDesde", nameof(vigenciaHasta));

        IdIncentivoParametros = Guid.NewGuid();
        IdIncentivo           = idIncentivo;
        Tipo                  = tipo.Trim();
        Valor                 = valor;
        VigenciaDesde         = vigenciaDesde;
        Descripcion           = descripcion?.Trim();
        Parametro             = parametro;
        TipoParametro         = tipoParametro;
        CalculoExtra          = calculoExtra;
        VigenciaHasta         = vigenciaHasta;
        RelacionId            = relacionId;

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza los parámetros del incentivo
    /// </summary>
    public void Actualizar(
        Guid     idIncentivo,
        string   tipo,
        DateOnly vigenciaDesde,
        string   usuarioAuditoria,
        string?  descripcion    = null,
        string?  valor          = null,
        string?  parametro      = null,
        string?  tipoParametro  = null,
        string?  calculoExtra   = null,
        DateOnly? vigenciaHasta = null,
        Guid?    relacionId     = null)
    {
        if (idIncentivo == Guid.Empty)
            throw new ArgumentException("El IdIncentivo no puede ser un Guid vacío", nameof(idIncentivo));
        ArgumentException.ThrowIfNullOrWhiteSpace(tipo);
        if (vigenciaHasta.HasValue && vigenciaHasta.Value < vigenciaDesde)
            throw new ArgumentException("La VigenciaHasta no puede ser anterior a la VigenciaDesde", nameof(vigenciaHasta));

        IdIncentivo   = idIncentivo;
        Tipo          = tipo.Trim();
        Valor         = valor;
        VigenciaDesde = vigenciaDesde;
        Descripcion   = descripcion?.Trim();
        Parametro     = parametro;
        TipoParametro = tipoParametro;
        CalculoExtra   = calculoExtra;
        VigenciaHasta = vigenciaHasta;
        RelacionId    = relacionId;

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
