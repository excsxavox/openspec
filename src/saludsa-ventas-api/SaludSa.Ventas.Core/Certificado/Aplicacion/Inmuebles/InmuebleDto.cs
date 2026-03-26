using System;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;

/// <summary>
/// DTO de inmueble para respuestas
/// </summary>
public record InmuebleDto(
    Guid IdInmuebles,
    Guid IdVentas,
    string IdCatTipoBien,
    string IdCatProvincia,
    string IdCatCiudad,
    string CallePrincipal,
    string? CalleSecundaria,
    string Sector,
    string? NombreConjunto,
    string? NumeroManzana,
    string NumeroCasa,
    string? Numeracion,
    int? AnioConstruccion,
    int? NumeroPisos,
    decimal? DistanciaMarMetros,
    bool? EsRegionInsular,
    bool? EsZonaUrbana,
    bool CumpleValidaciones,
    string? Observaciones,
    string? DetalleEstructura,
    bool Activo,
    DateTime? FechaCreacion,
    DateTime? FechaModificacion,
    DateTime? FechaEliminacion,
    string? UsuarioCreacion,
    string? UsuarioModificacion,
    string? UsuarioEliminacion);
