using System;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;

/// <summary>
/// Request para eliminar (soft delete) un inmueble
/// </summary>
public record EliminarInmuebleRequest(
    Guid IdInmuebles);
