using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

/// <summary>
/// Dependencias agrupadas para <see cref="RegistroAffinityCasoDeUso"/>.
/// 
/// Se configura mediante inicialización de propiedades en la inyección de dependencias
/// para evitar constructores con demasiados parámetros (regla Sonar S107) y mantener
/// la intención de contenedor de dependencias fuertemente tipado.
/// </summary>
public class DependenciasRegistroAffinity
{
    public IIntervinienteRepositorio IntervinienteRepositorio { get; init; } = default!;
    public IInmuebleRepositorio InmuebleRepositorio { get; init; } = default!;
    public ICatalogosGrpcClient CatalogosGrpcClient { get; init; } = default!;
    public IConversionCodigosAffinityServicio ConversionCodigosAffinityServicio { get; init; } = default!;
    public DependenciasServiciosPreparacionDatos ServiciosPreparacionDatos { get; init; } = default!;
    public IConstruccionRequestServicio ConstruccionRequestServicio { get; init; } = default!;
    public IObtencionDatosPlanServicio ObtencionDatosPlanServicio { get; init; } = default!;
    public IServicioUsuarios ServicioUsuarios { get; init; } = default!;
    public IObtencionMetodosPagoServicio ObtencionMetodosPagoServicio { get; init; } = default!;
    public IObtencionDatosClienteServicio ObtencionDatosClienteServicio { get; init; } = default!;
    public IClienteRepositorio ClienteRepositorio { get; init; } = default!;
    public IDbContextFactory<VentasDbContext> DbContextFactory { get; init; } = default!;
    public IObtencionEmailContactoServicio ObtencionEmailContactoServicio { get; init; } = default!;
    public IObtencionVendedorAffinityServicio ObtencionVendedorAffinityServicio { get; init; } = default!;
}

