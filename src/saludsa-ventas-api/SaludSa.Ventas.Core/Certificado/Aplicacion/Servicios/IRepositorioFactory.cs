using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Factory para crear instancias de repositorios para paralelización
/// </summary>
public interface IRepositorioFactory
{
    Task<IIntervinienteRepositorio> CrearIntervinienteRepositorioAsync(CancellationToken cancellationToken = default);
    Task<IClienteRepositorio> CrearClienteRepositorioAsync(CancellationToken cancellationToken = default);
}
