using System;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;

/// <summary>
/// Request para crear un nuevo inmueble
/// </summary>
public record CrearInmuebleRequest(
    Guid IdVentas,
    Guid IdCatTipoBien,
    Guid IdCatProvincia,
    Guid IdCatCiudad,
    string CallePrincipal,
    string? CalleSecundaria = null,
    string Sector = "",
    string? NombreConjunto = null,
    string? NumeroManzana = null,
    string NumeroCasa = "",
    int? AnioConstruccion = null,
    int? NumeroPisos = null,
    decimal? DistanciaMarMetros = null,
    bool? EsRegionInsular = null,
    bool? EsZonaUrbana = null,
    bool CumpleValidaciones = false,
    string? Observaciones = null);
