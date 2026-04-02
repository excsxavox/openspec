namespace SaludSa.IncentivoFunction.Domain.Entidades;

/// <summary>
/// Representa un gerente y la lista de vendedores que comisionan bajo ese gerente (mismo lugar + COMISIONA).
/// Usado solo en la capa de infraestructura para armar agregación por gerente a partir de <c>ZonificacionVenta</c>.
/// </summary>
public class GerenteVendedoresFiltro
{
    /// <summary>
    /// Identificador del gerente.
    /// </summary>
    public Guid IdGerente { get; }

    /// <summary>
    /// Lista de identificadores de vendedores bajo ese gerente.
    /// </summary>
    public IReadOnlyList<Guid> Vendedores { get; }

    /// <summary>
    /// Crea un elemento gerente-vendedores para el filtro.
    /// </summary>
    /// <param name="idGerente">Identificador del gerente.</param>
    /// <param name="vendedores">Lista de IDs de vendedores (puede ser null o vacía).</param>
    public GerenteVendedoresFiltro(Guid idGerente, IEnumerable<Guid>? vendedores = null)
    {
        IdGerente = idGerente;
        Vendedores = vendedores != null
            ? vendedores.Where(x => x != Guid.Empty).ToList().AsReadOnly()
            : (IReadOnlyList<Guid>)Array.Empty<Guid>();
    }
}
