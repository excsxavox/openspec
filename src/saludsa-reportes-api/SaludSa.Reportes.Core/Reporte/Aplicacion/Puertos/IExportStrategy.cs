using Reportes.Aplicacion.Contratos;
using Reportes.Dominio.Entidades;

namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Estrategia de exportación (patrón Strategy)
/// Permite agregar nuevos formatos de exportación sin modificar el código existente
/// </summary>
public interface IExportStrategy
{
    /// <summary>
    /// Tipo de exportación que maneja esta estrategia
    /// </summary>
    ExportType Tipo { get; }

    /// <summary>
    /// Exporta el reporte al formato correspondiente
    /// </summary>
    /// <param name="reporte">Reporte a exportar</param>
    /// <param name="builder">Builder para construir el documento</param>
    /// <returns>Archivo en bytes</returns>
    byte[] Exportar(IReporte reporte, IReporteBuilder builder);
}


