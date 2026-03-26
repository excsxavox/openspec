using AutoMapper;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using AffinityPersonaRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinityPersonaRequest;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using System.Collections.Generic;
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
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IMapper _mapper;

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = null, // No usar policy, solo [JsonPropertyName] attributes
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    public RegistrarPersonaCasoDeUso(
        IServicioAffinityCliente affinityCliente,
        ILoggerPort loggerEventGrid,
        IMapper mapper)
    {
        _affinityCliente = affinityCliente;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _mapper = mapper;
    }

    public async Task<RegistrarPersonaResultado> EjecutarAsync(
        RegistrarPersonaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info(
                "Registrando persona en Affinity",
                new Dictionary<string, string> { { "Identificacion", request.Identificacion } });

            // Transformar request frontend -> Affinity usando AutoMapper
            var affinityRequest = _mapper.Map<AffinityPersonaRequest>(request);

            // Serializar el request con snake_case para Affinity
            var jsonBody = JsonSerializer.Serialize(affinityRequest, _jsonOptions);

            var jsonPreview = jsonBody.Length > 1000 ? string.Concat(jsonBody.AsSpan(0, 1000), "...") : jsonBody;
            _loggerEventGrid.Info(
                "JSON a enviar a Affinity",
                new Dictionary<string, string> { { "JsonBody", jsonPreview } });

            // Llamar a Affinity
            // Nota: El BaseAddress ya incluye /api, por lo que el endpoint debe ser /sales/person (sin /api)
            var (exitoso, jsonRespuesta, mensajeError) = await _affinityCliente.EnviarPostAsync(
                "/sales/person",
                jsonBody,
                cancellationToken);

            if (!exitoso)
            {
                var mensajeErrorFinal = mensajeError ?? "Error al registrar persona en Affinity";
                
                _loggerEventGrid.Warning(
                    "Error al registrar persona en Affinity",
                    new Dictionary<string, string>
                    {
                        { "Error", mensajeErrorFinal },
                        { "Respuesta", jsonRespuesta ?? "(vacía)" }
                    });

                return new RegistrarPersonaResultado(
                    Exitoso: false,
                    MensajeError: mensajeErrorFinal,
                    JsonRespuesta: jsonRespuesta
                );
            }

            // Deserializar respuesta: Affinity puede devolver { "status", "data": { contract_id, certificate_number, contract_status_id }, "error", "message" }
            RegistrarPersonaResponse? response = null;
            if (!string.IsNullOrEmpty(jsonRespuesta))
            {
                using var doc = JsonDocument.Parse(jsonRespuesta);
                var root = doc.RootElement;
                if (root.TryGetProperty("data", out var dataElement))
                {
                    response = JsonSerializer.Deserialize<RegistrarPersonaResponse>(dataElement.GetRawText(), _jsonOptions);
                }
                else
                {
                    response = JsonSerializer.Deserialize<RegistrarPersonaResponse>(jsonRespuesta, _jsonOptions);
                }
            }

            _loggerEventGrid.Info(
                "Persona registrada exitosamente",
                new Dictionary<string, string>
                {
                    { "ContractId", response?.ContractId?.ToString() ?? "N/A" },
                    { "Certificado", response?.NumeroCertificado ?? "N/A" }
                });

            return new RegistrarPersonaResultado(
                Exitoso: true,
                Data: response
            );
        }
        catch (AutoMapper.AutoMapperMappingException mapperEx)
        {
            var mensajeError = $"Error al mapear datos para Affinity: {mapperEx.Message}";
            _loggerEventGrid.Error(
                "Error de AutoMapper al registrar persona en Affinity",
                mapperEx,
                new Dictionary<string, string> { { "Identificacion", request.Identificacion } });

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
            _loggerEventGrid.Error(
                "Error al registrar persona en Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { "Identificacion", request.Identificacion },
                    { "TipoExcepcion", ex.GetType().Name },
                    { "Mensaje", ex.Message }
                });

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

