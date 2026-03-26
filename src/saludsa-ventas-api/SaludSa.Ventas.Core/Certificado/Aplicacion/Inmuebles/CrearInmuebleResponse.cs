using System;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;

/// <summary>
/// Response para crear un inmueble
/// </summary>
public record CrearInmuebleResponse(
    Guid IdInmuebles,
    Guid IdVentas,
    DateTime? FechaCreacion);
