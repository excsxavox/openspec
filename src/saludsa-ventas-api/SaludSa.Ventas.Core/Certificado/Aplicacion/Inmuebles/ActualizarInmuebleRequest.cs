using System;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;

/// <summary>
/// Request para actualizar un inmueble existente
/// </summary>
public record ActualizarInmuebleRequest(
    Guid IdInmuebles,
    Guid IdVentas,
    string IdCatTipoBien,
    string IdCatProvincia,
    string IdCatCiudad,
    string CallePrincipal,
    string? CalleSecundaria = null,
    string Sector = "",
    string? NombreConjunto = null,
    string? NumeroManzana = null,
    string NumeroCasa = "",
    string? Numeracion = null,
    int? AnioConstruccion = null,
    int? NumeroPisos = null,
    decimal? DistanciaMarMetros = null,
    bool? EsRegionInsular = null,
    bool? EsZonaUrbana = null,
    bool CumpleValidaciones = false,
    string? Observaciones = null,
    List<DetalleEstructuraItemDto>? DetalleEstructura = null);
