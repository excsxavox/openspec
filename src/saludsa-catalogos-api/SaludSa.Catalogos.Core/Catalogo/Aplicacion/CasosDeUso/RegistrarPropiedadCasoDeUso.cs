using AutoMapper;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using AffinityPropiedadRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinityPropiedadRequest;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using System.Collections.Generic;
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
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IMapper _mapper;

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = null, // No usar policy, solo [JsonPropertyName] attributes
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    public RegistrarPropiedadCasoDeUso(
        IServicioAffinityCliente affinityCliente,
        ILoggerPort loggerEventGrid,
        IMapper mapper)
    {
        _affinityCliente = affinityCliente;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _mapper = mapper;
    }

    public async Task<RegistrarPropiedadResultado> EjecutarAsync(
        RegistrarPropiedadRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info(
                "Registrando propiedad en Affinity",
                new Dictionary<string, string> { { "Identificacion", request.Identificacion } });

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
                var mensajeCompleto = mensajeError ?? "Error al registrar propiedad en Affinity";
                if (!string.IsNullOrWhiteSpace(jsonRespuesta))
                {
                    var respuestaTruncada = jsonRespuesta.Length > 500 ? string.Concat(jsonRespuesta.AsSpan(0, 500), "...".AsSpan()) : jsonRespuesta;
                    mensajeCompleto = $"{mensajeCompleto} | RespuestaAffinity: {respuestaTruncada}";
                }

                _loggerEventGrid.Warning(
                    "Error al registrar propiedad en Affinity",
                    new Dictionary<string, string> { { "Error", mensajeCompleto } });

                return new RegistrarPropiedadResultado(
                    Exitoso: false,
                    MensajeError: mensajeCompleto,
                    JsonRespuesta: jsonRespuesta,
                    Errores: new List<string> { mensajeError ?? "N/A" }
                );
            }

            // Deserializar respuesta (Affinity devuelve snake_case)
            var response = !string.IsNullOrEmpty(jsonRespuesta)
                ? JsonSerializer.Deserialize<RegistrarPropiedadResponse>(jsonRespuesta, _jsonOptions)
                : null;

            _loggerEventGrid.Info(
                "Propiedad registrada exitosamente",
                new Dictionary<string, string>
                {
                    { "ContractId", response?.ContractId?.ToString() ?? "N/A" },
                    { "Certificado", response?.NumeroCertificado ?? "N/A" }
                });

            return new RegistrarPropiedadResultado(
                Exitoso: true,
                Data: response
            );
        }
        catch (Exception ex)
        {
            var mensajeConDetalle = $"Error interno al procesar la solicitud: {ex.Message}";
            if (ex.InnerException != null)
                mensajeConDetalle += $" | Inner: {ex.InnerException.Message}";

            _loggerEventGrid.Error(
                "Error al registrar propiedad en Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { "Identificacion", request.Identificacion },
                    { "Mensaje", ex.Message }
                });

            return new RegistrarPropiedadResultado(
                Exitoso: false,
                MensajeError: mensajeConDetalle,
                Errores: new List<string> { ex.Message }
            );
        }
    }
}

