using Microsoft.Extensions.DependencyInjection;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Factory para crear estrategias de exportación (patrón Factory)
/// </summary>
public class ExportStrategyFactory
{
    private readonly IServiceProvider _serviceProvider;

    public ExportStrategyFactory(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
    }

    /// <summary>
    /// Crea una estrategia de exportación según el tipo especificado
    /// </summary>
    /// <param name="tipo">Tipo de exportación</param>
    /// <returns>Estrategia de exportación</returns>
    /// <exception cref="NotSupportedException">Si el tipo de exportación no está soportado</exception>
    public IExportStrategy Create(ExportType tipo)
    {
        return tipo switch
        {
            ExportType.Excel => _serviceProvider.GetRequiredService<IExportStrategy>(),
            _ => throw new NotSupportedException($"El tipo de exportación '{tipo}' no está soportado")
        };
    }
}

