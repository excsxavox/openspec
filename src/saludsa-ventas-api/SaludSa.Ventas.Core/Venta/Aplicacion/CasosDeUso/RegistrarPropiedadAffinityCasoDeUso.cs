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
/// Caso de uso para registrar una propiedad/venta en Affinity
/// Llama al endpoint de Affinity: POST /api/sales/property
/// </summary>
public class RegistrarPropiedadAffinityCasoDeUso : IRegistrarPropiedadAffinityCasoDeUso
{
    private readonly IServicioVentaAffinity _servicioVentaAffinity;
    private readonly IDocumentoRepositorio _documentoRepositorio;
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IActualizarNumeroCertificadoReportesServicio _actualizarNumeroCertificadoServicio;
    private readonly ILogger<RegistrarPropiedadAffinityCasoDeUso> _logger;

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = null, // No usar policy, solo [JsonPropertyName] attributes
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    public RegistrarPropiedadAffinityCasoDeUso(
        IServicioVentaAffinity servicioVentaAffinity,
        IDocumentoRepositorio documentoRepositorio,
        IVentaRepositorio ventaRepositorio,
        IActualizarNumeroCertificadoReportesServicio actualizarNumeroCertificadoServicio,
        ILogger<RegistrarPropiedadAffinityCasoDeUso> logger)
    {
        _servicioVentaAffinity = servicioVentaAffinity;
        _documentoRepositorio = documentoRepositorio;
        _ventaRepositorio = ventaRepositorio;
        _actualizarNumeroCertificadoServicio = actualizarNumeroCertificadoServicio;
        _logger = logger;
    }

    public async Task<RegistrarPropiedadAffinityResultado> EjecutarAsync(
        RegistrarPropiedadAffinityRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                var identificacion = request.Identificacion;
                _logger.LogInformation(
                    "Registrando propiedad en Affinity - Identificación: {Identificacion}",
                    identificacion);
            }

            // Transformar request frontend -> Affinity
            var affinityRequest = MapearAAffinityRequest(request);

            // Serializar el request para Affinity
            var jsonBody = JsonSerializer.Serialize(affinityRequest, _jsonOptions);

            // Llamar a Affinity
            var (exitoso, jsonRespuesta, mensajeError) = await _servicioVentaAffinity.RegistrarPropiedadAsync(
                jsonBody,
                cancellationToken);

            if (!exitoso)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    var errorMsg = mensajeError;
                    _logger.LogWarning(
                        "Error al registrar propiedad en Affinity: {Error}",
                        errorMsg);
                }

                return new RegistrarPropiedadAffinityResultado(
                    Exitoso: false,
                    MensajeError: mensajeError ?? "Error al registrar propiedad en Affinity"
                );
            }

            // Deserializar respuesta
            var response = !string.IsNullOrEmpty(jsonRespuesta)
                ? JsonSerializer.Deserialize<RegistrarPropiedadAffinityResponse>(jsonRespuesta, _jsonOptions)
                : null;

            if (_logger.IsEnabled(LogLevel.Information))
            {
                var contratoId = response?.ContratoId;
                var certificado = response?.NumeroCertificado;
                _logger.LogInformation(
                    "Propiedad registrada exitosamente - ContratoId: {ContratoId}, Certificado: {Certificado}",
                    contratoId, certificado);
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

            return new RegistrarPropiedadAffinityResultado(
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
                    "Error al registrar propiedad en Affinity para identificación: {Identificacion}",
                    identificacion);
            }

            return new RegistrarPropiedadAffinityResultado(
                Exitoso: false,
                MensajeError: "Error interno al procesar la solicitud",
                Errores: new List<string> { ex.Message }
            );
        }
    }

    private static AffinityPropiedadRequest MapearAAffinityRequest(RegistrarPropiedadAffinityRequest request)
    {
        var affinityRequest = new AffinityPropiedadRequest
        {
            IdentificationType = TipoIdentificacionMapper.ObtenerCodigo(request.TipoIdentificacionId),
            Identification = request.Identificacion,
            Firstname = request.Nombre,
            Lastname = request.Apellido,
            Birthdate = request.FechaNacimiento,
            SellerId = request.VendedorId,
            DetailPlanId = request.DetallePlanId,
            ProvinceId = request.ProvinciaId,
            CityId = request.CiudadId,
            AccountTypeId = request.TipoCuentaId,
            HasContentCoverage = request.TieneCoberturaContenido,
            HasStructureCoverage = request.TieneCoberturaEstructura,
            StructureId = request.EstructuraId,
            BusinessName = request.NombreNegocio,
            Address = request.Direccion,
            Email = request.Email,
            AccountOnlineId = request.CuentaOnlineId,
            YearConstruction = request.AnoConstruccion,
            FloorNumber = request.NumeroPisos,
            MainStreet = request.CallesPrincipales,
            Numbering = request.Numeracion,
            Telephones = new List<AffinityTelephoneRequest>
            {
                new AffinityTelephoneRequest(request.TipoTelefonoId ?? 1, request.Telefono)
            }
        };

        // Mapear facturación si existe
        if (request.Facturacion != null)
        {
            affinityRequest.SaleBilling = new AffinityBillingRequest
            {
                IdentificationType = TipoIdentificacionMapper.ObtenerCodigo(request.Facturacion.TipoIdentificacionId),
                Identification = request.Facturacion.Identificacion,
                Firstname = request.Facturacion.Nombre,
                Lastname = request.Facturacion.Apellido,
                CityId = request.Facturacion.CiudadId,
                Address = request.Facturacion.Direccion,
                Email = request.Facturacion.Email,
                ProvincePhoneId = request.Facturacion.ProvinciaTelefonoId,
                Phone = request.Facturacion.Telefono
            };
        }

        // Mapear sucursales si existen
        if (request.Sucursales != null && request.Sucursales.Count > 0)
        {
            affinityRequest.SaleSubsidiary = request.Sucursales.Select(s => new AffinitySubsidiaryRequest
            {
                CityId = s.CiudadId,
                Address = s.Direccion,
                ContentPercentage = s.PorcentajeContenido,
                StructurePercentage = s.PorcentajeEstructura,
                MainStreet = s.CallePrincipal,
                Numbering = s.Numeracion,
                SecondaryStreet = s.CalleSecundaria,
                Sector = s.Sector,
                AdditionalInformation = s.InformacionAdicional,
                StructurePartMaterial = s.MaterialesEstructura
            }).ToList();
        }

        return affinityRequest;
    }

    /// <summary>
    /// Guarda el documento en Ventas.Documentos después de recibir el certificate_number de Affinity
    /// </summary>
    private async Task GuardarDocumentoDesdeAffinityAsync(
        Guid idVentas,
        string numeroCertificado,
        RegistrarPropiedadAffinityRequest request,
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

