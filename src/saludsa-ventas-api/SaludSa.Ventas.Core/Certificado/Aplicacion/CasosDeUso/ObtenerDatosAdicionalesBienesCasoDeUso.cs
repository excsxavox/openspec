using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener datos adicionales cuando el plan es de bienes.
/// Obtiene datos del representante legal (asegurado) y del interviniente contratante
/// usando los catálogos reales de tipo de contacto y ciudades.
/// </summary>
public class ObtenerDatosAdicionalesBienesCasoDeUso : IObtenerDatosAdicionalesBienesCasoDeUso
{
    private readonly IDependenciasServiciosObtencionDatos _serviciosObtencionDatos;
    private readonly IDependenciasAdicionalesEnriquecerCertificado _dependenciasAdicionales;
    private readonly IDependenciasRepositoriosCertificado _repositorios;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso con sus dependencias
    /// </summary>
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
            ObtenerGuidTipoContactoDesdeCatalogoAsync,
            ObtenerNombreCiudadDesdeCatalogoAsync,
            _loggerEventGrid,
            loggerConsola: null,
            cancellationToken);
    }

    /// <summary>
    /// Obtiene el GUID del tipo de contacto desde el microservicio de catálogos.
    /// Busca en el catálogo TIPO_CONTACTO el detalle que coincida con el código proporcionado.
    /// </summary>
    /// <param name="codigoTipoContacto">Código del tipo de contacto (ej: "REPRESENTANTE_LEGAL")</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>GUID del tipo de contacto o null si no se encuentra</returns>
    private async Task<Guid?> ObtenerGuidTipoContactoDesdeCatalogoAsync(
        string codigoTipoContacto,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codigoTipoContacto))
        {
            return null;
        }

        try
        {
            var catalogo = await _dependenciasAdicionales.ServicioCatalogos
                .ObtenerCatalogoCompletoAsync("TIPO_CONTACTO", cancellationToken);

            if (catalogo == null || catalogo.Variables.Count == 0)
            {
                return null;
            }

            var codigoNormalizado = codigoTipoContacto.Trim().ToUpperInvariant();
            var codigoSinGuion = codigoNormalizado.Replace("_", "");

            var detalle = catalogo.Variables
                .Where(v => v.EstaActiva)
                .OrderBy(v => v.Orden)
                .FirstOrDefault(v =>
                    string.Equals(v.CodigoVariable, codigoNormalizado, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(v.CodigoVariable.Replace("_", ""), codigoSinGuion, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(v.Descripcion, codigoNormalizado, StringComparison.OrdinalIgnoreCase)
                    || (v.Descripcion != null && v.Descripcion.Contains(codigoNormalizado, StringComparison.OrdinalIgnoreCase)));

            if (detalle?.IdCatalogoDetalles == null || detalle.IdCatalogoDetalles == Guid.Empty)
            {
                return null;
            }

            return detalle.IdCatalogoDetalles;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener GUID de tipo de contacto desde catálogos",
                ex);
            return null;
        }
    }

    /// <summary>
    /// Obtiene el nombre de la ciudad desde el catálogo de ciudades usando el código o GUID.
    /// </summary>
    /// <param name="codigoCiudad">Código o GUID de la ciudad</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Nombre descriptivo de la ciudad o null si no se encuentra</returns>
    private async Task<string?> ObtenerNombreCiudadDesdeCatalogoAsync(
        string? codigoCiudad,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codigoCiudad))
        {
            return null;
        }

        try
        {
            var catalogo = await _dependenciasAdicionales.ServicioCatalogos
                .ObtenerCatalogoCompletoAsync("ciudades", cancellationToken);

            if (catalogo?.Variables == null || catalogo.Variables.Count == 0)
            {
                return null;
            }

            if (Guid.TryParse(codigoCiudad, out var guidCiudad))
            {
                var variablePorGuid = catalogo.Variables
                    .FirstOrDefault(v => v.EstaActiva && v.IdCatalogoDetalles == guidCiudad);

                if (variablePorGuid != null)
                {
                    return variablePorGuid.Descripcion;
                }
            }

            var codigoNormalizado = codigoCiudad.Trim().ToUpperInvariant();
            var variable = catalogo.Variables
                .FirstOrDefault(v => v.EstaActiva &&
                    (v.CodigoVariable.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
                     v.CodigoVariable.Replace("@", "").Replace("prm", "").Replace("_", "")
                         .Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase)));

            return variable?.Descripcion;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener nombre de ciudad desde catálogo",
                ex);
            return null;
        }
    }
}
