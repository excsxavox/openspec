using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Servicios;

/// <summary>
/// Agrupa los servicios de infraestructura de catálogos para reducir el número de parámetros en el constructor del controlador
/// Esta clase sigue el patrón de agrupación de dependencias para cumplir con la regla S107 (máximo 7 parámetros)
/// </summary>
public class CatalogoServiciosInfraestructuraAgrupados
{
    public IDeterminadorErrorServicio DeterminadorError { get; }
    public IProveedorIdTrace ProveedorIdTrace { get; }
    public IProveedorParametrosQuery ProveedorParametrosQuery { get; }

    public CatalogoServiciosInfraestructuraAgrupados(
        IDeterminadorErrorServicio determinadorError,
        IProveedorIdTrace proveedorIdTrace,
        IProveedorParametrosQuery proveedorParametrosQuery)
    {
        DeterminadorError = determinadorError ?? throw new ArgumentNullException(nameof(determinadorError));
        ProveedorIdTrace = proveedorIdTrace ?? throw new ArgumentNullException(nameof(proveedorIdTrace));
        ProveedorParametrosQuery = proveedorParametrosQuery ?? throw new ArgumentNullException(nameof(proveedorParametrosQuery));
    }
}
