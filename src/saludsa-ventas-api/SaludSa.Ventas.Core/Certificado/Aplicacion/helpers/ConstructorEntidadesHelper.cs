using System;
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

        // Determinar si es cliente jurídico (empresa)
        bool esClienteJuridico = EsClienteJuridico(request);

        // Creación nueva
        var configuracion = new ClienteEntity.ClienteConfiguracion
        {
            // Para clientes jurídicos, estos campos no aplican y se dejan vacíos (string.Empty)
            // Para personas naturales, usar los valores del request
            IdCatGenero = esClienteJuridico && string.IsNullOrWhiteSpace(clienteRequest.IdCatGenero)
                ? string.Empty // Vacío para clientes jurídicos (no aplica)
                : clienteRequest.IdCatGenero ?? string.Empty,
            IdCatEstadoCivil = esClienteJuridico && string.IsNullOrWhiteSpace(clienteRequest.IdCatEstadoCivil)
                ? string.Empty // Vacío para clientes jurídicos (no aplica)
                : clienteRequest.IdCatEstadoCivil ?? string.Empty,
            IdCatNacionalidad = esClienteJuridico && string.IsNullOrWhiteSpace(clienteRequest.IdCatNacionalidad)
                ? string.Empty // Vacío para clientes jurídicos (no aplica)
                : clienteRequest.IdCatNacionalidad ?? string.Empty,
            IdCatProvinciaNacimiento = esClienteJuridico && string.IsNullOrWhiteSpace(clienteRequest.IdCatProvinciaNacimiento)
                ? clienteRequest.IdCatProvinciaResidencia ?? string.Empty // Usar provincia de residencia si está disponible
                : clienteRequest.IdCatProvinciaNacimiento ?? string.Empty,
            FechaNacimiento = esClienteJuridico && clienteRequest.FechaNacimiento == default
                ? null // Null para clientes jurídicos (no aplica)
                : clienteRequest.FechaNacimiento,
            IdCatProvinciaResidencia = clienteRequest.IdCatProvinciaResidencia ?? string.Empty,
            IdCatCiudadResidencia = clienteRequest.IdCatCiudadResidencia ?? string.Empty,
            IdCatOcupacion = esClienteJuridico && string.IsNullOrWhiteSpace(clienteRequest.IdCatOcupacion)
                ? string.Empty // Vacío para clientes jurídicos (no aplica)
                : clienteRequest.IdCatOcupacion ?? string.Empty,
            NombreEmpresaTrabajo = clienteRequest.NombreEmpresaTrabajo,
            IdCatProvinciaTrabajo = clienteRequest.IdCatProvinciaTrabajo,
            IdCatCiudadTrabajo = clienteRequest.IdCatCiudadTrabajo,
            TelefonoTrabajo = clienteRequest.TelefonoTrabajo
        };
        
        return new ClienteEntity(idIntervinientes, configuracion, usuarioAuditoria);
    }

    /// <summary>
    /// Determina si un request corresponde a un cliente jurídico (empresa)
    /// </summary>
    private static bool EsClienteJuridico(GuardarIntervinienteCompletaRequest request)
    {
        // Es cliente jurídico si el tipo de identificación es RUC
        if (!string.IsNullOrWhiteSpace(request.IdCatTipoIdentificacion) &&
            request.IdCatTipoIdentificacion.Equals("RUC", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // También es cliente jurídico si tiene razón social (aunque tenga otro tipo de identificación)
        if (!string.IsNullOrWhiteSpace(request.RazonSocial))
        {
            return true;
        }

        return false;
    }
}