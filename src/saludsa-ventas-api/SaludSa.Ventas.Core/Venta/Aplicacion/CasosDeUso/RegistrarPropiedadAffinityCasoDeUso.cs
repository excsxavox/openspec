using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Nucleo.Venta.Aplicacion.Contratos;
using SaludSa.Ventas.Nucleo.Venta.Aplicacion.Puertos;
using SaludSa.Ventas.Nucleo.Venta.Dominio.Servicios;
using System.Text.Json;

namespace SaludSa.Ventas.Nucleo.Venta.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para registrar una propiedad/venta en Affinity
/// Llama al endpoint de Affinity: POST /api/sales/property
/// Solo consulta a Affinity y retorna la respuesta sin guardar en BD
/// </summary>
public class RegistrarPropiedadAffinityCasoDeUso : IRegistrarPropiedadAffinityCasoDeUso
{
    private readonly IServicioVentaAffinity _servicioVentaAffinity;
    private readonly ILogger<RegistrarPropiedadAffinityCasoDeUso> _logger;

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = null, // No usar policy, solo [JsonPropertyName] attributes
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    public RegistrarPropiedadAffinityCasoDeUso(
        IServicioVentaAffinity servicioVentaAffinity,
        ILogger<RegistrarPropiedadAffinityCasoDeUso> logger)
    {
        _servicioVentaAffinity = servicioVentaAffinity;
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
                    "Propiedad registrada exitosamente en Affinity - ContratoId: {ContratoId}, Certificado: {Certificado}",
                    contratoId, certificado);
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
}

