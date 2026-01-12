using SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;
using ClienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;
using PersonaEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Persona;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;

public static class ConstructorEntidadesHelper
{
    /// <summary>
    /// Construye una nueva Persona (solo creación, no actualización)
    /// </summary>
    public static PersonaEntity ConstruirPersona(
        GuardarPersonaCompletaRequest request,
        Guid idCompania,
        PersonaEntity? personaExistente,
        string usuarioAuditoria)
    {
        // Si persona existe, no se debe construir/actualizar, solo usar la existente
        // Este método solo se llama cuando personaExistente es null (nueva creación)
        if (personaExistente != null)
        {
            // No se actualiza, solo se retorna la existente
            return personaExistente;
        }

        // Creación nueva
        return new PersonaEntity(
            idCompania: idCompania,
            idCatTipoIdentificacion: request.IdCatTipoIdentificacion,
            numeroIdentificacion: request.NumeroIdentificacion,
            nombres: request.Nombres,
            apellidos: request.Apellidos,
            idCatProvincia: request.IdCatProvincia,
            idCatCiudad: request.IdCatCiudad,
            direccion: request.Direccion,
            telefono: request.Telefono,
            celular: request.Celular,
            correoElectronico: request.CorreoElectronico,
            usuarioAuditoria: usuarioAuditoria);
    }

    /// <summary>
    /// Construye un nuevo Cliente (solo creación, no actualización)
    /// </summary>
    public static ClienteEntity ConstruirCliente(
        GuardarPersonaCompletaRequest request,
        Guid idPersonas,
        ClienteEntity? clienteExistente,
        string usuarioAuditoria)
    {
        // Si no hay datos de cliente en el request, retornar el existente o null
        if (request.Cliente == null)
        {
            return clienteExistente!;
        }

        var clienteRequest = request.Cliente;

        // Si cliente existe, no se debe construir/actualizar, solo usar la existente
        // Este método solo se llama cuando clienteExistente es null (nueva creación)
        if (clienteExistente != null)
        {
            // No se actualiza, solo se retorna el existente
            return clienteExistente;
        }

        // Creación nueva
        return new ClienteEntity(
            idPersonas: idPersonas,
            idCatGenero: clienteRequest.IdCatGenero,
            idCatEstadoCivil: clienteRequest.IdCatEstadoCivil,
            idCatNacionalidad: clienteRequest.IdCatNacionalidad,
            idCatProvinciaNacimiento: clienteRequest.IdCatProvinciaNacimiento,
            fechaNacimiento: clienteRequest.FechaNacimiento,
            idCatProvinciaResidencia: clienteRequest.IdCatProvinciaResidencia,
            idCatCiudadResidencia: clienteRequest.IdCatCiudadResidencia,
            idCatOcupacion: clienteRequest.IdCatOcupacion,
            nombreEmpresaTrabajo: clienteRequest.NombreEmpresaTrabajo,
            idCatProvinciaTrabajo: clienteRequest.IdCatProvinciaTrabajo,
            idCatCiudadTrabajo: clienteRequest.IdCatCiudadTrabajo,
            telefonoTrabajo: clienteRequest.TelefonoTrabajo,
            usuarioAuditoria: usuarioAuditoria);
    }
}