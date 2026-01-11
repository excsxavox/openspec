using System;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;

/// <summary>
/// Request para consultar inmuebles con filtros y paginación opcional
/// </summary>
public record ConsultarInmueblesRequest(
    Guid? IdVentas = null,
    Guid? IdCatTipoBien = null,
    Guid? IdCatProvincia = null,
    Guid? IdCatCiudad = null,
    string? Sector = null,
    bool? CumpleValidaciones = null);
