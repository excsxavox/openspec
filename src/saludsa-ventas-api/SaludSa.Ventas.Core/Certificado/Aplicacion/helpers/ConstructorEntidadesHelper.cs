using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using ClienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;
using IntervinienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Interviniente;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;

public static class ConstructorEntidadesHelper
{
    /// <summary>
    /// Construye un nuevo Interviniente (solo creación, no actualización)
    /// (Renombrado de Persona para mejor entendimiento de negocio)
    /// </summary>
    public static IntervinienteEntity ConstruirInterviniente(
        GuardarIntervinienteCompletaRequest request,
        Guid idCompania,
        IntervinienteEntity? intervinienteExistente,
        string usuarioAuditoria)
    {
        // Si interviniente existe, no se debe construir/actualizar, solo usar el existente
        // Este método solo se llama cuando intervinienteExistente es null (nueva creación)
        if (intervinienteExistente != null)
        {
            // No se actualiza, solo se retorna el existente
            return intervinienteExistente;
        }

        // Creación nueva
        return new IntervinienteEntity(
            idCompania: idCompania,
            idCatTipoIdentificacion: request.IdCatTipoIdentificacion,
            numeroIdentificacion: request.NumeroIdentificacion,
            nombres: request.Nombres,
            apellidos: request.Apellidos,
            idCatProvincia: request.IdCatProvincia,
            idCatCiudad: request.IdCatCiudad,
            direccion: request.Direccion,
            usuarioAuditoria: usuarioAuditoria,
            razonSocial: request.RazonSocial,
            nombreComercial: request.NombreComercial,
            giroNegocio: request.GiroNegocio,
            telefono: request.Telefono,
            correoElectronico: request.CorreoElectronico,
            celular: request.Celular);
    }

    /// <summary>
    /// Construye un nuevo Cliente (solo creación, no actualización)
    /// </summary>
    public static ClienteEntity ConstruirCliente(
        GuardarIntervinienteCompletaRequest request,
        Guid idIntervinientes,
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
            idIntervinientes: idIntervinientes,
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