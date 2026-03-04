using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener datos adicionales cuando el plan es de persona y contratante != titular
/// </summary>
public class ObtenerDatosAdicionalesPersonaContratanteDiferenteCasoDeUso : IObtenerDatosAdicionalesPersonaContratanteDiferenteCasoDeUso
{
    private readonly IDependenciasServiciosObtencionDatos _serviciosObtencionDatos;
    private readonly IDependenciasRepositoriosCertificado _repositorios;
    private readonly IDependenciasAdicionalesEnriquecerCertificado _dependenciasAdicionales;
    private readonly ILoggerPort _loggerEventGrid;

    public ObtenerDatosAdicionalesPersonaContratanteDiferenteCasoDeUso(
        IDependenciasServiciosObtencionDatos serviciosObtencionDatos,
        IDependenciasRepositoriosCertificado repositorios,
        IDependenciasAdicionalesEnriquecerCertificado dependenciasAdicionales,
        ILoggerPort loggerEventGrid)
    {
        _serviciosObtencionDatos = serviciosObtencionDatos ?? throw new ArgumentNullException(nameof(serviciosObtencionDatos));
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
            var datosContratante = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(venta.IdClienteTipoContratante, cancellationToken);
            
            var (solicitanteDireccion, solicitanteEmail) = await ObtenerDatosIntervinientePorClienteAsync(
                venta.IdClienteTipoContratante, cancellationToken);
            
            var aseguradoNombresCompletos = ObtenerNombresCompletosAsegurado(datosTitular);
            
            var datosContactoTitular = await ObtenerDatosContactoIntervinientePorClienteAsync(
                venta.IdClienteTipoTitular, cancellationToken);
            
            return new DatosAdicionalesCertificado(
                datosContratante,
                aseguradoNombresCompletos,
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
                "Error al obtener datos adicionales cuando contratante != titular",
                ex);
            
            return new DatosAdicionalesCertificado(
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null);
        }
    }

    /// <summary>
    /// Obtiene los nombres completos del asegurado desde los datos del titular.
    /// Si nombres/apellidos están vacíos o son "Sin nombre"/"Sin apellido", usa razón social como fallback.
    /// </summary>
    private static string? ObtenerNombresCompletosAsegurado(DatosCliente datosTitular)
    {
        if (!string.IsNullOrWhiteSpace(datosTitular.NombresCompletos))
        {
            return datosTitular.NombresCompletos;
        }

        var nombresTitular = datosTitular.Nombres?.Trim();
        var apellidosTitular = datosTitular.Apellidos?.Trim();
        var nombresSinDefinir = string.IsNullOrWhiteSpace(nombresTitular) || (nombresTitular ?? string.Empty).Equals("Sin nombre", StringComparison.OrdinalIgnoreCase);
        var apellidosSinDefinir = string.IsNullOrWhiteSpace(apellidosTitular) || (apellidosTitular ?? string.Empty).Equals("Sin apellido", StringComparison.OrdinalIgnoreCase);

        if (!nombresSinDefinir || !apellidosSinDefinir)
        {
            return $"{datosTitular.Nombres} {datosTitular.Apellidos}".Trim();
        }

        return datosTitular.RazonSocial;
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
