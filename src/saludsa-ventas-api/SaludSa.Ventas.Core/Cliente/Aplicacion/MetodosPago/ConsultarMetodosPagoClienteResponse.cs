using System.Collections.Generic;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;

public record ConsultarMetodosPagoClienteResponse
{
    public required List<MetodoPagoClienteDto> MetodosPago { get; init; }
}
