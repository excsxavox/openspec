using System;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;

/// <summary>
/// Response para eliminar un inmueble
/// </summary>
public record EliminarInmuebleResponse(
    Guid IdInmuebles,
    DateTime FechaEliminacion);
