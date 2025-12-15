namespace Reportes.Dominio.Entidades;

/// <summary>
/// Interfaz base para representar un reporte exportable
/// </summary>
public interface IReporte
{
    /// <summary>
    /// Título del reporte
    /// </summary>
    string Titulo { get; }

    /// <summary>
    /// Logo del reporte en bytes (opcional)
    /// </summary>
    byte[]? Logo { get; }

    /// <summary>
    /// Obtiene los datos del reporte
    /// </summary>
    object GetData();
}


