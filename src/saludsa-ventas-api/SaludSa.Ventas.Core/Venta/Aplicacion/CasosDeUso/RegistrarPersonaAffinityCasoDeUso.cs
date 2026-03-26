using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Nucleo.Venta.Aplicacion.Contratos;
using SaludSa.Ventas.Nucleo.Venta.Aplicacion.Puertos;
using SaludSa.Ventas.Nucleo.Venta.Dominio.Servicios;
using System.Text.Json;
using AffinityPhoneRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinityPhoneRequest;
using AffinityHolderRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinityHolderRequest;
using AffinityPersonaRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinityPersonaRequest;

namespace SaludSa.Ventas.Nucleo.Venta.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para registrar una persona/venta en Affinity
/// Llama al endpoint de Affinity: POST /api/sales/person
/// Solo consulta a Affinity y retorna la respuesta sin guardar en BD
/// </summary>
public class RegistrarPersonaAffinityCasoDeUso : IRegistrarPersonaAffinityCasoDeUso
{
    private readonly IServicioVentaAffinity _servicioVentaAffinity;
    private readonly ILoggerPort _loggerEventGrid;

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = null, // No usar policy, solo [JsonPropertyName] attributes
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    public RegistrarPersonaAffinityCasoDeUso(
        IServicioVentaAffinity servicioVentaAffinity,
        ILoggerPort loggerEventGrid)
    {
        _servicioVentaAffinity = servicioVentaAffinity ?? throw new ArgumentNullException(nameof(servicioVentaAffinity));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<RegistrarPersonaAffinityResultado> EjecutarAsync(
        RegistrarPersonaAffinityRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info(
                "Registrando persona en Affinity",
                new Dictionary<string, string> { { "Identificacion", request.Identificacion } });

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
                _loggerEventGrid.Warning(
                    "Error al registrar persona en Affinity",
                    new Dictionary<string, string> { { "Error", mensajeError ?? "N/A" } });

                return new RegistrarPersonaAffinityResultado(
                    Exitoso: false,
                    MensajeError: mensajeError ?? "Error al registrar persona en Affinity"
                );
            }

            // Deserializar respuesta
            var response = !string.IsNullOrEmpty(jsonRespuesta)
                ? JsonSerializer.Deserialize<RegistrarPersonaAffinityResponse>(jsonRespuesta, _jsonOptions)
                : null;

            _loggerEventGrid.Info(
                "Persona registrada exitosamente en Affinity",
                new Dictionary<string, string>
                {
                    { "ContractId", response?.ContractId?.ToString() ?? "N/A" },
                    { "Certificado", response?.NumeroCertificado ?? "N/A" }
                });

            return new RegistrarPersonaAffinityResultado(
                Exitoso: true,
                Data: response
            );
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al registrar persona en Affinity",
                ex,
                new Dictionary<string, string> { { "Identificacion", request.Identificacion } });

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
            IdentificationType = request.CodigoIdentificacion,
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
            Phones = new List<AffinityPhoneRequest>
            {
                new AffinityPhoneRequest(request.TipoTelefonoAcronimo, request.Telefono)
            }
        };

        // Mapear titular si existe
        if (request.Titular != null)
        {
            affinityRequest.Holder = new AffinityHolderRequest
            {
                IdentificationType = request.Titular.CodigoIdentificacion,
                Identification = request.Titular.Identificacion,
                Firstname = request.Titular.Nombre,
                Lastname = request.Titular.Apellido,
                GenderId = request.Titular.GeneroId,
                Birthdate = request.Titular.FechaNacimiento,
                ProvinceId = request.Titular.ProvinciaId,
                CityId = request.Titular.CiudadId,
                Address = request.Titular.Direccion,
                Email = request.Titular.Email,
                Phones = new List<AffinityPhoneRequest>
                {
                    new AffinityPhoneRequest(request.Titular.TipoTelefonoAcronimo, request.Titular.Telefono)
                }
            };
        }

        return affinityRequest;
    }
}

