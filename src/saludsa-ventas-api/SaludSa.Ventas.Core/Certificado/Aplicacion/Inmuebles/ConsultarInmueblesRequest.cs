using System;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;

/// <summary>
/// Request para consultar inmuebles con filtros y paginación opcional
/// </summary>
public record ConsultarInmueblesRequest(
    Guid? IdVentas = null,
    string? IdCatTipoBien = null,
    string? IdCatProvincia = null,
    string? IdCatCiudad = null,
    string? Sector = null,
    bool? CumpleValidaciones = null);
