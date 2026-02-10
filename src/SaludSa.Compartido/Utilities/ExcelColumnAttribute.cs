namespace SaludSa.Compartido.Utilities;

/// <summary>
/// Atributo para definir metadatos de columnas en exportación a Excel.
/// Permite especificar el nombre del header, orden, visibilidad y formato de las columnas.
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public sealed class ExcelColumnAttribute : Attribute
{
    /// <summary>
    /// Nombre personalizado para el header de la columna en Excel.
    /// Si no se especifica, se usa la conversión automática del nombre de la propiedad.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// Orden de la columna en el Excel (1-based).
    /// Las columnas se ordenan de menor a mayor.
    /// Si no se especifica, se mantiene el orden de las propiedades en el DTO.
    /// </summary>
    public int Order { get; set; }

    /// <summary>
    /// Indica si la columna debe ocultarse en la exportación.
    /// Por defecto es false (la columna se muestra).
    /// </summary>
    public bool Hidden { get; set; }

    /// <summary>
    /// Formato personalizado para la columna (ej: "#,##0.00" para decimales, "dd/MM/yyyy" para fechas).
    /// Si no se especifica, se aplica el formato automático según el tipo de dato.
    /// </summary>
    public string? Format { get; set; }

    /// <summary>
    /// Inicializa una nueva instancia del atributo ExcelColumn.
    /// </summary>
    public ExcelColumnAttribute()
    {
    }

    /// <summary>
    /// Inicializa una nueva instancia del atributo ExcelColumn con nombre y orden.
    /// </summary>
    /// <param name="name">Nombre del header de la columna</param>
    /// <param name="order">Orden de la columna (1-based)</param>
    public ExcelColumnAttribute(string name, int order)
    {
        Name = name;
        Order = order;
    }
}
