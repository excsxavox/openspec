namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;

/// <summary>
/// Response para consulta de contactos
/// </summary>
public record ConsultarContactosResponse(
    List<ContactoDto> Contactos);
