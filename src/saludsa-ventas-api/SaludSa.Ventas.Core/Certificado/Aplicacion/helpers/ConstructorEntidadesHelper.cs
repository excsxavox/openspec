// SaludSa.Ventas.Core/Certificado/Aplicacion/Ventas/Helpers/ConstructorEntidadesHelper.cs
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using ClienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;
using PersonaEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Persona;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;

public static class ConstructorEntidadesHelper
{
    public static PersonaEntity ConstruirPersona(
        ClienteVentaRequest request,
        Guid idCompania,
        PersonaEntity? personaExistente,
        string usuarioAuditoria)
    {
        if (personaExistente != null)
        {
            // Actualización: usar datos existentes donde no se proporcionen nuevos
            personaExistente.Actualizar(
                idCompania: idCompania,
                idCatTipoIdentificacion: request.IdCatTipoIdentificacion ?? personaExistente.IdCatTipoIdentificacion,
                numeroIdentificacion: request.NumeroIdentificacion ?? personaExistente.NumeroIdentificacion,
                nombres: request.Nombres ?? personaExistente.Nombres,
                apellidos: request.Apellidos ?? personaExistente.Apellidos,
                idCatProvincia: request.IdCatProvincia ?? personaExistente.IdCatProvincia,
                idCatCiudad: request.IdCatCiudad ?? personaExistente.IdCatCiudad,
                direccion: request.Direccion ?? personaExistente.Direccion,
                telefono: request.Telefono ?? personaExistente.Telefono,
                celular: request.Celular ?? personaExistente.Celular,
                correoElectronico: request.CorreoElectronico ?? personaExistente.CorreoElectronico,
                usuarioAuditoria: usuarioAuditoria);
            
            return personaExistente;
        }

        // Creación nueva
        return new PersonaEntity(
            idCompania: idCompania,
            idCatTipoIdentificacion: request.IdCatTipoIdentificacion!.Value,
            numeroIdentificacion: request.NumeroIdentificacion!,
            nombres: request.Nombres!,
            apellidos: request.Apellidos!,
            idCatProvincia: request.IdCatProvincia!.Value,
            idCatCiudad: request.IdCatCiudad!.Value,
            direccion: request.Direccion!,
            telefono: request.Telefono!,
            celular: request.Celular,
            correoElectronico: request.CorreoElectronico!,
            usuarioAuditoria: usuarioAuditoria);
    }

    public static ClienteEntity ConstruirCliente(
        ClienteVentaRequest request,
        Guid idPersonas,
        ClienteEntity? clienteExistente,
        string usuarioAuditoria)
    {
        if (clienteExistente != null)
        {
            // Actualización
            clienteExistente.Actualizar(
                idCatGenero: request.IdCatGenero ?? clienteExistente.IdCatGenero,
                idCatEstadoCivil: request.IdCatEstadoCivil ?? clienteExistente.IdCatEstadoCivil,
                idCatNacionalidad: request.IdCatNacionalidad ?? clienteExistente.IdCatNacionalidad,
                idCatProvinciaNacimiento: request.IdCatProvinciaNacimiento ?? clienteExistente.IdCatProvinciaNacimiento,
                fechaNacimiento: request.FechaNacimiento ?? clienteExistente.FechaNacimiento,
                idCatProvinciaResidencia: request.IdCatProvinciaResidencia ?? clienteExistente.IdCatProvinciaResidencia,
                idCatCiudadResidencia: request.IdCatCiudadResidencia ?? clienteExistente.IdCatCiudadResidencia,
                idCatOcupacion: request.IdCatOcupacion ?? clienteExistente.IdCatOcupacion,
                nombreEmpresaTrabajo: request.NombreEmpresaTrabajo ?? clienteExistente.NombreEmpresaTrabajo,
                idCatProvinciaTrabajo: request.IdCatProvinciaTrabajo ?? clienteExistente.IdCatProvinciaTrabajo,
                idCatCiudadTrabajo: request.IdCatCiudadTrabajo ?? clienteExistente.IdCatCiudadTrabajo,
                telefonoTrabajo: request.TelefonoTrabajo ?? clienteExistente.TelefonoTrabajo,
                usuarioAuditoria: usuarioAuditoria);
            
            return clienteExistente;
        }

        // Creación nueva
        return new ClienteEntity(
            idPersonas: idPersonas,
            idCatGenero: request.IdCatGenero!.Value,
            idCatEstadoCivil: request.IdCatEstadoCivil!.Value,
            idCatNacionalidad: request.IdCatNacionalidad!.Value,
            idCatProvinciaNacimiento: request.IdCatProvinciaNacimiento!.Value,
            fechaNacimiento: request.FechaNacimiento!.Value,
            idCatProvinciaResidencia: request.IdCatProvinciaResidencia!.Value,
            idCatCiudadResidencia: request.IdCatCiudadResidencia!.Value,
            idCatOcupacion: request.IdCatOcupacion!.Value,
            nombreEmpresaTrabajo: request.NombreEmpresaTrabajo,
            idCatProvinciaTrabajo: request.IdCatProvinciaTrabajo,
            idCatCiudadTrabajo: request.IdCatCiudadTrabajo,
            telefonoTrabajo: request.TelefonoTrabajo,
            usuarioAuditoria: usuarioAuditoria);
    }
}