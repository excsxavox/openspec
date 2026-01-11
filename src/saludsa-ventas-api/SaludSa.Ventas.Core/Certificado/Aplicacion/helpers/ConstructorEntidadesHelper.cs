using SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;
using ClienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;
using PersonaEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Persona;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;

public static class ConstructorEntidadesHelper
{
    public static PersonaEntity ConstruirPersona(
        GuardarPersonaCompletaRequest request,
        Guid idCompania,
        PersonaEntity? personaExistente,
        string usuarioAuditoria)
    {
        if (personaExistente != null)
        {
            // Actualización: usar datos del request o mantener existentes
            personaExistente.Actualizar(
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

    public static ClienteEntity ConstruirCliente(
        GuardarPersonaCompletaRequest request,
        Guid idPersonas,
        ClienteEntity? clienteExistente,
        string usuarioAuditoria)
    {
        // Si no hay datos de cliente en el request, retornar null o el existente
        if (request.Cliente == null)
        {
            return clienteExistente!;
        }

        var clienteRequest = request.Cliente;

        if (clienteExistente != null)
        {
            // Actualización
            clienteExistente.Actualizar(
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