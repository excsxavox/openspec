using AutoMapper;
using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using System.Text.Json;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para registrar una propiedad/venta en Affinity
/// Llama al endpoint de Affinity: POST /sales/property
/// (El BaseAddress ya incluye /api, por lo que el endpoint es relativo sin /api)
/// </summary>
public class RegistrarPropiedadCasoDeUso : IRegistrarPropiedadCasoDeUso
{
    private readonly IServicioAffinityCliente _affinityCliente;
    private readonly ILogger<RegistrarPropiedadCasoDeUso> _logger;
    private readonly IMapper _mapper;

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = null, // No usar policy, solo [JsonPropertyName] attributes
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    public RegistrarPropiedadCasoDeUso(
        IServicioAffinityCliente affinityCliente,
        ILogger<RegistrarPropiedadCasoDeUso> logger,
        IMapper mapper)
    {
        _affinityCliente = affinityCliente;
        _logger = logger;
        _mapper = mapper;
    }

    public async Task<RegistrarPropiedadResultado> EjecutarAsync(
        RegistrarPropiedadRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Registrando propiedad en Affinity - Identificación: {Identificacion}",
                    request.Identificacion);
            }

            // Transformar request frontend -> Affinity usando AutoMapper
            var affinityRequest = _mapper.Map<AffinityPropiedadRequest>(request);

            // Serializar el request con snake_case para Affinity
            var jsonBody = JsonSerializer.Serialize(affinityRequest, _jsonOptions);

            // Llamar a Affinity
            // Nota: El BaseAddress ya incluye /api, por lo que el endpoint debe ser /sales/property (sin /api)
            var (exitoso, jsonRespuesta, mensajeError) = await _affinityCliente.EnviarPostAsync(
                "/sales/property",
                jsonBody,
                cancellationToken);

            if (!exitoso)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning(
                        "Error al registrar propiedad en Affinity: {Error}",
                        mensajeError);
                }

                return new RegistrarPropiedadResultado(
                    Exitoso: false,
                    MensajeError: mensajeError ?? "Error al registrar propiedad en Affinity",
                    JsonRespuesta: jsonRespuesta  // Incluir el contenido completo de la respuesta para errores
                );
            }

            // Deserializar respuesta (Affinity devuelve snake_case)
            var response = !string.IsNullOrEmpty(jsonRespuesta)
                ? JsonSerializer.Deserialize<RegistrarPropiedadResponse>(jsonRespuesta, _jsonOptions)
                : null;

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Propiedad registrada exitosamente - ContratoId: {ContratoId}, Certificado: {Certificado}",
                    response?.ContratoId, response?.NumeroCertificado);
            }

            return new RegistrarPropiedadResultado(
                Exitoso: true,
                Data: response
            );
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex,
                    "Error al registrar propiedad en Affinity para identificación: {Identificacion}",
                    request.Identificacion);
            }

            return new RegistrarPropiedadResultado(
                Exitoso: false,
                MensajeError: "Error interno al procesar la solicitud",
                Errores: new List<string> { ex.Message }
            );
        }
    }
}

