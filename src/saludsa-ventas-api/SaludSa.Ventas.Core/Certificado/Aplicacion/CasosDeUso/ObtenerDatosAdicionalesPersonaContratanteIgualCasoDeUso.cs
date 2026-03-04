using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener datos adicionales cuando el plan es de persona y contratante == titular
/// </summary>
public class ObtenerDatosAdicionalesPersonaContratanteIgualCasoDeUso : IObtenerDatosAdicionalesPersonaContratanteIgualCasoDeUso
{
    private readonly IDependenciasRepositoriosCertificado _repositorios;
    private readonly IDependenciasAdicionalesEnriquecerCertificado _dependenciasAdicionales;
    private readonly ILoggerPort _loggerEventGrid;

    public ObtenerDatosAdicionalesPersonaContratanteIgualCasoDeUso(
        IDependenciasRepositoriosCertificado repositorios,
        IDependenciasAdicionalesEnriquecerCertificado dependenciasAdicionales,
        ILoggerPort loggerEventGrid)
    {
        _repositorios = repositorios ?? throw new ArgumentNullException(nameof(repositorios));
        _dependenciasAdicionales = dependenciasAdicionales ?? throw new ArgumentNullException(nameof(dependenciasAdicionales));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<DatosAdicionalesCertificado> ObtenerDatosAdicionalesAsync(
        Venta venta,
        DatosCliente datosTitular,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var datosContactoTitular = await ObtenerDatosContactoIntervinientePorClienteAsync(
                venta.IdClienteTipoTitular, cancellationToken);
            
            var (solicitanteDireccion, solicitanteEmail) = await ObtenerDatosIntervinientePorClienteAsync(
                venta.IdClienteTipoTitular, cancellationToken);
            
            return new DatosAdicionalesCertificado(
                null,
                datosTitular.NombresCompletos,
                datosContactoTitular.Email,
                datosContactoTitular.Telefono,
                datosContactoTitular.Ciudad,
                null,
                solicitanteDireccion,
                solicitanteEmail);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener datos de contacto cuando contratante == titular",
                ex);
            
            return new DatosAdicionalesCertificado(
                null,
                datosTitular.NombresCompletos,
                null,
                null,
                null,
                null,
                null,
                null);
        }
    }

    /// <summary>
    /// Obtiene dirección y email del interviniente de un cliente específico
    /// </summary>
    private async Task<(string? direccion, string? email)> ObtenerDatosIntervinientePorClienteAsync(
        Guid idCliente, CancellationToken cancellationToken)
    {
        try
        {
            var cliente = await _dependenciasAdicionales.ClienteRepositorio.ObtenerPorIdAsync(idCliente, cancellationToken);
            
            if (cliente == null || cliente.IdIntervinientes == Guid.Empty)
            {
                return (null, null);
            }

            var interviniente = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(cliente.IdIntervinientes, cancellationToken);
            
            if (interviniente == null)
            {
                return (null, null);
            }

            return (interviniente.Direccion, interviniente.CorreoElectronico);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener datos de interviniente por cliente",
                ex);
            return (null, null);
        }
    }

    /// <summary>
    /// Obtiene datos de contacto (Email, Telefono, Ciudad) del interviniente de un cliente específico
    /// </summary>
    private async Task<(string? Email, string? Telefono, string? Ciudad)> ObtenerDatosContactoIntervinientePorClienteAsync(
        Guid idCliente, CancellationToken cancellationToken)
    {
        try
        {
            var cliente = await _dependenciasAdicionales.ClienteRepositorio.ObtenerPorIdAsync(idCliente, cancellationToken);
            
            if (cliente == null || cliente.IdIntervinientes == Guid.Empty)
            {
                return (null, null, null);
            }

            var interviniente = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(cliente.IdIntervinientes, cancellationToken);
            
            if (interviniente == null)
            {
                return (null, null, null);
            }

            // Celular → casa → oficina para certificado/Affinity
            string? telefono;
            if (!string.IsNullOrWhiteSpace(interviniente.Celular))
            {
                telefono = interviniente.Celular;
            }
            else if (!string.IsNullOrWhiteSpace(interviniente.Telefono))
            {
                telefono = interviniente.Telefono;
            }
            else
            {
                telefono = cliente.TelefonoTrabajo;
            }

            return (interviniente.CorreoElectronico, telefono, null);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener datos de contacto de interviniente por cliente",
                ex);
            return (null, null, null);
        }
    }
}
