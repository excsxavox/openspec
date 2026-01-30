using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;
using ClavesLoggingInfra = SaludSa.Ventas.Infraestructura.Constantes.ClavesLogging;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio para preparar datos de contacto
/// </summary>
public class PreparacionDatosContactoServicio : IPreparacionDatosContactoServicio
{
    private readonly DependenciasRepositoriosVenta _repositorios;
    private readonly ILoggerPort _loggerEventGrid;

    public PreparacionDatosContactoServicio(
        DependenciasRepositoriosVenta repositorios,
        ILoggerPort loggerEventGrid)
    {
        _repositorios = repositorios ?? throw new ArgumentNullException(nameof(repositorios));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<(string telefono, string tipoTelefonoAcronimo, string email)> PrepararDatosContactoAsync(
        Interviniente intervinienteTitular,
        Interviniente? intervinienteFacturacion,
        Guid idClienteTipoTitular,
        CancellationToken cancellationToken = default)
    {
        var (telefono, tipoTelefonoAcronimo, _) = ObtenerDatosTelefono(intervinienteTitular);
        
        var email = intervinienteTitular.CorreoElectronico ?? intervinienteFacturacion?.CorreoElectronico;
        if (string.IsNullOrWhiteSpace(email))
        {
            email = await ObtenerEmailDesdeContactosAsync(idClienteTipoTitular, cancellationToken);
        }
        
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new InvalidOperationException($"No se puede registrar: el correo electrónico es requerido para el cliente {idClienteTipoTitular}");
        }
        
        return (telefono, tipoTelefonoAcronimo, email);
    }

    private static (string Telefono, string TipoTelefonoAcronimo, int TipoTelefonoId) ObtenerDatosTelefono(
        Interviniente? interviniente)
    {
        if (interviniente == null)
        {
            throw new InvalidOperationException("No se puede obtener teléfono: el interviniente es null");
        }

        // Priorizar celular sobre teléfono fijo
        if (!string.IsNullOrWhiteSpace(interviniente.Celular))
        {
            return (interviniente.Celular.Trim(), ValoresAdicionales.Cel, 1);
        }

        if (!string.IsNullOrWhiteSpace(interviniente.Telefono))
        {
            return (interviniente.Telefono.Trim(), ValoresAdicionales.Tel, 2);
        }

        throw new InvalidOperationException("No se puede obtener teléfono: el interviniente no tiene celular ni teléfono");
    }

    private async Task<string?> ObtenerEmailDesdeContactosAsync(
        Guid idClienteTipoTitular,
        CancellationToken cancellationToken)
    {
        try
        {
            var filtros = new ConsultarContactosFiltros();
            var contactos = await _repositorios.ContactoRepositorio.ConsultarTodosAsync(
                idClienteTipoTitular,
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
                new Dictionary<string, string> { { ClavesLoggingInfra.IdClientes, idClienteTipoTitular.ToString() } });
            return null;
        }
    }
}
