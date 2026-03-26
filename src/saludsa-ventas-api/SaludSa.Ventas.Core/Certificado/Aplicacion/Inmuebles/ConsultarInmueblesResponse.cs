using System.Collections.Generic;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;

/// <summary>
/// Response para consulta de inmuebles
/// </summary>
public record ConsultarInmueblesResponse(
    List<InmuebleDto> Inmuebles);
