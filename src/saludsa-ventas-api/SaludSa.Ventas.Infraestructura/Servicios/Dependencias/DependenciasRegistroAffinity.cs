using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

/// <summary>
/// Dependencias agrupadas para RegistroAffinityCasoDeUso para reducir parámetros del constructor
/// </summary>
public class DependenciasRegistroAffinity
{
    public IIntervinienteRepositorio IntervinienteRepositorio { get; }
    public IInmuebleRepositorio InmuebleRepositorio { get; }
    public ICatalogosGrpcClient CatalogosGrpcClient { get; }
    public IConversionCodigosAffinityServicio ConversionCodigosAffinityServicio { get; }
    public DependenciasServiciosPreparacionDatos ServiciosPreparacionDatos { get; }
    public IConstruccionRequestServicio ConstruccionRequestServicio { get; }
    public IObtencionDatosPlanServicio ObtencionDatosPlanServicio { get; }
    public IServicioUsuarios ServicioUsuarios { get; }
    public IObtencionMetodosPagoServicio ObtencionMetodosPagoServicio { get; }
    public IObtencionDatosClienteServicio ObtencionDatosClienteServicio { get; }
    public IClienteRepositorio ClienteRepositorio { get; }
    public IDbContextFactory<VentasDbContext> DbContextFactory { get; }
    public IObtencionEmailContactoServicio ObtencionEmailContactoServicio { get; }
    public IObtencionVendedorAffinityServicio ObtencionVendedorAffinityServicio { get; }

    // NOSONAR S107: Contenedor de DI con muchas dependencias; agrupar alteraría el patrón de inyección
    public DependenciasRegistroAffinity(
        IIntervinienteRepositorio intervinienteRepositorio,
        IInmuebleRepositorio inmuebleRepositorio,
        ICatalogosGrpcClient catalogosGrpcClient,
        IConversionCodigosAffinityServicio conversionCodigosAffinityServicio,
        DependenciasServiciosPreparacionDatos serviciosPreparacionDatos,
        IConstruccionRequestServicio construccionRequestServicio,
        IObtencionDatosPlanServicio obtencionDatosPlanServicio,
        IServicioUsuarios servicioUsuarios,
        IObtencionMetodosPagoServicio obtencionMetodosPagoServicio,
        IObtencionDatosClienteServicio obtencionDatosClienteServicio,
        IClienteRepositorio clienteRepositorio,
        IDbContextFactory<VentasDbContext> dbContextFactory,
        IObtencionEmailContactoServicio obtencionEmailContactoServicio,
        IObtencionVendedorAffinityServicio obtencionVendedorAffinityServicio)
    {
        IntervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        InmuebleRepositorio = inmuebleRepositorio ?? throw new ArgumentNullException(nameof(inmuebleRepositorio));
        CatalogosGrpcClient = catalogosGrpcClient ?? throw new ArgumentNullException(nameof(catalogosGrpcClient));
        ConversionCodigosAffinityServicio = conversionCodigosAffinityServicio ?? throw new ArgumentNullException(nameof(conversionCodigosAffinityServicio));
        ServiciosPreparacionDatos = serviciosPreparacionDatos ?? throw new ArgumentNullException(nameof(serviciosPreparacionDatos));
        ConstruccionRequestServicio = construccionRequestServicio ?? throw new ArgumentNullException(nameof(construccionRequestServicio));
        ObtencionDatosPlanServicio = obtencionDatosPlanServicio ?? throw new ArgumentNullException(nameof(obtencionDatosPlanServicio));
        ServicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        ObtencionMetodosPagoServicio = obtencionMetodosPagoServicio ?? throw new ArgumentNullException(nameof(obtencionMetodosPagoServicio));
        ObtencionDatosClienteServicio = obtencionDatosClienteServicio ?? throw new ArgumentNullException(nameof(obtencionDatosClienteServicio));
        ClienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        DbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        ObtencionEmailContactoServicio = obtencionEmailContactoServicio ?? throw new ArgumentNullException(nameof(obtencionEmailContactoServicio));
        ObtencionVendedorAffinityServicio = obtencionVendedorAffinityServicio ?? throw new ArgumentNullException(nameof(obtencionVendedorAffinityServicio));
    }
}
