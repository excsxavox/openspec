namespace SaludSa.IncentivoFunction.Domain.Entidades;

/// <summary>
/// Parámetros de filtrado para la consulta de resumen de ventas.
/// </summary>
public class FiltroVentasResumen
{
    public Guid     IdCompania  { get; }
    public DateTime FechaInicio { get; }
    public DateTime FechaFin    { get; }

    /// <summary>
    /// Lista de identificadores de vendedores para filtrar (opcional). WHERE IdVendedor IN (IdsVendedores).
    /// </summary>
    public IReadOnlyList<Guid>? IdsVendedores { get; }

    /// <summary>
    /// Lista de identificadores de lugares para filtrar (opcional). WHERE IdLugar IN (IdsLugares).
    /// </summary>
    public IReadOnlyList<Guid>? IdsLugares { get; }

    /// <summary>
    /// Lista de parámetros de incentivo para filtrar (opcional).
    /// Cada elemento agrupa Valor, Parametro, TipoParametro y CalculoExtra.
    /// </summary>
    public IReadOnlyList<ParametroIncentivoFiltro> Parametros { get; }

    /// <summary>
    /// Código del perfil del usuario que consulta (ej. COMISIONA, GERENTE). Enviado por el API principal.
    /// </summary>
    public string? CodigoPerfil { get; }

    /// <summary>
    /// Lista de identificadores de gerentes para filtrar o agregar (opcional). Enviado por el API cuando el request incluye Gerentes.
    /// </summary>
    public IReadOnlyList<Guid>? IdsGerentes { get; }

    /// <summary>
    /// Por cada gerente, la lista de vendedores que comisionan bajo ese gerente. Construido por el API cuando Gerentes no es null ni vacío.
    /// Las resolvers de ResumenIncentivosInternacional y ResumenIncentivosHunter lo usan para agregar por gerente y vendedores.
    /// </summary>
    public IReadOnlyList<GerenteVendedoresFiltro>? GerentesVendedores { get; }

    /// <summary>
    /// Crea un filtro de ventas resumen.
    /// </summary>
    /// <param name="idCompania">Identificador de la compañía.</param>
    /// <param name="fechaInicio">Inicio del período (inclusive).</param>
    /// <param name="fechaFin">Fin del período (exclusive).</param>
    /// <param name="idsVendedores">Lista de vendedores para filtrar (opcional).</param>
    /// <param name="idsLugares">Lista de lugares para filtrar (opcional).</param>
    /// <param name="parametros">Parámetros de incentivo para filtrar (opcional).</param>
    /// <param name="codigoPerfil">Código de perfil (COMISIONA, GERENTE) enviado por el API (opcional).</param>
    /// <param name="idsGerentes">Lista de IDs de gerentes enviada por el API (opcional).</param>
    /// <param name="gerentesVendedores">Por cada gerente, lista de vendedores; construido por el API (opcional).</param>
    public FiltroVentasResumen(
        Guid     idCompania,
        DateTime fechaInicio,
        DateTime fechaFin,
        IEnumerable<Guid>? idsVendedores = null,
        IEnumerable<Guid>? idsLugares = null,
        IEnumerable<ParametroIncentivoFiltro>? parametros = null,
        string? codigoPerfil = null,
        IEnumerable<Guid>? idsGerentes = null,
        IEnumerable<GerenteVendedoresFiltro>? gerentesVendedores = null)
    {
        if (idCompania == Guid.Empty)
            throw new ArgumentException("IdCompania es requerido.", nameof(idCompania));
        if (fechaInicio >= fechaFin)
            throw new ArgumentException("FechaInicio debe ser anterior a FechaFin.");

        IdCompania   = idCompania;
        FechaInicio  = fechaInicio;
        FechaFin     = fechaFin;
        IdsVendedores = idsVendedores != null ? idsVendedores.Where(x => x != Guid.Empty).ToList().AsReadOnly() : null;
        IdsLugares   = idsLugares != null ? idsLugares.Where(x => x != Guid.Empty).ToList().AsReadOnly() : null;
        Parametros   = parametros != null
                       ? parametros.ToList().AsReadOnly()
                       : (IReadOnlyList<ParametroIncentivoFiltro>)Array.Empty<ParametroIncentivoFiltro>();
        CodigoPerfil = string.IsNullOrWhiteSpace(codigoPerfil) ? null : codigoPerfil.Trim();
        IdsGerentes  = idsGerentes != null ? idsGerentes.Where(x => x != Guid.Empty).ToList().AsReadOnly() : null;
        GerentesVendedores = gerentesVendedores != null ? gerentesVendedores.ToList().AsReadOnly() : null;
    }
}
