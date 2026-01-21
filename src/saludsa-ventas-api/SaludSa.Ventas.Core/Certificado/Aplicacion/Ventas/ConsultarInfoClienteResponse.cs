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
    public OpcionesSelectsDto? OpcionesSelects { get; init; }
}

/// <summary>
/// DTO con datos generales del cliente
/// </summary>
public record DatosGeneralesDto
{
    public string Nombres { get; init; } = string.Empty;
    public string Apellidos { get; init; } = string.Empty;
    public string Provincia { get; init; } = string.Empty;
    public string Ciudad { get; init; } = string.Empty;
    public string? Parroquia { get; init; }
    public string Genero { get; init; } = string.Empty;
    public string FechaNacimiento { get; init; } = string.Empty;
    public string EstadoCivil { get; init; } = string.Empty;
    public string Identificacion { get; init; } = string.Empty;
    public string FechaFallecimiento { get; init; } = string.Empty;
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
