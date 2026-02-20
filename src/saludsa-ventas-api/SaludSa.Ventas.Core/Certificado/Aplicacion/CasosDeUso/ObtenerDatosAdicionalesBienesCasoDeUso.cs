using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener datos adicionales cuando el plan es de bienes
/// </summary>
public class ObtenerDatosAdicionalesBienesCasoDeUso : IObtenerDatosAdicionalesBienesCasoDeUso
{
    private readonly IDependenciasServiciosObtencionDatos _serviciosObtencionDatos;
    private readonly IDependenciasAdicionalesEnriquecerCertificado _dependenciasAdicionales;
    private readonly IDependenciasRepositoriosCertificado _repositorios;
    private readonly ILoggerPort _loggerEventGrid;

    public ObtenerDatosAdicionalesBienesCasoDeUso(
        IDependenciasServiciosObtencionDatos serviciosObtencionDatos,
        IDependenciasAdicionalesEnriquecerCertificado dependenciasAdicionales,
        IDependenciasRepositoriosCertificado repositorios,
        ILoggerPort loggerEventGrid)
    {
        _serviciosObtencionDatos = serviciosObtencionDatos ?? throw new ArgumentNullException(nameof(serviciosObtencionDatos));
        _dependenciasAdicionales = dependenciasAdicionales ?? throw new ArgumentNullException(nameof(dependenciasAdicionales));
        _repositorios = repositorios ?? throw new ArgumentNullException(nameof(repositorios));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<DatosAdicionalesCertificado> ObtenerDatosAdicionalesAsync(
        Venta venta,
        DatosCliente datosTitular,
        CancellationToken cancellationToken = default)
    {
        DatosCliente? datosContratante = null;
        
        try
        {
            datosContratante = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(venta.IdClienteTipoContratante, cancellationToken);
            
            var datosBienes = await ObtenerDatosBienesAsync(venta, cancellationToken);
            
            return new DatosAdicionalesCertificado(
                datosContratante,
                datosBienes.AseguradoNombresCompletos,
                datosBienes.AseguradoEmail,
                datosBienes.AseguradoTelefono,
                datosBienes.AseguradoCiudad,
                datosBienes.AseguradoIdentificacion,
                datosBienes.SolicitanteDireccion,
                datosBienes.SolicitanteEmail);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener datos de bienes",
                ex);
            
            if (datosContratante == null)
            {
                datosContratante = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(venta.IdClienteTipoContratante, cancellationToken);
            }
            
            return new DatosAdicionalesCertificado(
                datosContratante,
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
    /// Obtiene los datos del contratante y representante legal cuando el plan es de bienes
    /// </summary>
    private async Task<DatosBienesEnriquecerHelper.DatosBienesResult> ObtenerDatosBienesAsync(
        Venta venta,
        CancellationToken cancellationToken)
    {
        await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(venta.IdClienteTipoContratante, cancellationToken);
        
        var repositorios = new DatosBienesEnriquecerHelper.RepositoriosBienes(
            _dependenciasAdicionales.ContactoRepositorio,
            _dependenciasAdicionales.ClienteRepositorio,
            _repositorios.IntervinienteRepositorio);

        return await DatosBienesEnriquecerHelper.ObtenerDatosBienesAsync(
            venta,
            repositorios,
            async (codigo, ct) => await Task.FromResult<Guid?>(null),
            async (codigo, ct) => await Task.FromResult<string?>(null),
            _loggerEventGrid,
            cancellationToken);
    }
}
