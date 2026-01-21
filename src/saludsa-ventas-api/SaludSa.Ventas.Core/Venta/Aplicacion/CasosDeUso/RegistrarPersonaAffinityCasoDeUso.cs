using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Nucleo.Venta.Aplicacion.Contratos;
using SaludSa.Ventas.Nucleo.Venta.Aplicacion.Puertos;
using SaludSa.Ventas.Nucleo.Venta.Dominio.Servicios;
using System.Text.Json;

namespace SaludSa.Ventas.Nucleo.Venta.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para registrar una persona/venta en Affinity
/// Llama al endpoint de Affinity: POST /api/sales/person
/// </summary>
public class RegistrarPersonaAffinityCasoDeUso : IRegistrarPersonaAffinityCasoDeUso
{
    private readonly IServicioVentaAffinity _servicioVentaAffinity;
    private readonly IDocumentoRepositorio _documentoRepositorio;
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IActualizarNumeroCertificadoReportesServicio _actualizarNumeroCertificadoServicio;
    private readonly ILogger<RegistrarPersonaAffinityCasoDeUso> _logger;

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = null, // No usar policy, solo [JsonPropertyName] attributes
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    public RegistrarPersonaAffinityCasoDeUso(
        IServicioVentaAffinity servicioVentaAffinity,
        IDocumentoRepositorio documentoRepositorio,
        IVentaRepositorio ventaRepositorio,
        IActualizarNumeroCertificadoReportesServicio actualizarNumeroCertificadoServicio,
        ILogger<RegistrarPersonaAffinityCasoDeUso> logger)
    {
        _servicioVentaAffinity = servicioVentaAffinity;
        _documentoRepositorio = documentoRepositorio;
        _ventaRepositorio = ventaRepositorio;
        _actualizarNumeroCertificadoServicio = actualizarNumeroCertificadoServicio;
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
                    "Persona registrada exitosamente - VentaId: {VentaId}, Certificado: {Certificado}",
                    ventaId, certificado);
            }

            // Guardar el certificate_number en Ventas.Documentos si se proporcionó IdVentas y el certificado
            if (response != null && 
                !string.IsNullOrWhiteSpace(response.NumeroCertificado) &&
                request.IdVentas.HasValue &&
                request.IdVentas.Value != Guid.Empty)
            {
                await GuardarDocumentoDesdeAffinityAsync(
                    request.IdVentas.Value,
                    response.NumeroCertificado,
                    cancellationToken);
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

    /// <summary>
    /// Guarda el documento en Ventas.Documentos después de recibir el certificate_number de Affinity
    /// </summary>
    private async Task GuardarDocumentoDesdeAffinityAsync(
        Guid idVentas,
        string numeroCertificado,
        RegistrarPersonaAffinityRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            // Validar que la venta exista
            var venta = await _ventaRepositorio.ObtenerPorIdAsync(idVentas, cancellationToken);
            if (venta == null)
            {
                _logger.LogWarning("No se encontró la venta con ID {IdVentas} para guardar el documento", idVentas);
                return;
            }

            // Validar campos mínimos requeridos
            if (string.IsNullOrWhiteSpace(request.IdCatTipoDocumento) ||
                string.IsNullOrWhiteSpace(request.Repositorio) ||
                string.IsNullOrWhiteSpace(request.NombreArchivo) ||
                string.IsNullOrWhiteSpace(request.Extension) ||
                !request.Tamanio.HasValue ||
                request.Tamanio.Value <= 0 ||
                string.IsNullOrWhiteSpace(request.IdCatEstadoDocumento) ||
                !request.IdGeneradoPorUsuario.HasValue)
            {
                _logger.LogWarning(
                    "Faltan campos requeridos para guardar el documento. IdVentas: {IdVentas}, Certificado: {Certificado}",
                    idVentas,
                    numeroCertificado);
                return;
            }

            // Crear el documento
            var documento = new Documento
            {
                IdDocumentos = Guid.NewGuid(),
                IdVentas = idVentas,
                IdCatTipoDocumento = request.IdCatTipoDocumento,
                NumeroCertificado = numeroCertificado,
                Repositorio = request.Repositorio,
                NombreArchivo = request.NombreArchivo,
                Extension = request.Extension,
                Tamanio = request.Tamanio.Value,
                IdCatEstadoDocumento = request.IdCatEstadoDocumento,
                IdGeneradoPorUsuario = request.IdGeneradoPorUsuario.Value,
                FechaGeneracion = request.FechaGeneracion ?? DateTime.UtcNow,
                ReferenciaExterna = request.ReferenciaExterna,
                Activo = true,
                FechaCreacion = DateTime.UtcNow,
                UsuarioCreacion = !string.IsNullOrWhiteSpace(request.UsuarioCreacion) 
                    ? request.UsuarioCreacion 
                    : "SISTEMA_AFFINITY"
            };

            // Guardar documento
            await _documentoRepositorio.CrearAsync(documento, cancellationToken);

            // Actualizar número de certificado en tablas de reportes
            try
            {
                await _actualizarNumeroCertificadoServicio.ActualizarNumeroCertificadoAsync(
                    idVentas,
                    numeroCertificado,
                    cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "No se pudo actualizar el número de certificado en tablas de reportes para venta {IdVentas}",
                    idVentas);
            }

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Documento guardado exitosamente para venta {IdVentas} con certificado {Certificado}",
                    idVentas,
                    numeroCertificado);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error al guardar documento desde Affinity para venta {IdVentas}",
                idVentas);
        }
    }
}

