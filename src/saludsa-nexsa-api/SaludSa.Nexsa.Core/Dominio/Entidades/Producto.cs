using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Nexsa.Core.Dominio.Entidades;

/// <summary>
/// Entidad de dominio que representa un producto.
/// </summary>
public class Producto : EntidadAuditable
{
    /// <summary>
    /// Identificador único del producto.
    /// </summary>
    public Guid IdProducto { get; private set; }

    /// <summary>
    /// Nombre del producto.
    /// </summary>
    public string Nombre { get; private set; } = string.Empty;

    /// <summary>
    /// Código único del producto.
    /// </summary>
    public string Codigo { get; private set; } = string.Empty;

    /// <summary>
    /// Descripción opcional del producto.
    /// </summary>
    public string? Descripcion { get; private set; }

    /// <summary>
    /// Precio unitario del producto.
    /// </summary>
    public decimal Precio { get; private set; }

    /// <summary>
    /// Constructor para EF Core.
    /// </summary>
    private Producto() { }

    /// <summary>
    /// Crea una nueva instancia de producto.
    /// </summary>
    /// <param name="nombre">Nombre del producto</param>
    /// <param name="codigo">Código del producto</param>
    /// <param name="precio">Precio unitario</param>
    /// <param name="descripcion">Descripción opcional</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la creación</param>
    public static Producto Crear(
        string nombre,
        string codigo,
        decimal precio,
        string? descripcion,
        string usuarioAuditoria)
    {
        var producto = new Producto
        {
            IdProducto = Guid.NewGuid(),
            Nombre = nombre ?? string.Empty,
            Codigo = codigo ?? string.Empty,
            Descripcion = descripcion,
            Precio = precio
        };
        producto.MarcarCreacion(usuarioAuditoria);
        return producto;
    }

    /// <summary>
    /// Actualiza los datos del producto.
    /// </summary>
    public void Actualizar(string nombre, string codigo, decimal precio, string? descripcion, string usuarioAuditoria)
    {
        Nombre = nombre ?? string.Empty;
        Codigo = codigo ?? string.Empty;
        Precio = precio;
        Descripcion = descripcion;
        MarcarModificacion(usuarioAuditoria);
    }
}
