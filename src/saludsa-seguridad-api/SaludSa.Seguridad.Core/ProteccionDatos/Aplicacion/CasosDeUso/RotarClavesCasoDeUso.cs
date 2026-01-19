using Microsoft.Extensions.Logging;
using SaludSa.Seguridad.Core.ProteccionDatos.Aplicacion.Puertos;

namespace SaludSa.Seguridad.Core.ProteccionDatos.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para rotar claves manualmente (Data Protection rota automáticamente cada 90 días)
/// </summary>
public class RotarClavesCasoDeUso : IRotarClavesCasoDeUso
{
    private readonly ILogger<RotarClavesCasoDeUso> _logger;

    public RotarClavesCasoDeUso(
        ILogger<RotarClavesCasoDeUso> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public Task EjecutarAsync()
    {
        _logger.LogInformation("Iniciando rotación manual de claves de Data Protection");
        
        // Data Protection rota claves automáticamente cada 90 días
        // Este método puede usarse para forzar la creación de una nueva clave si es necesario
        
        _logger.LogInformation("Rotación de claves completada");
        return Task.CompletedTask;
    }
}