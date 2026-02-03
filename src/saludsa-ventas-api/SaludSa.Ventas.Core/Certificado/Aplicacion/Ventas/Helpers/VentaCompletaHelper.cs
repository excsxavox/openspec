using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using EntidadesCliente = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;

/// <summary>
/// Helper para operaciones comunes relacionadas con ventas completas
/// Reduce duplicación entre casos de uso
/// </summary>
public static class VentaCompletaHelper
{
    /// <summary>
    /// Convierte una entidad Inmueble a DTO
    /// </summary>
    public static InmuebleDto ConvertirInmuebleADto(Inmueble inmueble)
    {
        return new InmuebleDto(
            IdInmuebles: inmueble.IdInmuebles,
            IdVentas: inmueble.IdVentas,
            IdCatTipoBien: inmueble.IdCatTipoBien,
            IdCatProvincia: inmueble.IdCatProvincia,
            IdCatCiudad: inmueble.IdCatCiudad,
            CallePrincipal: inmueble.CallePrincipal,
            CalleSecundaria: inmueble.CalleSecundaria,
            Sector: inmueble.Sector,
            NombreConjunto: inmueble.NombreConjunto,
            NumeroManzana: inmueble.NumeroManzana,
            NumeroCasa: inmueble.NumeroCasa,
            AnioConstruccion: inmueble.AnioConstruccion,
            NumeroPisos: inmueble.NumeroPisos,
            DistanciaMarMetros: inmueble.DistanciaMarMetros,
            EsRegionInsular: inmueble.EsRegionInsular,
            EsZonaUrbana: inmueble.EsZonaUrbana,
            CumpleValidaciones: inmueble.CumpleValidaciones,
            Observaciones: inmueble.Observaciones,
            DetalleEstructura: inmueble.DetalleEstructura,
            Activo: inmueble.Activo,
            FechaCreacion: inmueble.FechaCreacion,
            FechaModificacion: inmueble.FechaModificacion,
            FechaEliminacion: inmueble.FechaEliminacion,
            UsuarioCreacion: inmueble.UsuarioCreacion,
            UsuarioModificacion: inmueble.UsuarioModificacion,
            UsuarioEliminacion: inmueble.UsuarioEliminacion);
    }

    /// <summary>
    /// Construye el nombre completo a partir de nombres, apellidos o razón social
    /// </summary>
    public static string ConstruirNombreCompleto(EntidadesCliente.Interviniente interviniente)
    {
        if (!string.IsNullOrWhiteSpace(interviniente.Nombres) ||
            !string.IsNullOrWhiteSpace(interviniente.Apellidos))
        {
            return $"{interviniente.Nombres} {interviniente.Apellidos}".Trim();
        }

        return interviniente.RazonSocial ?? string.Empty;
    }

    /// <summary>
    /// Crea un ClienteIntervinienteDtoBase a partir de un Cliente e Interviniente
    /// </summary>
    private static ClienteIntervinienteDtoBase CrearClienteIntervinienteDtoBase(
        EntidadesCliente.Cliente cliente,
        EntidadesCliente.Interviniente interviniente)
    {
        var nombreCompleto = ConstruirNombreCompleto(interviniente);

        return new ClienteIntervinienteDtoBase(
            IdClientes: cliente.IdClientes,
            IdIntervinientes: interviniente.IdIntervinientes,
            NumeroIdentificacion: interviniente.NumeroIdentificacion,
            TipoIdentificacion: interviniente.IdCatTipoIdentificacion,
            Nombres: interviniente.Nombres,
            Apellidos: interviniente.Apellidos,
            NombreCompleto: nombreCompleto,
            CorreoElectronico: interviniente.CorreoElectronico,
            Telefono: interviniente.Telefono,
            Celular: interviniente.Celular,
            // Datos del cliente
            IdCatGenero: cliente.IdCatGenero,
            IdCatEstadoCivil: cliente.IdCatEstadoCivil,
            IdCatNacionalidad: cliente.IdCatNacionalidad,
            IdCatProvinciaNacimiento: cliente.IdCatProvinciaNacimiento,
            FechaNacimiento: cliente.FechaNacimiento,
            IdCatProvinciaResidencia: cliente.IdCatProvinciaResidencia,
            IdCatCiudadResidencia: cliente.IdCatCiudadResidencia,
            IdCatOcupacion: cliente.IdCatOcupacion,
            NombreEmpresaTrabajo: cliente.NombreEmpresaTrabajo,
            IdCatProvinciaTrabajo: cliente.IdCatProvinciaTrabajo,
            IdCatCiudadTrabajo: cliente.IdCatCiudadTrabajo,
            TelefonoTrabajo: cliente.TelefonoTrabajo,
            // Datos adicionales del interviniente
            IdCatProvincia: interviniente.IdCatProvincia,
            IdCatCiudad: interviniente.IdCatCiudad,
            Direccion: interviniente.Direccion);
    }

    /// <summary>
    /// Crea un TitularDto a partir de un Cliente e Interviniente
    /// </summary>
    public static TitularDto CrearTitularDto(
        EntidadesCliente.Cliente cliente,
        EntidadesCliente.Interviniente interviniente)
    {
        var baseDto = CrearClienteIntervinienteDtoBase(cliente, interviniente);
        return new TitularDto(
            baseDto.IdClientes,
            baseDto.IdIntervinientes,
            baseDto.NumeroIdentificacion,
            baseDto.TipoIdentificacion,
            baseDto.Nombres,
            baseDto.Apellidos,
            baseDto.NombreCompleto,
            baseDto.CorreoElectronico,
            baseDto.Telefono,
            baseDto.Celular,
            baseDto.IdCatGenero,
            baseDto.IdCatEstadoCivil,
            baseDto.IdCatNacionalidad,
            baseDto.IdCatProvinciaNacimiento,
            baseDto.FechaNacimiento,
            baseDto.IdCatProvinciaResidencia,
            baseDto.IdCatCiudadResidencia,
            baseDto.IdCatOcupacion,
            baseDto.NombreEmpresaTrabajo,
            baseDto.IdCatProvinciaTrabajo,
            baseDto.IdCatCiudadTrabajo,
            baseDto.TelefonoTrabajo,
            baseDto.IdCatProvincia,
            baseDto.IdCatCiudad,
            baseDto.Direccion);
    }

    /// <summary>
    /// Crea un ContratanteDto a partir de un Cliente e Interviniente
    /// </summary>
    public static ContratanteDto CrearContratanteDto(
        EntidadesCliente.Cliente cliente,
        EntidadesCliente.Interviniente interviniente)
    {
        var baseDto = CrearClienteIntervinienteDtoBase(cliente, interviniente);
        return new ContratanteDto(
            baseDto.IdClientes,
            baseDto.IdIntervinientes,
            baseDto.NumeroIdentificacion,
            baseDto.TipoIdentificacion,
            baseDto.Nombres,
            baseDto.Apellidos,
            baseDto.NombreCompleto,
            interviniente.RazonSocial,
            interviniente.GiroNegocio,
            baseDto.CorreoElectronico,
            baseDto.Telefono,
            baseDto.Celular,
            baseDto.IdCatGenero,
            baseDto.IdCatEstadoCivil,
            baseDto.IdCatNacionalidad,
            baseDto.IdCatProvinciaNacimiento,
            baseDto.FechaNacimiento,
            baseDto.IdCatProvinciaResidencia,
            baseDto.IdCatCiudadResidencia,
            baseDto.IdCatOcupacion,
            baseDto.NombreEmpresaTrabajo,
            baseDto.IdCatProvinciaTrabajo,
            baseDto.IdCatCiudadTrabajo,
            baseDto.TelefonoTrabajo,
            baseDto.IdCatProvincia,
            baseDto.IdCatCiudad,
            baseDto.Direccion);
    }

    /// <summary>
    /// Crea un FacturacionDto a partir de un Interviniente
    /// </summary>
    public static FacturacionDto CrearFacturacionDto(EntidadesCliente.Interviniente interviniente)
    {
        var nombreCompleto = ConstruirNombreCompleto(interviniente);

        return new FacturacionDto(
            IdIntervinientes: interviniente.IdIntervinientes,
            NumeroIdentificacion: interviniente.NumeroIdentificacion,
            TipoIdentificacion: interviniente.IdCatTipoIdentificacion,
            Nombres: interviniente.Nombres,
            Apellidos: interviniente.Apellidos,
            NombreCompleto: nombreCompleto,
            RazonSocial: interviniente.RazonSocial,
            CorreoElectronico: interviniente.CorreoElectronico,
            Telefono: interviniente.Telefono,
            Celular: interviniente.Celular);
    }
}
