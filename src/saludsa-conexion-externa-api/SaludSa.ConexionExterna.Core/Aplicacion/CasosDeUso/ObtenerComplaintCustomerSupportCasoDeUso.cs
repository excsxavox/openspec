using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.ConexionExterna.Core.Aplicacion;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que obtiene complaint desde CustomerSupport API (GET api/CustomerSupport/complaint/{id}).
/// La llamada se hace desde Conexión Externa al servicio externo con BaseUrl de CustomerSupport.
/// El id en la ruta corresponde al identificador del cliente (idAffinity).
/// </summary>
public class ObtenerComplaintCustomerSupportCasoDeUso : IObtenerComplaintCustomerSupportCasoDeUso
{
    /// <summary>Ruta base del endpoint (se concatena id: api/CustomerSupport/complaint/{id}).</summary>
    private const string RutaComplaint = "api/CustomerSupport/complaint";

    private readonly IClienteHttpExterno _clienteHttpExterno;
    private readonly IOptions<CustomerSupportClienteOptions> _opcionesCustomerSupport;
    private readonly IAffinityClientePort _affinityCliente;

    /// <summary>
    /// Inicializa el caso de uso con las dependencias necesarias
    /// </summary>
    public ObtenerComplaintCustomerSupportCasoDeUso(
        IClienteHttpExterno clienteHttpExterno,
        IOptions<CustomerSupportClienteOptions> opcionesCustomerSupport,
        IAffinityClientePort affinityCliente)
    {
        _clienteHttpExterno = clienteHttpExterno ?? throw new ArgumentNullException(nameof(clienteHttpExterno));
        _opcionesCustomerSupport = opcionesCustomerSupport ?? throw new ArgumentNullException(nameof(opcionesCustomerSupport));
        _affinityCliente = affinityCliente ?? throw new ArgumentNullException(nameof(affinityCliente));
    }

    /// <summary>
    /// Ejecuta la obtención de complaint desde CustomerSupport API
    /// </summary>
    /// <param name="id">ID del cliente en la ruta (idAffinity, ej. 1045014)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado con Exito, Mensaje y Contenido (cuerpo de la respuesta)</returns>
    public async Task<ObtenerComplaintCustomerSupportResultado> EjecutarAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return new ObtenerComplaintCustomerSupportResultado(false, "id es requerido", string.Empty);
        }

        var baseUrl = _opcionesCustomerSupport.Value.BaseUrl;
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException(
                "CustomerSupportClienteOptions.BaseUrl no está configurado. Debe venir de Key Vault: CustomerSupport--BaseUrl");
        }

        try
        {
            var token = await _affinityCliente.AutenticarAsync(cancellationToken);
            var baseNormalizada = ConstruccionLlamadaExterna.NormalizarBaseUrl(baseUrl);
            var rutaConId = $"{RutaComplaint}/{Uri.EscapeDataString(id)}";
            var request = ConstruccionLlamadaExterna.CrearRequestGetConBearer(baseNormalizada, rutaConId, token);
            var respuesta = await _clienteHttpExterno.EjecutarAsync(request, cancellationToken);

            var contenidoString = System.Text.Encoding.UTF8.GetString(respuesta.Contenido);

            if (respuesta.CodigoEstado >= 200 && respuesta.CodigoEstado < 300)
            {
                return new ObtenerComplaintCustomerSupportResultado(
                    true,
                    "Complaint obtenido exitosamente",
                    contenidoString);
            }

            return new ObtenerComplaintCustomerSupportResultado(
                false,
                $"Código de estado: {respuesta.CodigoEstado}",
                contenidoString);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "Error inesperado al consultar complaint desde CustomerSupport.",
                ex);
        }
    }
}
