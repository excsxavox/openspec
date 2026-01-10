using System;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;

/// <summary>
/// Request para obtener un inmueble por ID
/// </summary>
public record ObtenerInmuebleRequest(
    Guid IdInmuebles);
