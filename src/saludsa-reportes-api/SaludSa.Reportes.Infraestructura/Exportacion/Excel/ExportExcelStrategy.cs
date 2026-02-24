using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.Puertos;
using Reportes.Dominio.Entidades;

namespace Reportes.Infraestructura.Exportacion.Excel;

/// <summary>
/// Estrategia de exportación para formato Excel
/// </summary>
public class ExportExcelStrategy : IExportStrategy
{

    public ExportType Tipo => ExportType.Excel;

    public ExportExcelStrategy()
    {
        
    }

    public byte[] Exportar(IReporte reporte, IReporteBuilder builder)
    {
        // El builder ya está configurado, solo necesitamos retornar el resultado
        // La lógica de construcción se hace en ExportService
        return builder.Build();
    }
}


