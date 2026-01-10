using System;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;

/// <summary>
/// Response para actualizar un inmueble
/// </summary>
public record ActualizarInmuebleResponse(
    Guid IdInmuebles,
    DateTime FechaModificacion);
