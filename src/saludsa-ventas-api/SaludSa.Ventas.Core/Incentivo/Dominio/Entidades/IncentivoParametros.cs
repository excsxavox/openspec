using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;

/// <summary>
/// Datos para crear o actualizar un parámetro de incentivo.
/// </summary>
/// <param name="Tipo">Tipo REGLA | API</param>
/// <param name="VigenciaDesde">Fecha de inicio de vigencia</param>
/// <param name="Descripcion">Descripción opcional</param>
/// <param name="Valor">Valor (meta/nivel o puntos)</param>
/// <param name="Parametro">Nombre del parámetro o ID producto</param>
/// <param name="TipoParametro">Tipo del parámetro (int, string)</param>
/// <param name="CalculoExtra">JSON opcional</param>
/// <param name="VigenciaHasta">Fecha fin de vigencia (null = vigente)</param>
/// <param name="RelacionId">Referencia opaca opcional (p. ej. id de plan legacy como texto)</param>
/// <param name="ValorMinimo">Valor mínimo opcional (p. ej. porcentaje o rango)</param>
/// <param name="ValorMaximo">Valor máximo opcional</param>
/// <param name="CodigoPerfil">Códigos de perfil admitidos (p. ej. separados por comas)</param>
/// <param name="IdPerfil">Identificador de perfil Nexsa opcional</param>
/// <param name="IdCompania">Identificador de compañía Nexsa opcional</param>
public record DatosIncentivoParametros(
    string Tipo,
    DateOnly VigenciaDesde,
    string? Descripcion = null,
    string? Valor = null,
    string? Parametro = null,
    string? TipoParametro = null,
    string? CalculoExtra = null,
    DateOnly? VigenciaHasta = null,
    string? RelacionId = null,
    string? ValorMinimo = null,
    string? ValorMaximo = null,
    string? CodigoPerfil = null,
    Guid? IdPerfil = null,
    Guid? IdCompania = null);

/// <summary>
/// Entidad que representa los parámetros de incentivo del esquema Incentivos.IncentivoParametros.
/// </summary>
public class IncentivoParametros : EntidadAuditable
{
    /// <summary>Identificador único del parámetro</summary>
    public Guid IdIncentivoParametros { get; private set; }

    /// <summary>Descripción (ej. Nivel 0, Familia Protegida)</summary>
    public string? Descripcion { get; private set; }

    /// <summary>Tipo: REGLA | API</summary>
    public string Tipo { get; private set; } = string.Empty;

    /// <summary>Valor (meta/nivel o puntos por producto)</summary>
    public string? Valor { get; private set; }

    /// <summary>Nombre del parámetro de regla o ID de producto</summary>
    public string? Parametro { get; private set; }

    /// <summary>Tipo del parámetro (int, string)</summary>
    public string? TipoParametro { get; private set; }

    /// <summary>JSON opcional para cálculo extra</summary>
    public string? CalculoExtra { get; private set; }

    /// <summary>Fecha de inicio de vigencia</summary>
    public DateOnly VigenciaDesde { get; private set; }

    /// <summary>Fecha fin de vigencia (NULL = vigente)</summary>
    public DateOnly? VigenciaHasta { get; private set; }

    /// <summary>Referencia opaca opcional (texto; p. ej. id de plan legacy)</summary>
    public string? RelacionId { get; private set; }

    /// <summary>Valor mínimo opcional (p. ej. rango o porcentaje)</summary>
    public string? ValorMinimo { get; private set; }

    /// <summary>Valor máximo opcional</summary>
    public string? ValorMaximo { get; private set; }

    /// <summary>Códigos de perfil (p. ej. varios separados por comas)</summary>
    public string? CodigoPerfil { get; private set; }

    /// <summary>Identificador de perfil Nexsa opcional</summary>
    public Guid? IdPerfil { get; private set; }

    /// <summary>Identificador de compañía Nexsa opcional</summary>
    public Guid? IdCompania { get; private set; }

    /// <summary>
    /// Constructor para Entity Framework
    /// </summary>
    private IncentivoParametros()
    {
    }

    /// <summary>
    /// Constructor para crear nuevos parámetros de incentivo
    /// </summary>
    /// <param name="datos">Datos del parámetro (tipo, vigencia, descripción, valor, etc.)</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la creación</param>
    public IncentivoParametros(DatosIncentivoParametros datos, string usuarioAuditoria)
    {
        ArgumentNullException.ThrowIfNull(datos);
        ArgumentException.ThrowIfNullOrWhiteSpace(datos.Tipo);
        if (datos.VigenciaHasta.HasValue && datos.VigenciaHasta.Value < datos.VigenciaDesde)
        {
            throw new ArgumentException("La VigenciaHasta no puede ser anterior a la VigenciaDesde", nameof(datos));
        }

        IdIncentivoParametros = Guid.NewGuid();
        AplicarDatos(datos);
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
        ArgumentException.ThrowIfNullOrWhiteSpace(datos.Tipo);
        if (datos.VigenciaHasta.HasValue && datos.VigenciaHasta.Value < datos.VigenciaDesde)
        {
            throw new ArgumentException("La VigenciaHasta no puede ser anterior a la VigenciaDesde", nameof(datos));
        }

        AplicarDatos(datos);
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Realiza soft delete de los parámetros del incentivo
    /// </summary>
    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    private void AplicarDatos(DatosIncentivoParametros datos)
    {
        Tipo           = datos.Tipo.Trim();
        Valor          = datos.Valor;
        VigenciaDesde  = datos.VigenciaDesde;
        Descripcion    = datos.Descripcion?.Trim();
        Parametro      = datos.Parametro;
        TipoParametro  = datos.TipoParametro;
        CalculoExtra   = datos.CalculoExtra;
        VigenciaHasta  = datos.VigenciaHasta;
        RelacionId     = datos.RelacionId?.Trim();
        ValorMinimo    = datos.ValorMinimo?.Trim();
        ValorMaximo    = datos.ValorMaximo?.Trim();
        CodigoPerfil   = datos.CodigoPerfil?.Trim();
        IdPerfil       = datos.IdPerfil;
        IdCompania     = datos.IdCompania;
    }
}
