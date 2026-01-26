using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;

/// <summary>
/// DTO de cliente completo con información del Interviniente relacionado
/// </summary>
public record ClienteCompletoDto(
    ClienteDto Cliente,
    IntervinienteDto Interviniente);
