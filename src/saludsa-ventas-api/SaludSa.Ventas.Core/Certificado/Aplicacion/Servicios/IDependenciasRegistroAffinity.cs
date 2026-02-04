using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Dependencias agrupadas para casos de uso de registro en Affinity
/// </summary>
public interface IDependenciasRegistroAffinity
{
    IIntervinienteRepositorio IntervinienteRepositorio { get; }
    IInmuebleRepositorio InmuebleRepositorio { get; }
    ICatalogosGrpcClient CatalogosGrpcClient { get; }
    IConversionCodigosAffinityServicio ConversionCodigosAffinityServicio { get; }
    IDependenciasServiciosPreparacionDatos ServiciosPreparacionDatos { get; }
    IConstruccionRequestServicio ConstruccionRequestServicio { get; }
    IObtencionDatosPlanServicio ObtencionDatosPlanServicio { get; }
    IServicioUsuarios ServicioUsuarios { get; }
    IObtencionMetodosPagoServicio ObtencionMetodosPagoServicio { get; }
    IObtencionDatosClienteServicio ObtencionDatosClienteServicio { get; }
    IClienteRepositorio ClienteRepositorio { get; }
    IObtencionEmailContactoServicio ObtencionEmailContactoServicio { get; }
    IObtencionVendedorAffinityServicio ObtencionVendedorAffinityServicio { get; }
    IRepositorioFactory RepositorioFactory { get; }
}

