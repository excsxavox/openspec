using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Nucleo.Venta.Aplicacion.Contratos;
using SaludSa.Ventas.Nucleo.Venta.Aplicacion.Puertos;
using SaludSa.Ventas.Nucleo.Venta.Dominio.Servicios;
using System.Text.Json;

namespace SaludSa.Ventas.Nucleo.Venta.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para registrar una persona/venta en Affinity
/// Llama al endpoint de Affinity: POST /api/sales/person
/// Solo consulta a Affinity y retorna la respuesta sin guardar en BD
/// </summary>
public class RegistrarPersonaAffinityCasoDeUso : IRegistrarPersonaAffinityCasoDeUso
{
    private readonly IServicioVentaAffinity _servicioVentaAffinity;
    private readonly ILogger<RegistrarPersonaAffinityCasoDeUso> _logger;

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = null, // No usar policy, solo [JsonPropertyName] attributes
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    public RegistrarPersonaAffinityCasoDeUso(
        IServicioVentaAffinity servicioVentaAffinity,
        ILogger<RegistrarPersonaAffinityCasoDeUso> logger)
    {
        _servicioVentaAffinity = servicioVentaAffinity;
        _logger = logger;
    }

    public async Task<RegistrarPersonaAffinityResultado> EjecutarAsync(
        RegistrarPersonaAffinityRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                var identificacion = request.Identificacion;
                _logger.LogInformation(
                    "Registrando persona en Affinity - Identificación: {Identificacion}",
                    identificacion);
            }

            // Transformar request frontend -> Affinity
            var affinityRequest = MapearAAffinityRequest(request);

            // Serializar el request para Affinity
            var jsonBody = JsonSerializer.Serialize(affinityRequest, _jsonOptions);

            // Llamar a Affinity
            var (exitoso, jsonRespuesta, mensajeError) = await _servicioVentaAffinity.RegistrarPersonaAsync(
                jsonBody,
                cancellationToken);

            if (!exitoso)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    var errorMsg = mensajeError;
                    _logger.LogWarning(
                        "Error al registrar persona en Affinity: {Error}",
                        errorMsg);
                }

                return new RegistrarPersonaAffinityResultado(
                    Exitoso: false,
                    MensajeError: mensajeError ?? "Error al registrar persona en Affinity"
                );
            }

            // Deserializar respuesta
            var response = !string.IsNullOrEmpty(jsonRespuesta)
                ? JsonSerializer.Deserialize<RegistrarPersonaAffinityResponse>(jsonRespuesta, _jsonOptions)
                : null;

            if (_logger.IsEnabled(LogLevel.Information))
            {
                var ventaId = response?.VentaId;
                var certificado = response?.NumeroCertificado;
                _logger.LogInformation(
                    "Persona registrada exitosamente en Affinity - VentaId: {VentaId}, Certificado: {Certificado}",
                    ventaId, certificado);
            }

            return new RegistrarPersonaAffinityResultado(
                Exitoso: true,
                Data: response
            );
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                var identificacion = request.Identificacion;
                _logger.LogError(ex,
                    "Error al registrar persona en Affinity para identificación: {Identificacion}",
                    identificacion);
            }

            return new RegistrarPersonaAffinityResultado(
                Exitoso: false,
                MensajeError: "Error interno al procesar la solicitud",
                Errores: new List<string> { ex.Message }
            );
        }
    }

    private static AffinityPersonaRequest MapearAAffinityRequest(RegistrarPersonaAffinityRequest request)
    {
        var affinityRequest = new AffinityPersonaRequest
        {
            IdentificationType = TipoIdentificacionMapper.ObtenerCodigo(request.TipoIdentificacionId),
            Identification = request.Identificacion,
            Firstname = request.Nombre,
            Lastname = request.Apellido,
            GenderId = request.GeneroId,
            Birthdate = request.FechaNacimiento,
            ProvinceId = request.ProvinciaId,
            SellerId = request.VendedorId,
            ZoningId = request.ZonificacionId,
            CityId = request.CiudadId,
            Address = request.Direccion,
            Email = request.Email,
            DetailPlanId = request.DetallePlanId,
            AccountTypeId = request.TipoCuentaId,
            AccountNumber = request.NumeroCuenta,
            HasDigitalAcceptance = request.AceptacionDigital,
            Phones = new List<PhoneAffinityRequest>
            {
                new PhoneAffinityRequest("CEL", request.Telefono)
            }
        };

        // Mapear titular si existe
        if (request.Titular != null)
        {
            affinityRequest.Holder = new HolderAffinityRequest
            {
                IdentificationType = TipoIdentificacionMapper.ObtenerCodigo(request.Titular.TipoIdentificacionId),
                Identification = request.Titular.Identificacion,
                Firstname = request.Titular.Nombre,
                Lastname = request.Titular.Apellido,
                GenderId = request.Titular.GeneroId,
                Birthdate = request.Titular.FechaNacimiento,
                ProvinceId = request.Titular.ProvinciaId,
                CityId = request.Titular.CiudadId,
                Address = request.Titular.Direccion,
                Email = request.Titular.Email,
                Phones = new List<PhoneAffinityRequest>
                {
                    new PhoneAffinityRequest("CEL", request.Titular.Telefono)
                }
            };
        }

        return affinityRequest;
    }
}

