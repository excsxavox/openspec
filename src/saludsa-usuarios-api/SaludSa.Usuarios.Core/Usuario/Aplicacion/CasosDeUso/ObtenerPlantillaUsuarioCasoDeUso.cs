using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener la plantilla Excel de carga masiva de usuarios
/// </summary>
public class ObtenerPlantillaUsuarioCasoDeUso : IObtenerPlantillaUsuarioCasoDeUso
{
    private readonly IProveedorDatosPlantillaUsuario _proveedorDatosPlantillaUsuario;
    private readonly IGeneradorPlantillaUsuario _generadorPlantillaUsuario;
    private readonly ILoggerPort _loggerEventGrid;

    // Constantes para literales repetidos (S1192)
    private const string ClaveAccion = "Accion";
    private const string ClaveIdCompania = "IdCompania";

    /// <summary>
    /// Constructor del caso de uso para obtener plantilla de usuarios
    /// </summary>
    /// <param name="proveedorDatosPlantillaUsuario">Proveedor de datos para la plantilla</param>
    /// <param name="generadorPlantillaUsuario">Generador de plantilla Excel</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public ObtenerPlantillaUsuarioCasoDeUso(
        IProveedorDatosPlantillaUsuario proveedorDatosPlantillaUsuario,
        IGeneradorPlantillaUsuario generadorPlantillaUsuario,
        ILoggerPort loggerEventGrid)
    {
        _proveedorDatosPlantillaUsuario = proveedorDatosPlantillaUsuario
            ?? throw new ArgumentNullException(nameof(proveedorDatosPlantillaUsuario));
        _generadorPlantillaUsuario = generadorPlantillaUsuario
            ?? throw new ArgumentNullException(nameof(generadorPlantillaUsuario));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Genera la plantilla Excel de usuarios usando datos dinámicos
    /// </summary>
    /// <param name="idCompania">ID de la compañía para filtrar datos</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Array de bytes con el contenido del archivo Excel</returns>
    public async Task<byte[]> EjecutarAsync(Guid idCompania, CancellationToken cancellationToken = default)
    {
        try
        {
            var datosPlantilla = await _proveedorDatosPlantillaUsuario
                .ObtenerDatosAsync(idCompania, cancellationToken);

            return _generadorPlantillaUsuario.Generar(datosPlantilla);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al generar plantilla Excel dinámica para compañía", ex, new Dictionary<string, string>
            {
                { ClaveAccion, "GenerarPlantillaExcel" },
                { ClaveIdCompania, idCompania.ToString() }
            });
            throw new InvalidOperationException("Error al generar plantilla Excel dinámica para compañía", ex);
        }
    }
}
