using AutoMapper;
using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using System.Text.Json;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para registrar una persona/venta en Affinity
/// Llama al endpoint de Affinity: POST /api/sales/person
/// </summary>
public class RegistrarPersonaCasoDeUso : IRegistrarPersonaCasoDeUso
{
    private readonly IServicioAffinityCliente _affinityCliente;
    private readonly ILogger<RegistrarPersonaCasoDeUso> _logger;
    private readonly IMapper _mapper;

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = null, // No usar policy, solo [JsonPropertyName] attributes
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    public RegistrarPersonaCasoDeUso(
        IServicioAffinityCliente affinityCliente,
        ILogger<RegistrarPersonaCasoDeUso> logger,
        IMapper mapper)
    {
        _affinityCliente = affinityCliente;
        _logger = logger;
        _mapper = mapper;
    }

    public async Task<RegistrarPersonaResultado> EjecutarAsync(
        RegistrarPersonaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Registrando persona en Affinity - Identificación: {Identificacion}",
                    request.Identificacion);
            }

            // Transformar request frontend -> Affinity usando AutoMapper
            var affinityRequest = _mapper.Map<AffinityPersonaRequest>(request);

            // Serializar el request con snake_case para Affinity
            var jsonBody = JsonSerializer.Serialize(affinityRequest, _jsonOptions);

            // Llamar a Affinity
            var (exitoso, jsonRespuesta, mensajeError) = await _affinityCliente.EnviarPostAsync(
                "/api/sales/person",
                jsonBody,
                cancellationToken);

            if (!exitoso)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning(
                        "Error al registrar persona en Affinity: {Error}",
                        mensajeError);
                }

                return new RegistrarPersonaResultado(
                    Exitoso: false,
                    MensajeError: mensajeError ?? "Error al registrar persona en Affinity"
                );
            }

            // Deserializar respuesta (Affinity devuelve snake_case)
            var response = !string.IsNullOrEmpty(jsonRespuesta)
                ? JsonSerializer.Deserialize<RegistrarPersonaResponse>(jsonRespuesta, _jsonOptions)
                : null;

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Persona registrada exitosamente - VentaId: {VentaId}, Certificado: {Certificado}",
                    response?.VentaId, response?.NumeroCertificado);
            }

            return new RegistrarPersonaResultado(
                Exitoso: true,
                Data: response
            );
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex,
                    "Error al registrar persona en Affinity para identificación: {Identificacion}",
                    request.Identificacion);
            }

            return new RegistrarPersonaResultado(
                Exitoso: false,
                MensajeError: "Error interno al procesar la solicitud",
                Errores: new List<string> { ex.Message }
            );
        }
    }
}

