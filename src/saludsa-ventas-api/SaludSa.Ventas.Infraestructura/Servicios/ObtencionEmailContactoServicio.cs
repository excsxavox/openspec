using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.Constantes;
using ClavesLoggingInfra = SaludSa.Ventas.Infraestructura.Constantes.ClavesLogging;
using ClavesLoggingCore = SaludSa.Ventas.Core.Certificado.Dominio.Constantes.ClavesLogging;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio para obtener email desde contactos de un cliente
/// </summary>
public class ObtencionEmailContactoServicio : IObtencionEmailContactoServicio
{
    private readonly IContactoRepositorio _contactoRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public ObtencionEmailContactoServicio(
        IContactoRepositorio contactoRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _contactoRepositorio = contactoRepositorio ?? throw new ArgumentNullException(nameof(contactoRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<string?> ObtenerEmailDesdeContactosAsync(
        Guid idCliente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var filtros = new ConsultarContactosFiltros();
            var contactos = await _contactoRepositorio.ConsultarTodosAsync(
                idCliente,
                filtros,
                cancellationToken);

            // Buscar el primer contacto activo con email válido
            return contactos
                .FirstOrDefault(c => c.Activo && !string.IsNullOrWhiteSpace(c.Correo))?.Correo;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener email desde Contactos",
                ex,
                new Dictionary<string, string> { { ClavesLoggingCore.IdClientes, idCliente.ToString() } });
            return null;
        }
    }
}
