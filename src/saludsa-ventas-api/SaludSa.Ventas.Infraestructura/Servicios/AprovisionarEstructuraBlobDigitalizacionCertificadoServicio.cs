using Grpc.Core;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Digitalizacion.Dominio.Constantes;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Crea vía gRPC la estructura de carpetas de digitalización cuando <c>NombreCarpetaBlob</c> no está definido para el tenant de la venta.
/// </summary>
public class AprovisionarEstructuraBlobDigitalizacionCertificadoServicio : IAprovisionarEstructuraBlobDigitalizacionCertificadoServicio
{
    private const string ClaveLogIdVentas = "IdVentas";
    private const string ClaveLogIdCompania = "IdCompania";
    private const string ClaveLogNombreCarpetaRaiz = "NombreCarpetaRaiz";

    private static readonly char[] CaracteresInvalidosNombreCarpeta = { '\\', '/', ':', '*', '?', '"', '<', '>', '|' };

    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IUsuariosGrpcClient _usuariosGrpcClient;
    private readonly IBlobStorageGrpcClient _blobStorageGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el servicio de aprovisionamiento.
    /// </summary>
    public AprovisionarEstructuraBlobDigitalizacionCertificadoServicio(
        IVentaRepositorio ventaRepositorio,
        IUsuariosGrpcClient usuariosGrpcClient,
        IBlobStorageGrpcClient blobStorageGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _usuariosGrpcClient = usuariosGrpcClient ?? throw new ArgumentNullException(nameof(usuariosGrpcClient));
        _blobStorageGrpcClient = blobStorageGrpcClient ?? throw new ArgumentNullException(nameof(blobStorageGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task EjecutarSiCorrespondeAsync(Guid idVentas, CancellationToken cancellationToken = default)
    {
        try
        {
            var venta = await _ventaRepositorio.ObtenerPorIdAsync(idVentas, cancellationToken);
            if (venta == null)
            {
                _loggerEventGrid.Warning(
                    "No se aprovisiona estructura Blob de digitalización: venta no encontrada",
                    new Dictionary<string, string> { { ClaveLogIdVentas, idVentas.ToString() } });
                return;
            }

            var idCompania = venta.IdCompania;
            var (_, encontrado, nombreCompania, _, nombreCarpetaBlob, _) =
                await _usuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(idCompania, cancellationToken);

            if (!encontrado)
            {
                _loggerEventGrid.Warning(
                    "No se aprovisiona estructura Blob de digitalización: CompaniaNegocio no encontrado por IdTenant",
                    new Dictionary<string, string>
                    {
                        { ClaveLogIdVentas, idVentas.ToString() },
                        { ClaveLogIdCompania, idCompania.ToString() }
                    });
                return;
            }

            if (!string.IsNullOrWhiteSpace(nombreCarpetaBlob))
            {
                return;
            }

            var segmentoSponsor = ResolverSegmentoNombreSponsor(nombreCompania, idCompania);
            var segmentoSanitizado = SanitizarNombreCarpetaRaiz(segmentoSponsor);
            if (string.IsNullOrWhiteSpace(segmentoSanitizado))
            {
                _loggerEventGrid.Warning(
                    "No se aprovisiona estructura Blob de digitalización: nombre de sponsor inválido tras sanitizar",
                    new Dictionary<string, string>
                    {
                        { ClaveLogIdVentas, idVentas.ToString() },
                        { ClaveLogIdCompania, idCompania.ToString() }
                    });
                return;
            }

            var nombreCarpetaRaiz = EstructuraBlobDigitalizacionConstantes.PREFIJO_NOMBRE_CARPETA_RAIZ_DIGITALIZACION + segmentoSanitizado;
            if (nombreCarpetaRaiz.Length > EstructuraBlobDigitalizacionConstantes.LONGITUD_MAXIMA_NOMBRE_CARPETA_RAIZ)
            {
                nombreCarpetaRaiz = nombreCarpetaRaiz[..EstructuraBlobDigitalizacionConstantes.LONGITUD_MAXIMA_NOMBRE_CARPETA_RAIZ];
            }

            var resultado = await _blobStorageGrpcClient.CrearEstructuraCarpetasDigitalizacionAsync(
                nombreCarpetaRaiz,
                contenedor: null,
                nombreConexion: null,
                cancellationToken);

            if (!resultado.Exito)
            {
                _loggerEventGrid.Error(
                    $"No se pudo crear la estructura Blob de digitalización: {resultado.Mensaje}",
                    new InvalidOperationException(resultado.Mensaje ?? string.Empty),
                    new Dictionary<string, string>
                    {
                        { ClaveLogIdVentas, idVentas.ToString() },
                        { ClaveLogIdCompania, idCompania.ToString() },
                        { ClaveLogNombreCarpetaRaiz, resultado.NombreCarpetaRaizSanitizado }
                    });
                return;
            }

            var nombreParaPersistir = !string.IsNullOrWhiteSpace(resultado.NombreCarpetaRaizSanitizado)
                ? resultado.NombreCarpetaRaizSanitizado
                : nombreCarpetaRaiz;

            var (persistenciaOk, mensajePersistencia) =
                await _usuariosGrpcClient.ActualizarNombreCarpetaBlobPorIdTenantAsync(
                    idCompania,
                    nombreParaPersistir,
                    cancellationToken);

            if (!persistenciaOk)
            {
                _loggerEventGrid.Warning(
                    "Estructura Blob creada pero no se pudo persistir NombreCarpetaBlob en CompaniaNegocios",
                    new Dictionary<string, string>
                    {
                        { ClaveLogIdVentas, idVentas.ToString() },
                        { ClaveLogIdCompania, idCompania.ToString() },
                        { ClaveLogNombreCarpetaRaiz, nombreParaPersistir },
                        { "Mensaje", mensajePersistencia ?? string.Empty }
                    });
            }
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al aprovisionar estructura Blob de digitalización para certificado (se continúa la generación)",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdVentas, idVentas.ToString() },
                    { "StatusCode", ex.StatusCode.ToString() }
                });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al aprovisionar estructura Blob de digitalización para certificado (se continúa la generación)",
                ex,
                new Dictionary<string, string> { { ClaveLogIdVentas, idVentas.ToString() } });
        }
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
        var recortado = nombre.Trim();
        foreach (var caracter in CaracteresInvalidosNombreCarpeta)
        {
            recortado = recortado.Replace(caracter, '_');
        }

        recortado = recortado.Trim();
        if (recortado.Length > EstructuraBlobDigitalizacionConstantes.LONGITUD_MAXIMA_NOMBRE_CARPETA_RAIZ)
        {
            recortado = recortado[..EstructuraBlobDigitalizacionConstantes.LONGITUD_MAXIMA_NOMBRE_CARPETA_RAIZ];
        }

        return recortado;
    }
}
