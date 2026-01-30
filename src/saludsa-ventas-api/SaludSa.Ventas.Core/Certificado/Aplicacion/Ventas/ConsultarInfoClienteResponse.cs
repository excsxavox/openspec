using System.Collections.Generic;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Response con información completa del cliente
/// </summary>
public record ConsultarInfoClienteResponse
{
    public DatosGeneralesDto DatosGenerales { get; init; } = new();
    public DatosContactoDto DatosContacto { get; init; } = new();
    public DireccionDto DireccionDomicilio { get; init; } = new();
    public DireccionDto DireccionLaboral { get; init; } = new();
    public List<ClientePorSponsorDto> DatosPorSponsor { get; init; } = new();
    public List<SponsorConPlanesDto> Sponsors { get; init; } = new();
    public OpcionesSelectsDto? OpcionesSelects { get; init; }
}

/// <summary>
/// DTO con datos generales del cliente
/// </summary>
public record DatosGeneralesDto
{
    public string Nombres { get; init; } = string.Empty;
    public string Apellidos { get; init; } = string.Empty;
    public string IdProvincia { get; init; } = string.Empty;
    public string Provincia { get; init; } = string.Empty;
    public string IdCiudad { get; init; } = string.Empty;
    public string Ciudad { get; init; } = string.Empty;
    public string? Parroquia { get; init; }
    public string IdGenero { get; init; } = string.Empty;
    public string Genero { get; init; } = string.Empty;
    public string FechaNacimiento { get; init; } = string.Empty;
    public string IdEstadoCivil { get; init; } = string.Empty;
    public string EstadoCivil { get; init; } = string.Empty;
    public string Identificacion { get; init; } = string.Empty;
    public string FechaFallecimiento { get; init; } = string.Empty;
    public string IdPaisOrigen { get; init; } = string.Empty;
    public string PaisOrigen { get; init; } = string.Empty;
    public string NumeroHijos { get; init; } = "0";
}

/// <summary>
/// DTO con datos de contacto
/// </summary>
public record DatosContactoDto
{
    public List<ContactoInfoDto> Contactos { get; init; } = new();
}

/// <summary>
/// DTO de contacto para información del cliente
/// </summary>
public record ContactoInfoDto
{
    public string Id { get; init; } = string.Empty;
    public string TipoContacto { get; init; } = string.Empty;
    public string TipoTelefono { get; init; } = string.Empty;
    public string Numero { get; init; } = string.Empty;
}

/// <summary>
/// DTO de dirección
/// </summary>
public record DireccionDto
{
    public string CallePrincipal { get; init; } = string.Empty;
    public string CalleSecundaria { get; init; } = string.Empty;
    public string NumeroCasa { get; init; } = string.Empty;
    public string Sector { get; init; } = string.Empty;
    public string Referencia { get; init; } = string.Empty;
}

/// <summary>
/// DTO con opciones de selects (catálogos)
/// </summary>
public record OpcionesSelectsDto
{
    public List<OpcionSelectDto> Provincias { get; init; } = new();
    public List<OpcionSelectDto> Ciudades { get; init; } = new();
    public List<OpcionSelectDto> Parroquias { get; init; } = new();
    public List<OpcionSelectDto> Generos { get; init; } = new();
    public List<OpcionSelectDto> EstadosCiviles { get; init; } = new();
    public List<OpcionSelectDto> Paises { get; init; } = new();
    public List<OpcionSelectDto> TiposContacto { get; init; } = new();
    public List<OpcionSelectDto> TiposTelefono { get; init; } = new();
}

/// <summary>
/// DTO de opción para selects
/// </summary>
public record OpcionSelectDto
{
    public string Value { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
}

/// <summary>
/// DTO que representa un sponsor con sus planes
/// </summary>
public record SponsorConPlanesDto
{
    /// <summary>
    /// Nombre del sponsor
    /// </summary>
    public string Nombre { get; init; } = string.Empty;

    /// <summary>
    /// Resumen de roles del cliente en este sponsor
    /// </summary>
    public ResumenSponsorDto Resumen { get; init; } = new();

    /// <summary>
    /// Lista de planes asociados al sponsor
    /// </summary>
    public List<PlanSponsorDto> Planes { get; init; } = new();
}

/// <summary>
/// DTO con resumen de roles del cliente por sponsor
/// </summary>
public record ResumenSponsorDto
{
    /// <summary>
    /// Cantidad de titulares
    /// </summary>
    public int Titulares { get; init; }

    /// <summary>
    /// Cantidad de contratantes
    /// </summary>
    public int Contratantes { get; init; }

    /// <summary>
    /// Total de registros
    /// </summary>
    public int Total { get; init; }
}

/// <summary>
/// DTO que representa un plan dentro de un sponsor
/// </summary>
public record PlanSponsorDto
{
    /// <summary>
    /// Nombre del plan
    /// </summary>
    public string NombrePlan { get; init; } = string.Empty;

    /// <summary>
    /// Código de la póliza
    /// </summary>
    public string CodigoPoliza { get; init; } = string.Empty;

    /// <summary>
    /// Estado del plan (Activo, Inactivo, etc.)
    /// </summary>
    public string Estado { get; init; } = string.Empty;

    /// <summary>
    /// Rol del cliente en este plan (Titular, Contratante)
    /// </summary>
    public string Rol { get; init; } = string.Empty;

    /// <summary>
    /// Información de la venta
    /// </summary>
    public VentaPlanDto Venta { get; init; } = new();

    /// <summary>
    /// Información de cobertura
    /// </summary>
    public CoberturaPlanDto Cobertura { get; init; } = new();

    /// <summary>
    /// Información de costos
    /// </summary>
    public CostosPlanDto Costos { get; init; } = new();

    /// <summary>
    /// Cantidad de dependientes asociados (opcional)
    /// </summary>
    public int? DependientesAsociados { get; init; }
}

/// <summary>
/// DTO con información de venta del plan
/// </summary>
public record VentaPlanDto
{
    /// <summary>
    /// Fecha de venta (formato: yyyy-MM-dd)
    /// </summary>
    public string FechaVenta { get; init; } = string.Empty;

    /// <summary>
    /// Número de certificado
    /// </summary>
    public string Certificado { get; init; } = string.Empty;
}

/// <summary>
/// DTO con información de cobertura del plan
/// </summary>
public record CoberturaPlanDto
{
    /// <summary>
    /// Fecha de inicio de cobertura (formato: yyyy-MM-dd)
    /// </summary>
    public string Desde { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de fin de cobertura (formato: yyyy-MM-dd)
    /// </summary>
    public string Hasta { get; init; } = string.Empty;
}

/// <summary>
/// DTO con información de costos del plan
/// </summary>
public record CostosPlanDto
{
    /// <summary>
    /// Tarifa del plan
    /// </summary>
    public decimal Tarifa { get; init; }

    /// <summary>
    /// Moneda (USD, EUR, etc.)
    /// </summary>
    public string Moneda { get; init; } = string.Empty;
}
