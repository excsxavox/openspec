using System.Collections.Generic;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Response con datos de clientes agrupados por sponsor
/// </summary>
public record ConsultarDatosClientePorSponsorResponse
{
    public List<ClientePorSponsorDto> ClientesPorSponsor { get; init; } = new();
    
    /// <summary>
    /// Lista única de sponsors ligados al cliente
    /// </summary>
    public List<SponsorSimpleDto> Sponsors { get; init; } = new();
}

/// <summary>
/// DTO que representa un cliente agrupado por sponsor
/// </summary>
public record ClientePorSponsorDto
{
    /// <summary>
    /// ID del sponsor
    /// </summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>
    /// Nombre del sponsor
    /// </summary>
    public string Nombre { get; init; } = string.Empty;

    /// <summary>
    /// Número de identificación del cliente
    /// </summary>
    public string Identificacion { get; init; } = string.Empty;

    /// <summary>
    /// Ubicación del cliente (nombre de la ciudad)
    /// </summary>
    public string Ubicacion { get; init; } = string.Empty;

    /// <summary>
    /// ID de ubicación (GUID de la ciudad)
    /// </summary>
    public string IdUbicacion { get; init; } = string.Empty;

    /// <summary>
    /// Email del cliente
    /// </summary>
    public string Email { get; init; } = string.Empty;

    /// <summary>
    /// Lista de contactos del cliente
    /// </summary>
    public List<ContactoClienteDto> Contactos { get; init; } = new();
}

/// <summary>
/// DTO que representa un contacto del cliente
/// </summary>
public record ContactoClienteDto
{
    /// <summary>
    /// Tipo de contacto (Titular, Cónyuge, Otro)
    /// </summary>
    public string Tipo { get; init; } = string.Empty;

    /// <summary>
    /// Tipo de teléfono (Celular, Fijo)
    /// </summary>
    public string TipoTelefono { get; init; } = string.Empty;

    /// <summary>
    /// Número de teléfono
    /// </summary>
    public string Numero { get; init; } = string.Empty;
}

/// <summary>
/// DTO simple que representa un sponsor
/// </summary>
public record SponsorSimpleDto
{
    /// <summary>
    /// ID del sponsor
    /// </summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>
    /// Nombre del sponsor
    /// </summary>
    public string Nombre { get; init; } = string.Empty;

    /// <summary>
    /// Número de titulares del cliente en ese sponsor
    /// </summary>
    public int Titular { get; init; }

    /// <summary>
    /// Número de contratantes del cliente en ese sponsor
    /// </summary>
    public int Contratante { get; init; }

    /// <summary>
    /// Total numérico (titular + contratante)
    /// </summary>
    public int Total { get; init; }

    /// <summary>
    /// ID del cliente (IdClientes) asociado a este sponsor para la persona consultada.
    /// Permite al front navegar o cargar datos por sponsor usando un único idCliente.
    /// </summary>
    public Guid? IdCliente { get; init; }
}
