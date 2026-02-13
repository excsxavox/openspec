using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Nucleo.Venta.Aplicacion.Contratos;
using SaludSa.Ventas.Nucleo.Venta.Aplicacion.Puertos;
using SaludSa.Ventas.Nucleo.Venta.Dominio.Servicios;
using System.Text.Json;
using AffinityPropiedadRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinityPropiedadRequest;
using AffinityAccountRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinityAccountRequest;
using AffinityTelephoneRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinityTelephoneRequest;
using AffinityBillingRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinityBillingRequest;
using AffinitySubsidiaryRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinitySubsidiaryRequest;

namespace SaludSa.Ventas.Nucleo.Venta.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para registrar una propiedad/venta en Affinity
/// Llama al endpoint de Affinity: POST /api/sales/property
/// Solo consulta a Affinity y retorna la respuesta sin guardar en BD
/// </summary>
public class RegistrarPropiedadAffinityCasoDeUso : IRegistrarPropiedadAffinityCasoDeUso
{
    private readonly IServicioVentaAffinity _servicioVentaAffinity;
    private readonly ILoggerPort _loggerEventGrid;

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = null, // No usar policy, solo [JsonPropertyName] attributes
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    public RegistrarPropiedadAffinityCasoDeUso(
        IServicioVentaAffinity servicioVentaAffinity,
        ILoggerPort loggerEventGrid)
    {
        _servicioVentaAffinity = servicioVentaAffinity ?? throw new ArgumentNullException(nameof(servicioVentaAffinity));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<RegistrarPropiedadAffinityResultado> EjecutarAsync(
        RegistrarPropiedadAffinityRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info(
                "Registrando propiedad en Affinity",
                new Dictionary<string, string> { { "Identificacion", request.Identificacion } });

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
                _loggerEventGrid.Warning(
                    "Error al registrar propiedad en Affinity",
                    new Dictionary<string, string> { { "Error", mensajeError ?? "N/A" } });

                return new RegistrarPropiedadAffinityResultado(
                    Exitoso: false,
                    MensajeError: mensajeError ?? "Error al registrar propiedad en Affinity"
                );
            }

            // Deserializar respuesta
            var response = !string.IsNullOrEmpty(jsonRespuesta)
                ? JsonSerializer.Deserialize<RegistrarPropiedadAffinityResponse>(jsonRespuesta, _jsonOptions)
                : null;

            _loggerEventGrid.Info(
                "Propiedad registrada exitosamente en Affinity",
                new Dictionary<string, string>
                {
                    { "ContratoId", response?.ContratoId?.ToString() ?? "N/A" },
                    { "Certificado", response?.NumeroCertificado ?? "N/A" }
                });

            return new RegistrarPropiedadAffinityResultado(
                Exitoso: true,
                Data: response
            );
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al registrar propiedad en Affinity",
                ex,
                new Dictionary<string, string> { { "Identificacion", request.Identificacion } });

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
            IdentificationType = request.CodigoIdentificacion,
            Identification = request.Identificacion,
            Firstname = request.Nombre,
            Lastname = request.Apellido,
            Birthdate = request.FechaNacimiento,
            SellerId = request.VendedorId,
            DetailPlanId = request.DetallePlanId,
            ProvinceId = request.ProvinciaId,
            CityId = request.CiudadId,
            Account = null, // Account will be set separately if NumeroCuenta is available
            HasContentCoverage = request.TieneCoberturaContenido,
            HasStructureCoverage = request.TieneCoberturaEstructura,
            StructureId = request.EstructuraId,
            BusinessName = request.NombreNegocio,
            Address = request.Direccion,
            Email = request.Email,
            YearConstruction = request.AnoConstruccion,
            FloorNumber = request.NumeroPisos,
            MainStreet = request.CallesPrincipales,
            Numbering = request.Numeracion,
            Telephones = new List<AffinityTelephoneRequest>
            {
                new AffinityTelephoneRequest(request.TipoTelefonoId, request.Telefono)
            }
        };

        // Mapear facturación si existe
        if (request.Facturacion != null)
        {
            affinityRequest.SaleBilling = new AffinityBillingRequest
            {
                IdentificationType = request.Facturacion.CodigoIdentificacion,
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

