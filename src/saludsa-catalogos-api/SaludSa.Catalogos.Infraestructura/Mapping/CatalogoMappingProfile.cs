using AutoMapper;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using Entidades = SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;
using SaludSa.Compartido.Utilities.Mapping;
using System.Text.Json;
using AffinityPersonaRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinityPersonaRequest;
using AffinityPhoneRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinityPhoneRequest;
using AffinityHolderRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinityHolderRequest;
using AffinityPropiedadRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinityPropiedadRequest;
using AffinityAccountRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinityAccountRequest;
using AffinityTelephoneRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinityTelephoneRequest;
using AffinityBillingRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinityBillingRequest;
using AffinitySubsidiaryRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinitySubsidiaryRequest;
using AffinityLegalRepresentativeRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinityLegalRepresentativeRequest;

namespace SaludSa.Catalogos.Infraestructura.Mapping;

/// <summary>
/// Perfil de AutoMapper para Catálogos
/// Configura el mapeo automático entre entidades de dominio y DTOs
/// </summary>
public class CatalogoMappingProfile : Profile
{
    public CatalogoMappingProfile()
    {
        // Mapeo: Catalogo → CatalogoDto
        CreateMap<Entidades.Catalogo, CatalogoDto>()
            .AutoMapDateTimeToString()
            .IgnoreNonMatchingProperties();

        // Mapeo: CatalogoDetalle → CatalogoDetalleDto
        CreateMap<Entidades.CatalogoDetalle, CatalogoDetalleDto>()
            .AutoMapDateTimeToString()
            .IgnoreNonMatchingProperties();

        // Mapeo: JsonElement → GrupoProductoDto (desde datos de Affinity)
        CreateMap<JsonElement, GrupoProductoDto>()
            .ConvertUsing<ConvertidorJsonElementAGrupoProductoDto>();

        // Mapeo: JsonElement → ProductoDto (desde datos de Affinity)
        CreateMap<JsonElement, ProductoDto>()
            .ConvertUsing<ConvertidorJsonElementAProductoDto>();

        // Mapeo: JsonElement → PlanDto (desde datos de Affinity)
        CreateMap<JsonElement, PlanDto>()
            .ConvertUsing<ConvertidorJsonElementAPlanDto>();

        // ===== Mapeos para Affinity Ventas =====
        
        // Frontend Request → Affinity Request (Persona)
        CreateMap<RegistrarPersonaRequest, AffinityPersonaRequest>()
            .ForMember(dest => dest.IdentificationType, opt => opt.MapFrom(src => src.CodigoIdentificacion))
            .ForMember(dest => dest.Identification, opt => opt.MapFrom(src => src.Identificacion))
            .ForMember(dest => dest.Firstname, opt => opt.MapFrom(src => src.Nombre))
            .ForMember(dest => dest.Lastname, opt => opt.MapFrom(src => src.Apellido))
            .ForMember(dest => dest.GenderId, opt => opt.MapFrom(src => src.GeneroId))
            .ForMember(dest => dest.Birthdate, opt => opt.MapFrom(src => src.FechaNacimiento))
            .ForMember(dest => dest.ProvinceId, opt => opt.MapFrom(src => src.ProvinciaId))
            .ForMember(dest => dest.SellerId, opt => opt.MapFrom(src => src.VendedorId))
            .ForMember(dest => dest.ZoningId, opt => opt.MapFrom(src => src.ZonificacionId))
            .ForMember(dest => dest.CityId, opt => opt.MapFrom(src => src.CiudadId))
            .ForMember(dest => dest.Address, opt => opt.MapFrom(src => src.Direccion))
            .ForMember(dest => dest.Phones, opt => opt.MapFrom(src => CrearListaTelefonos(src.Telefono, src.TipoTelefonoAcronimo)))
            .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.Email))
            .ForMember(dest => dest.DetailPlanId, opt => opt.MapFrom(src => src.DetallePlanId))
            .ForMember(dest => dest.AccountTypeId, opt => opt.MapFrom(src => src.TipoCuentaId))
            .ForMember(dest => dest.AccountNumber, opt => opt.MapFrom(src => src.NumeroCuenta))
            .ForMember(dest => dest.HasDigitalAcceptance, opt => opt.MapFrom(src => src.AceptacionDigital))
            .ForMember(dest => dest.Holder, opt => opt.MapFrom(src => src.Titular));

        // Titular frontend → Holder Affinity
        CreateMap<TitularRequest, AffinityHolderRequest>()
            .ForMember(dest => dest.IdentificationType, opt => opt.MapFrom(src => src.CodigoIdentificacion))
            .ForMember(dest => dest.Identification, opt => opt.MapFrom(src => src.Identificacion))
            .ForMember(dest => dest.Firstname, opt => opt.MapFrom(src => src.Nombre))
            .ForMember(dest => dest.Lastname, opt => opt.MapFrom(src => src.Apellido))
            .ForMember(dest => dest.GenderId, opt => opt.MapFrom(src => src.GeneroId))
            .ForMember(dest => dest.Birthdate, opt => opt.MapFrom(src => src.FechaNacimiento))
            .ForMember(dest => dest.ProvinceId, opt => opt.MapFrom(src => src.ProvinciaId))
            .ForMember(dest => dest.CityId, opt => opt.MapFrom(src => src.CiudadId))
            .ForMember(dest => dest.Address, opt => opt.MapFrom(src => src.Direccion))
            .ForMember(dest => dest.Phones, opt => opt.MapFrom(src => CrearListaTelefonos(src.Telefono, src.TipoTelefonoAcronimo)))
            .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.Email));

        // Frontend Request → Affinity Request (Propiedad)
        CreateMap<RegistrarPropiedadRequest, AffinityPropiedadRequest>()
            .ForMember(dest => dest.IdentificationType, opt => opt.MapFrom(src => src.CodigoIdentificacion))
            .ForMember(dest => dest.Identification, opt => opt.MapFrom(src => src.Identificacion))
            .ForMember(dest => dest.Firstname, opt => opt.MapFrom(src => src.Nombre))
            .ForMember(dest => dest.Lastname, opt => opt.MapFrom(src => src.Apellido))
            .ForMember(dest => dest.Birthdate, opt => opt.MapFrom(src => src.FechaNacimiento))
            .ForMember(dest => dest.SellerId, opt => opt.MapFrom(src => src.VendedorId))
            .ForMember(dest => dest.DetailPlanId, opt => opt.MapFrom(src => src.DetallePlanId))
            .ForMember(dest => dest.ProvinceId, opt => opt.MapFrom(src => src.ProvinciaId))
            .ForMember(dest => dest.CityId, opt => opt.MapFrom(src => src.CiudadId))
            .ForMember(dest => dest.Account, opt => opt.MapFrom(src =>
                src.TipoCuentaId.HasValue && !string.IsNullOrWhiteSpace(src.NumeroCuenta)
                    ? new AffinityAccountRequest
                    {
                        AccountTypeId = src.TipoCuentaId!.Value,
                        AccountNumber = src.NumeroCuenta!
                    }
                    : null))
            .ForMember(dest => dest.HasContentCoverage, opt => opt.MapFrom(src => src.TieneCoberturaContenido))
            .ForMember(dest => dest.HasStructureCoverage, opt => opt.MapFrom(src => src.TieneCoberturaEstructura))
            .ForMember(dest => dest.StructureId, opt => opt.MapFrom(src => src.EstructuraId))
            .ForMember(dest => dest.BusinessName, opt => opt.MapFrom(src => src.NombreNegocio))
            .ForMember(dest => dest.Address, opt => opt.MapFrom(src => src.Direccion))
            .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.Email))
            .ForMember(dest => dest.YearConstruction, opt => opt.MapFrom(src => src.AnoConstruccion))
            .ForMember(dest => dest.FloorNumber, opt => opt.MapFrom(src => src.NumeroPisos))
            .ForMember(dest => dest.Telephones, opt => opt.MapFrom(src => CrearListaTelefonosProperty(src.Telefono, src.TipoTelefonoId)))
            .ForMember(dest => dest.MainStreet, opt => opt.MapFrom(src => src.CallesPrincipales))
            .ForMember(dest => dest.Numbering, opt => opt.MapFrom(src => src.Numeracion))
            .ForMember(dest => dest.LegalRepresentative, opt => opt.MapFrom(src => new AffinityLegalRepresentativeRequest
            {
                Identification = src.Identificacion,
                Firstname = src.Nombre,
                Lastname = src.Apellido,
                Email = src.Email
            }))
            .ForMember(dest => dest.SaleBilling, opt => opt.MapFrom(src => src.Facturacion))
            .ForMember(dest => dest.SaleSubsidiary, opt => opt.MapFrom(src => src.Sucursales ?? new List<SucursalRequest>()));

        // Facturación frontend → Affinity
        CreateMap<FacturacionRequest, AffinityBillingRequest>()
            .ForMember(dest => dest.IdentificationType, opt => opt.MapFrom(src => src.CodigoIdentificacion))
            .ForMember(dest => dest.Identification, opt => opt.MapFrom(src => src.Identificacion))
            .ForMember(dest => dest.Firstname, opt => opt.MapFrom(src => src.Nombre))
            .ForMember(dest => dest.Lastname, opt => opt.MapFrom(src => src.Apellido))
            .ForMember(dest => dest.CityId, opt => opt.MapFrom(src => src.CiudadId))
            .ForMember(dest => dest.Address, opt => opt.MapFrom(src => src.Direccion))
            .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.Email))
            .ForMember(dest => dest.ProvincePhoneId, opt => opt.MapFrom(src => src.ProvinciaTelefonoId))
            .ForMember(dest => dest.Phone, opt => opt.MapFrom(src => src.Telefono));

        // Sucursal frontend → Affinity
        CreateMap<SucursalRequest, AffinitySubsidiaryRequest>()
            .ForMember(dest => dest.CityId, opt => opt.MapFrom(src => src.CiudadId))
            .ForMember(dest => dest.Address, opt => opt.MapFrom(src => src.Direccion))
            .ForMember(dest => dest.ContentPercentage, opt => opt.MapFrom(src => src.PorcentajeContenido))
            .ForMember(dest => dest.StructurePercentage, opt => opt.MapFrom(src => src.PorcentajeEstructura))
            .ForMember(dest => dest.MainStreet, opt => opt.MapFrom(src => src.CallePrincipal))
            .ForMember(dest => dest.Numbering, opt => opt.MapFrom(src => src.Numeracion))
            .ForMember(dest => dest.SecondaryStreet, opt => opt.MapFrom(src => src.CalleSecundaria))
            .ForMember(dest => dest.Sector, opt => opt.MapFrom(src => src.Sector))
            .ForMember(dest => dest.AdditionalInformation, opt => opt.MapFrom(src => src.InformacionAdicional))
            .ForMember(dest => dest.StructurePartMaterial, opt => opt.MapFrom(src => src.MaterialesEstructura));
    }

    private static List<AffinityPhoneRequest> CrearListaTelefonos(string telefono, string tipoTelefonoAcronimo)
    {
        if (string.IsNullOrWhiteSpace(telefono))
            return new List<AffinityPhoneRequest>();

        return new List<AffinityPhoneRequest>
        {
            new AffinityPhoneRequest(tipoTelefonoAcronimo, telefono)
        };
    }

    private static List<AffinityTelephoneRequest> CrearListaTelefonosProperty(string telefono, int tipoTelefonoId)
    {
        if (string.IsNullOrWhiteSpace(telefono))
            return new List<AffinityTelephoneRequest>();

        return new List<AffinityTelephoneRequest>
        {
            new AffinityTelephoneRequest(tipoTelefonoId, telefono)
        };
    }
}
