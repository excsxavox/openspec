using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Digitalizacion.Dominio.Constantes;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Resuelve la ruta virtual de destino del certificado en Blob: <c>{raíz digitalización}/DESTINO</c>.
/// Usa <c>NombreCarpetaBlob</c> de Usuarios si existe.
/// Si está vacío, ejecuta el aprovisionamiento (estructura en Blob + persistencia) y vuelve a consultar Usuarios; si sigue vacío, calcula la raíz como el aprovisionamiento.
/// </summary>
public class ResolverPrefijoRutaCertificadoBlobServicio : IResolverPrefijoRutaCertificadoBlobPuerto
{
    private static readonly char[] CaracteresInvalidosNombreCarpeta = { '\\', '/', ':', '*', '?', '"', '<', '>', '|' };

    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IUsuariosGrpcClient _usuariosGrpcClient;
    private readonly IAprovisionarEstructuraBlobDigitalizacionCertificadoServicio _aprovisionarEstructuraBlobDigitalizacion;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el servicio.
    /// </summary>
    public ResolverPrefijoRutaCertificadoBlobServicio(
        IVentaRepositorio ventaRepositorio,
        IUsuariosGrpcClient usuariosGrpcClient,
        IAprovisionarEstructuraBlobDigitalizacionCertificadoServicio aprovisionarEstructuraBlobDigitalizacion,
        ILoggerPort logger)
    {
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _usuariosGrpcClient = usuariosGrpcClient ?? throw new ArgumentNullException(nameof(usuariosGrpcClient));
        _aprovisionarEstructuraBlobDigitalizacion = aprovisionarEstructuraBlobDigitalizacion
            ?? throw new ArgumentNullException(nameof(aprovisionarEstructuraBlobDigitalizacion));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<string?> ObtenerPrefijoRutaVirtualDestinoAsync(
        Guid idVentas,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var venta = await _ventaRepositorio.ObtenerPorIdAsync(idVentas, cancellationToken);
            if (venta == null)
            {
                return null;
            }

            var (_, encontrado, nombreCompania, _, nombreCarpetaBlob, _) = await _usuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(
                venta.IdCompania,
                cancellationToken);

            if (!encontrado)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(nombreCarpetaBlob))
            {
                await IntentarAprovisionarAlResolverRutaAsync(idVentas, venta.IdCompania, cancellationToken);

                (_, encontrado, nombreCompania, _, nombreCarpetaBlob, _) = await _usuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(
                    venta.IdCompania,
                    cancellationToken);

                if (!encontrado)
                {
                    return null;
                }
            }

            var raiz = ConstruirNombreCarpetaRaizDigitalizacion(
                venta.IdCompania,
                nombreCompania,
                nombreCarpetaBlob);

            if (string.IsNullOrWhiteSpace(raiz))
            {
                return null;
            }

            return $"{raiz}/{EstructuraBlobDigitalizacionConstantes.CARPETA_DESTINO}";
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error al resolver prefijo de ruta de certificado en Blob (digitalización).",
                ex,
                new Dictionary<string, string> { { "IdVentas", idVentas.ToString() } });
            return null;
        }
    }

    private async Task IntentarAprovisionarAlResolverRutaAsync(
        Guid idVentas,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        try
        {
            await _aprovisionarEstructuraBlobDigitalizacion.EjecutarSiCorrespondeAsync(
                idVentas,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error al aprovisionar estructura Blob de digitalización al resolver ruta de certificado; se usará nombre de carpeta calculado si aplica.",
                ex,
                new Dictionary<string, string>
                {
                    { "IdVentas", idVentas.ToString() },
                    { "IdCompania", idCompania.ToString() }
                });
        }
    }

    private static string? ConstruirNombreCarpetaRaizDigitalizacion(
        Guid idCompania,
        string? nombreCompania,
        string? nombreCarpetaBlob)
    {
        if (!string.IsNullOrWhiteSpace(nombreCarpetaBlob))
        {
            var desdePersistido = SanitizarNombreCarpetaRaiz(nombreCarpetaBlob);
            return string.IsNullOrWhiteSpace(desdePersistido) ? null : desdePersistido;
        }

        var segmentoSponsor = ResolverSegmentoNombreSponsor(nombreCompania, idCompania);
        var segmentoSanitizado = SanitizarNombreCarpetaRaiz(segmentoSponsor);
        if (string.IsNullOrWhiteSpace(segmentoSanitizado))
        {
            return null;
        }

        var nombreCarpetaRaiz =
            EstructuraBlobDigitalizacionConstantes.PREFIJO_NOMBRE_CARPETA_RAIZ_DIGITALIZACION + segmentoSanitizado;
        if (nombreCarpetaRaiz.Length > EstructuraBlobDigitalizacionConstantes.LONGITUD_MAXIMA_NOMBRE_CARPETA_RAIZ)
        {
            nombreCarpetaRaiz = nombreCarpetaRaiz[..EstructuraBlobDigitalizacionConstantes.LONGITUD_MAXIMA_NOMBRE_CARPETA_RAIZ];
        }

        return nombreCarpetaRaiz;
    }

    private static string ResolverSegmentoNombreSponsor(string? razonSocial, Guid idCompania)
    {
        if (!string.IsNullOrWhiteSpace(razonSocial))
        {
            return razonSocial.Trim();
        }

        return $"Sponsor_{idCompania:N}";
    }

    private static string SanitizarNombreCarpetaRaiz(string nombre)
    {
        var recortado = CaracteresInvalidosNombreCarpeta.Aggregate(
            nombre.Trim(),
            (actual, caracter) => actual.Replace(caracter, '_'));

        recortado = recortado.Trim();
        if (recortado.Length > EstructuraBlobDigitalizacionConstantes.LONGITUD_MAXIMA_NOMBRE_CARPETA_RAIZ)
        {
            recortado = recortado[..EstructuraBlobDigitalizacionConstantes.LONGITUD_MAXIMA_NOMBRE_CARPETA_RAIZ];
        }

        return recortado;
    }
}
