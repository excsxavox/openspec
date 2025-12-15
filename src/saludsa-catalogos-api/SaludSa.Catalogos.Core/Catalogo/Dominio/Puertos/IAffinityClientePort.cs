using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Puertos;

/// <summary>
/// Puerto para cliente HTTP de Affinity
/// </summary>
public interface IAffinityClientePort
{
    Task<string> AutenticarAsync(CancellationToken cancellationToken = default);
    Task<List<Provincia>> ObtenerProvinciasAsync(CancellationToken cancellationToken = default);
    Task<List<Ciudad>> ObtenerCiudadesAsync(long provinciaId, CancellationToken cancellationToken = default);
    Task<List<Genero>> ObtenerGenerosAsync(CancellationToken cancellationToken = default);
    Task<List<TipoIdentificacion>> ObtenerTiposIdentificacionAsync(CancellationToken cancellationToken = default);
    Task<List<EstructuraPyme>> ObtenerEstructurasPymeAsync(CancellationToken cancellationToken = default);
    Task<List<PartePyme>> ObtenerPartesPymeAsync(CancellationToken cancellationToken = default);
    Task<List<MaterialPyme>> ObtenerMaterialesPymeAsync(CancellationToken cancellationToken = default);
    Task<List<AceptacionPyme>> ObtenerAceptacionesPymeAsync(CancellationToken cancellationToken = default);
    Task<List<TipoCuenta>> ObtenerTiposCuentaAsync(CancellationToken cancellationToken = default);
    Task<List<PeriodicidadPago>> ObtenerPeriodicidadesPagoAsync(CancellationToken cancellationToken = default);
    Task<List<PlanProducto>> ObtenerPlanesProductoAsync(long sponsorId, CancellationToken cancellationToken = default);
    Task<List<Zona>> ObtenerZonificacionAsync(long empresaId, CancellationToken cancellationToken = default);
    Task<List<Empresa>> ObtenerEmpresasAsync(CancellationToken cancellationToken = default);
}


