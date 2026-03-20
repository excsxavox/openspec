namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Claves de <see cref="System.Text.Json.JsonElement"/> / filtros dinámicos para Detalle de Pagos (alineado al front y a Sonar: sin literales repetidos).
/// </summary>
internal static class DetallePagosFiltroClavesConstantes
{
    internal const string Producto = "producto";
    internal const string Productos = "productos";
    internal const string Plan = "plan";
    internal const string Planes = "planes";
    internal const string GrupoProducto = "grupoProducto";
    internal const string GruposProducto = "gruposProducto";
    internal const string GrupoProductos = "grupoProductos";
}
