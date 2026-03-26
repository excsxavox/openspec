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
using AffinityLegalRepresentativeRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinityLegalRepresentativeRequest;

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

    /// <summary>
    /// Inicializa el caso de uso de registro de propiedad en Affinity
    /// </summary>
    /// <param name="servicioVentaAffinity">Servicio que realiza la llamada HTTP a Affinity</param>
    /// <param name="loggerEventGrid">Logger para eventos y errores</param>
    public RegistrarPropiedadAffinityCasoDeUso(
        IServicioVentaAffinity servicioVentaAffinity,
        ILoggerPort loggerEventGrid)
    {
        _servicioVentaAffinity = servicioVentaAffinity ?? throw new ArgumentNullException(nameof(servicioVentaAffinity));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta el registro de una propiedad/venta en Affinity (POST /api/sales/property)
    /// </summary>
    /// <param name="request">Datos de la propiedad y del contratista para enviar a Affinity</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado con éxito o mensaje de error y datos del contrato si aplica</returns>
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
                    { "ContractId", response?.ContractId?.ToString() ?? "N/A" },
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

    /// <summary>
    /// Convierte el request del frontend al DTO que espera la API de Affinity (sales/property)
    /// </summary>
    /// <param name="request">Solicitud con datos del contratista, facturación y sucursales</param>
    /// <returns>Solicitud lista para serializar y enviar a Affinity</returns>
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
            Account = request.TipoCuentaId.HasValue && !string.IsNullOrWhiteSpace(request.NumeroCuenta)
                ? new AffinityAccountRequest
                {
                    AccountTypeId = request.TipoCuentaId.Value,
                    AccountNumber = request.NumeroCuenta!
                }
                : null,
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
            Telephones = string.IsNullOrWhiteSpace(request.Telefono)
                ? new List<AffinityTelephoneRequest>()
                : new List<AffinityTelephoneRequest>
                {
                    new AffinityTelephoneRequest(request.TipoTelefonoId, request.Telefono)
                },
            // legal_representative siempre con los mismos datos del contratista
            LegalRepresentative = new AffinityLegalRepresentativeRequest
            {
                Identification = request.Identificacion,
                Firstname = request.Nombre,
                Lastname = request.Apellido,
                Email = request.Email
            }
        };

        // sale_billing siempre se envía: si hay Facturacion se usa; si no, los mismos datos del contratista
        affinityRequest.SaleBilling = request.Facturacion != null
            ? new AffinityBillingRequest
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
            }
            : new AffinityBillingRequest
            {
                IdentificationType = request.CodigoIdentificacion,
                Identification = request.Identificacion,
                Firstname = request.Nombre,
                Lastname = request.Apellido,
                CityId = request.CiudadId,
                Address = request.Direccion,
                Email = request.Email,
                ProvincePhoneId = null,
                Phone = request.Telefono
            };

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

