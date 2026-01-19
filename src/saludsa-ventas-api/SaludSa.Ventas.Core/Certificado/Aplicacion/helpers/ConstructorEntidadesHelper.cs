using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using ClienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;
using IntervinienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Interviniente;
using DatosInterviniente = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.DatosInterviniente;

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
        var datosInterviniente = new DatosInterviniente(
            IdCompania: idCompania,
            IdCatTipoIdentificacion: request.IdCatTipoIdentificacion,
            NumeroIdentificacion: request.NumeroIdentificacion,
            Nombres: request.Nombres,
            Apellidos: request.Apellidos,
            IdCatProvincia: request.IdCatProvincia,
            IdCatCiudad: request.IdCatCiudad,
            Direccion: request.Direccion,
            RazonSocial: request.RazonSocial,
            NombreComercial: request.NombreComercial,
            GiroNegocio: request.GiroNegocio,
            Telefono: request.Telefono,
            CorreoElectronico: request.CorreoElectronico,
            Celular: request.Celular);

        return new IntervinienteEntity(datosInterviniente, usuarioAuditoria);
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
        var configuracion = new ClienteEntity.ClienteConfiguracion
        {
            IdCatGenero = clienteRequest.IdCatGenero,
            IdCatEstadoCivil = clienteRequest.IdCatEstadoCivil,
            IdCatNacionalidad = clienteRequest.IdCatNacionalidad,
            IdCatProvinciaNacimiento = clienteRequest.IdCatProvinciaNacimiento,
            FechaNacimiento = clienteRequest.FechaNacimiento,
            IdCatProvinciaResidencia = clienteRequest.IdCatProvinciaResidencia,
            IdCatCiudadResidencia = clienteRequest.IdCatCiudadResidencia,
            IdCatOcupacion = clienteRequest.IdCatOcupacion,
            NombreEmpresaTrabajo = clienteRequest.NombreEmpresaTrabajo,
            IdCatProvinciaTrabajo = clienteRequest.IdCatProvinciaTrabajo,
            IdCatCiudadTrabajo = clienteRequest.IdCatCiudadTrabajo,
            TelefonoTrabajo = clienteRequest.TelefonoTrabajo
        };
        
        return new ClienteEntity(idIntervinientes, configuracion, usuarioAuditoria);
    }
}