using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.IncentivoFunction.Domain.Puertos;

namespace SaludSa.IncentivoFunction.Infrastructure.Adaptadores;

/// <summary>
/// Adaptador de salida que consulta ventas en SQL Server (EF Core): implementa los puertos de resumen, Hunter,
/// Internacional y conteo por zonificación. La lógica está repartida en archivos parciales por responsabilidad.
/// </summary>
public partial class VentasConsultaAdaptador : IVentasConsultaPort
{
    private readonly IServicioKeyVault _servicioKeyVault;
    private readonly string _nombreSecreto;
    private readonly ILoggerPort _loggerPort;

    /// <summary>
    /// Inicializa el adaptador de consulta de ventas.
    /// </summary>
    /// <param name="servicioKeyVault">Servicio para obtener la cadena de conexión.</param>
    /// <param name="nombreSecreto">Nombre del secreto de conexión en Key Vault.</param>
    /// <param name="loggerPort">Logger de infraestructura.</param>
    public VentasConsultaAdaptador(
        IServicioKeyVault servicioKeyVault,
        string nombreSecreto,
        ILoggerPort loggerPort)
    {
        _servicioKeyVault = servicioKeyVault ?? throw new ArgumentNullException(nameof(servicioKeyVault));
        _nombreSecreto = nombreSecreto ?? throw new ArgumentNullException(nameof(nombreSecreto));
        _loggerPort = loggerPort ?? throw new ArgumentNullException(nameof(loggerPort));
    }
}
