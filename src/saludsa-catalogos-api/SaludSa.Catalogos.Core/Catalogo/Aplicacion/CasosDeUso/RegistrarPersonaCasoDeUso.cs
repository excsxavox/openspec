using AutoMapper;
using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using System.Text.Json;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para registrar una persona/venta en Affinity
/// Llama al endpoint de Affinity: POST /sales/person
/// (El BaseAddress ya incluye /api, por lo que el endpoint es relativo sin /api)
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

            if (_logger.IsEnabled(LogLevel.Debug))
            {
                var jsonPreview = jsonBody.Length > 1000 ? string.Concat(jsonBody.AsSpan(0, 1000), "...") : jsonBody;
                _logger.LogDebug(
                    "JSON a enviar a Affinity: {JsonBody}",
                    jsonPreview);
            }

            // Llamar a Affinity
            // Nota: El BaseAddress ya incluye /api, por lo que el endpoint debe ser /sales/person (sin /api)
            var (exitoso, jsonRespuesta, mensajeError) = await _affinityCliente.EnviarPostAsync(
                "/sales/person",
                jsonBody,
                cancellationToken);

            if (!exitoso)
            {
                var mensajeErrorFinal = mensajeError ?? "Error al registrar persona en Affinity";
                
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning(
                        "Error al registrar persona en Affinity: {Error}. Respuesta: {Respuesta}",
                        mensajeErrorFinal,
                        jsonRespuesta ?? "(vacía)");
                }

                return new RegistrarPersonaResultado(
                    Exitoso: false,
                    MensajeError: mensajeErrorFinal,
                    JsonRespuesta: jsonRespuesta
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
        catch (AutoMapper.AutoMapperMappingException mapperEx)
        {
            var mensajeError = $"Error al mapear datos para Affinity: {mapperEx.Message}";
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(mapperEx,
                    "Error de AutoMapper al registrar persona en Affinity para identificación: {Identificacion}",
                    request.Identificacion);
            }

            return new RegistrarPersonaResultado(
                Exitoso: false,
                MensajeError: mensajeError,
                Errores: new List<string> { mapperEx.Message, mapperEx.InnerException?.Message ?? string.Empty }
                    .Where(e => !string.IsNullOrWhiteSpace(e))
                    .ToList()
            );
        }
        catch (Exception ex)
        {
            var mensajeError = $"Error interno al procesar la solicitud: {ex.Message}";
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex,
                    "Error al registrar persona en Affinity para identificación: {Identificacion}. Tipo: {TipoExcepcion}, Mensaje: {Mensaje}",
                    request.Identificacion,
                    ex.GetType().Name,
                    ex.Message);
            }

            return new RegistrarPersonaResultado(
                Exitoso: false,
                MensajeError: mensajeError,
                Errores: new List<string> { ex.Message, ex.InnerException?.Message ?? string.Empty }
                    .Where(e => !string.IsNullOrWhiteSpace(e))
                    .ToList()
            );
        }
    }
}

