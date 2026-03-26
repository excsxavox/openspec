using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using EntidadesCliente = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;

/// <summary>
/// Helper para combinar datos de request con entidades existentes
/// Reduce duplicación entre casos de uso
/// </summary>
public static class CombinacionDatosHelper
{
    /// <summary>
    /// Combina los datos del request con los datos existentes del interviniente
    /// Solo actualiza los campos que vengan con valor en el request (no null/vacío)
    /// </summary>
    public static EntidadesCliente.DatosInterviniente CombinarDatosInterviniente(
        GuardarIntervinienteCompletaRequest request,
        EntidadesCliente.Interviniente intervinienteExistente)
    {
        return new EntidadesCliente.DatosInterviniente(
            IdCompania: intervinienteExistente.IdCompania,
            IdCatTipoIdentificacion: !string.IsNullOrWhiteSpace(request.IdCatTipoIdentificacion) 
                ? request.IdCatTipoIdentificacion 
                : intervinienteExistente.IdCatTipoIdentificacion,
            NumeroIdentificacion: !string.IsNullOrWhiteSpace(request.NumeroIdentificacion) 
                ? request.NumeroIdentificacion 
                : intervinienteExistente.NumeroIdentificacion,
            Nombres: !string.IsNullOrWhiteSpace(request.Nombres) 
                ? request.Nombres 
                : intervinienteExistente.Nombres,
            Apellidos: !string.IsNullOrWhiteSpace(request.Apellidos) 
                ? request.Apellidos 
                : intervinienteExistente.Apellidos,
            IdCatProvincia: !string.IsNullOrWhiteSpace(request.IdCatProvincia) 
                ? request.IdCatProvincia 
                : intervinienteExistente.IdCatProvincia ?? string.Empty,
            IdCatCiudad: !string.IsNullOrWhiteSpace(request.IdCatCiudad) 
                ? request.IdCatCiudad 
                : intervinienteExistente.IdCatCiudad ?? string.Empty,
            Direccion: !string.IsNullOrWhiteSpace(request.Direccion) 
                ? request.Direccion 
                : intervinienteExistente.Direccion,
            RazonSocial: request.RazonSocial ?? intervinienteExistente.RazonSocial,
            NombreComercial: request.NombreComercial ?? intervinienteExistente.NombreComercial,
            GiroNegocio: request.GiroNegocio ?? intervinienteExistente.GiroNegocio,
            Telefono: !string.IsNullOrWhiteSpace(request.Telefono) 
                ? request.Telefono 
                : intervinienteExistente.Telefono,
            CorreoElectronico: !string.IsNullOrWhiteSpace(request.CorreoElectronico) 
                ? request.CorreoElectronico 
                : intervinienteExistente.CorreoElectronico,
            Celular: !string.IsNullOrWhiteSpace(request.Celular) 
                ? request.Celular 
                : intervinienteExistente.Celular,
            IdAffinity: intervinienteExistente.IdAffinity,
            FechaFallecimiento: request.FechaFallecimiento ?? intervinienteExistente.FechaFallecimiento);
    }

    /// <summary>
    /// Combina los datos del request con los datos existentes del cliente
    /// Solo actualiza los campos que vengan con valor en el request (no null/vacío)
    /// </summary>
    public static EntidadesCliente.Cliente.ClienteConfiguracion CombinarConfiguracionCliente(
        ClienteCompletoRequest request,
        EntidadesCliente.Cliente clienteExistente)
    {
        return new EntidadesCliente.Cliente.ClienteConfiguracion
        {
            IdCatGenero = !string.IsNullOrWhiteSpace(request.IdCatGenero) 
                ? request.IdCatGenero 
                : clienteExistente.IdCatGenero,
            IdCatEstadoCivil = !string.IsNullOrWhiteSpace(request.IdCatEstadoCivil) 
                ? request.IdCatEstadoCivil 
                : clienteExistente.IdCatEstadoCivil,
            IdCatNacionalidad = !string.IsNullOrWhiteSpace(request.IdCatNacionalidad) 
                ? request.IdCatNacionalidad 
                : clienteExistente.IdCatNacionalidad,
            IdCatProvinciaNacimiento = !string.IsNullOrWhiteSpace(request.IdCatProvinciaNacimiento) 
                ? request.IdCatProvinciaNacimiento 
                : clienteExistente.IdCatProvinciaNacimiento,
            FechaNacimiento = request.FechaNacimiento ?? clienteExistente.FechaNacimiento,
            IdCatProvinciaResidencia = !string.IsNullOrWhiteSpace(request.IdCatProvinciaResidencia) 
                ? request.IdCatProvinciaResidencia 
                : clienteExistente.IdCatProvinciaResidencia,
            IdCatCiudadResidencia = !string.IsNullOrWhiteSpace(request.IdCatCiudadResidencia) 
                ? request.IdCatCiudadResidencia 
                : clienteExistente.IdCatCiudadResidencia,
            IdCatOcupacion = !string.IsNullOrWhiteSpace(request.IdCatOcupacion) 
                ? request.IdCatOcupacion 
                : clienteExistente.IdCatOcupacion,
            NombreEmpresaTrabajo = !string.IsNullOrWhiteSpace(request.NombreEmpresaTrabajo) 
                ? request.NombreEmpresaTrabajo 
                : clienteExistente.NombreEmpresaTrabajo,
            IdCatProvinciaTrabajo = !string.IsNullOrWhiteSpace(request.IdCatProvinciaTrabajo) 
                ? request.IdCatProvinciaTrabajo 
                : clienteExistente.IdCatProvinciaTrabajo,
            IdCatCiudadTrabajo = !string.IsNullOrWhiteSpace(request.IdCatCiudadTrabajo) 
                ? request.IdCatCiudadTrabajo 
                : clienteExistente.IdCatCiudadTrabajo,
            TelefonoTrabajo = !string.IsNullOrWhiteSpace(request.TelefonoTrabajo) 
                ? request.TelefonoTrabajo 
                : clienteExistente.TelefonoTrabajo
        };
    }
}
