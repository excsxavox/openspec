using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;

/// <summary>
/// Request para guardar una persona completa (crear o actualizar) con todas sus relaciones
/// </summary>
public record GuardarPersonaCompletaRequest(
    Guid? IdPersonas,  // null o Guid.Empty = Creación, valor = Actualización
    Guid IdCompania,
    Guid IdCatTipoIdentificacion,
    string NumeroIdentificacion,
    string Nombres,
    string Apellidos,
    Guid IdCatProvincia,
    Guid IdCatCiudad,
    string Direccion,
    string Telefono,
    string? Celular = null,
    string CorreoElectronico = "",
    
    // OPCIONAL siempre
    ClienteCompletoRequest? Cliente = null);

/// <summary>
/// Request para cliente completo (sin IdPersonas porque viene del padre)
/// </summary>
public record ClienteCompletoRequest(
    Guid? IdClientes,  // null = nuevo, valor = actualizar existente
    Guid IdCatGenero,
    Guid IdCatEstadoCivil,
    Guid IdCatNacionalidad,
    Guid IdCatProvinciaNacimiento,
    DateTime FechaNacimiento,
    Guid IdCatProvinciaResidencia,
    Guid IdCatCiudadResidencia,
    Guid IdCatOcupacion,
    string? NombreEmpresaTrabajo = null,
    Guid? IdCatProvinciaTrabajo = null,
    Guid? IdCatCiudadTrabajo = null,
    string? TelefonoTrabajo = null,
    
    // OPCIONAL siempre
    List<ContactoCompletoRequest>? Contactos = null);

/// <summary>
/// Request para contacto completo (sin IdClientes porque viene del padre)
/// </summary>
public record ContactoCompletoRequest(
    Guid? IdContactos,  // null = nuevo, valor = actualizar existente
    string Identificacion,
    string Nombres,
    string Apellidos,
    string Correo,
    string Telefono1,
    string? Telefono2 = null,
    string? Telefono3 = null);
