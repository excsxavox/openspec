using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.ConexionExterna.Core.Aplicacion;
using SaludSa.ConexionExterna.Core.Aplicacion.Config;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que obtiene el nombre de archivo de digitalización desde el servicio externo (getFileName).
/// Usa opciones Servialamode (KeyVault:ServialamodeBaseUrlSecret) solo en ConexionExterna.
/// </summary>
public class ObtenerNombreArchivoDigitalizacionCasoDeUso : IObtenerNombreArchivoDigitalizacionCasoDeUso
{
    private const string RUTA_GET_FILE_NAME = "api/digitalization/getFileName";

    private readonly IClienteHttpExterno _clienteHttpExterno;
    private readonly IOptions<ServialamodeClienteOptions> _opcionesServialamode;
    private readonly IAffinityClientePort _affinityCliente;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el caso de uso con las dependencias necesarias.
    /// </summary>
    /// <param name="clienteHttpExterno">Cliente para ejecutar llamadas HTTP externas.</param>
    /// <param name="opcionesServialamode">Opciones con la URL base del servicio (Key Vault: ServialamodeBaseUrlSecret).</param>
    /// <param name="affinityCliente">Cliente Affinity para obtener el token Bearer.</param>
    /// <param name="logger">Logger para excepciones.</param>
    public ObtenerNombreArchivoDigitalizacionCasoDeUso(
        IClienteHttpExterno clienteHttpExterno,
        IOptions<ServialamodeClienteOptions> opcionesServialamode,
        IAffinityClientePort affinityCliente,
        ILoggerPort logger)
    {
        _clienteHttpExterno = clienteHttpExterno ?? throw new ArgumentNullException(nameof(clienteHttpExterno));
        _opcionesServialamode = opcionesServialamode ?? throw new ArgumentNullException(nameof(opcionesServialamode));
        _affinityCliente = affinityCliente ?? throw new ArgumentNullException(nameof(affinityCliente));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la obtención del nombre de archivo de digitalización para el contrato indicado.
    /// </summary>
    /// <param name="idContrato">ID del contrato (contract_id).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Resultado con código de estado, tipo de contenido y cuerpo de la respuesta externa.</returns>
    public async Task<ResultadoObtenerNombreArchivoDigitalizacion> EjecutarAsync(
        int idContrato,
        CancellationToken cancellationToken = default)
    {
        var baseUrl = _opcionesServialamode.Value.BaseUrl;
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException(
                "ServialamodeClienteOptions.BaseUrl no está configurado. " +
                "Debe venir de Key Vault (KeyVault:ServialamodeBaseUrlSecret, ej. servialamo-endpoint-dependents).");
        }

        try
        {
            var token = await _affinityCliente.AutenticarAsync(cancellationToken);
            var baseNormalizada = ConstruccionLlamadaExterna.NormalizarBaseUrl(baseUrl);
            var rutaYQuery = $"{RUTA_GET_FILE_NAME}?contract_id={Uri.EscapeDataString(idContrato.ToString())}";
            var encabezadosAdicionales = new Dictionary<string, string> { { "accept", "text/plain" } };
            var request = ConstruccionLlamadaExterna.CrearRequestGetConBearer(
                baseNormalizada, rutaYQuery, token, encabezadosAdicionales);
            var respuesta = await _clienteHttpExterno.EjecutarAsync(request, cancellationToken);

            return new ResultadoObtenerNombreArchivoDigitalizacion
            {
                CodigoEstado = respuesta.CodigoEstado,
                TipoContenido = respuesta.TipoContenido ?? "application/octet-stream",
                Contenido = respuesta.Contenido
            };
        }
        catch (Exception ex)
        {
            _logger.Error("Error al obtener nombre de archivo de digitalización desde el servicio externo", ex);
            throw new InvalidOperationException(
                "Error al obtener el nombre de archivo de digitalización.",
                ex);
        }
    }
}
