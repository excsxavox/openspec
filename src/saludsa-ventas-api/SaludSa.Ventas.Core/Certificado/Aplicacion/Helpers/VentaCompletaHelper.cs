using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using EntidadesCliente = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper para operaciones comunes relacionadas con ventas completas
/// Reduce duplicación entre casos de uso
/// </summary>
public static class VentaCompletaHelper
{
    /// <summary>
    /// Extrae los datos de auditoría de una entidad Inmueble
    /// </summary>
    private static DatosAuditoriaComunes ExtraerDatosAuditoria(Inmueble entidad)
    {
        return new DatosAuditoriaComunes(
            entidad.Activo,
            entidad.FechaCreacion,
            entidad.FechaModificacion,
            entidad.FechaEliminacion,
            entidad.UsuarioCreacion,
            entidad.UsuarioModificacion,
            entidad.UsuarioEliminacion);
    }

    /// <summary>
    /// Extrae los datos de auditoría de una entidad Documento
    /// </summary>
    private static DatosAuditoriaComunes ExtraerDatosAuditoria(Documento entidad)
    {
        return new DatosAuditoriaComunes(
            entidad.Activo,
            entidad.FechaCreacion,
            entidad.FechaModificacion,
            entidad.FechaEliminacion,
            entidad.UsuarioCreacion,
            entidad.UsuarioModificacion,
            entidad.UsuarioEliminacion);
    }

    /// <summary>
    /// Convierte una entidad Inmueble a DTO
    /// </summary>
    public static InmuebleDto ConvertirInmuebleADto(Inmueble inmueble)
    {
        var auditoria = ExtraerDatosAuditoria(inmueble);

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
            Numeracion: inmueble.Numeracion,
            AnioConstruccion: inmueble.AnioConstruccion,
            NumeroPisos: inmueble.NumeroPisos,
            DistanciaMarMetros: inmueble.DistanciaMarMetros,
            EsRegionInsular: inmueble.EsRegionInsular,
            EsZonaUrbana: inmueble.EsZonaUrbana,
            CumpleValidaciones: inmueble.CumpleValidaciones,
            Observaciones: inmueble.Observaciones,
            DetalleEstructura: inmueble.DetalleEstructura,
            Activo: auditoria.Activo,
            FechaCreacion: auditoria.FechaCreacion,
            FechaModificacion: auditoria.FechaModificacion,
            FechaEliminacion: auditoria.FechaEliminacion,
            UsuarioCreacion: auditoria.UsuarioCreacion,
            UsuarioModificacion: auditoria.UsuarioModificacion,
            UsuarioEliminacion: auditoria.UsuarioEliminacion);
    }

    /// <summary>
    /// Construye el nombre completo del interviniente.
    /// Cuando es empresa (RazonSocial con valor), siempre usa la razón social y no el nombre/apellido.
    /// Para persona natural, usa Nombres + Apellidos.
    /// </summary>
    public static string ConstruirNombreCompleto(EntidadesCliente.Interviniente interviniente)
    {
        if (!string.IsNullOrWhiteSpace(interviniente.RazonSocial))
        {
            return interviniente.RazonSocial.Trim();
        }

        if (!string.IsNullOrWhiteSpace(interviniente.Nombres) ||
            !string.IsNullOrWhiteSpace(interviniente.Apellidos))
        {
            return $"{interviniente.Nombres} {interviniente.Apellidos}".Trim();
        }

        return string.Empty;
    }

    /// <summary>
    /// Datos comunes del interviniente usados en varios DTOs (evita duplicación de mapeo).
    /// </summary>
    private sealed record DatosIntervinienteComunes(
        Guid IdIntervinientes,
        string? NumeroIdentificacion,
        string? TipoIdentificacion,
        string? Nombres,
        string? Apellidos,
        string? NombreCompleto,
        string? CorreoElectronico,
        string? Telefono,
        string? Celular,
        string? IdCatProvincia,
        string? IdCatCiudad,
        string? Direccion);

    /// <summary>
    /// Propiedades de auditoría comunes en entidades (evita duplicación de mapeo)
    /// </summary>
    private sealed record DatosAuditoriaComunes(
        bool Activo,
        DateTime FechaCreacion,
        DateTime? FechaModificacion,
        DateTime? FechaEliminacion,
        string? UsuarioCreacion,
        string? UsuarioModificacion,
        string? UsuarioEliminacion);

    /// <summary>
    /// Mapea un interviniente a los datos comunes reutilizados en ClienteIntervinienteDtoBase y FacturacionDto.
    /// </summary>
    private static DatosIntervinienteComunes MapearIntervinienteADatosComunes(EntidadesCliente.Interviniente interviniente)
    {
        var nombreCompleto = ConstruirNombreCompleto(interviniente);
        return new DatosIntervinienteComunes(
            interviniente.IdIntervinientes,
            interviniente.NumeroIdentificacion,
            interviniente.IdCatTipoIdentificacion,
            interviniente.Nombres,
            interviniente.Apellidos,
            nombreCompleto,
            interviniente.CorreoElectronico,
            interviniente.Telefono,
            interviniente.Celular,
            interviniente.IdCatProvincia,
            interviniente.IdCatCiudad,
            interviniente.Direccion);
    }

    /// <summary>
    /// Crea un ClienteIntervinienteDtoBase a partir de un Cliente e Interviniente
    /// </summary>
    private static ClienteIntervinienteDtoBase CrearClienteIntervinienteDtoBase(
        EntidadesCliente.Cliente cliente,
        EntidadesCliente.Interviniente interviniente)
    {
        var datos = MapearIntervinienteADatosComunes(interviniente);

        return new ClienteIntervinienteDtoBase(
            IdClientes: cliente.IdClientes,
            IdIntervinientes: datos.IdIntervinientes,
            NumeroIdentificacion: datos.NumeroIdentificacion,
            TipoIdentificacion: datos.TipoIdentificacion,
            Nombres: datos.Nombres,
            Apellidos: datos.Apellidos,
            NombreCompleto: datos.NombreCompleto,
            CorreoElectronico: datos.CorreoElectronico,
            Telefono: datos.Telefono,
            Celular: datos.Celular,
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
            IdCatProvincia: datos.IdCatProvincia,
            IdCatCiudad: datos.IdCatCiudad,
            Direccion: datos.Direccion);
    }

    /// <summary>
    /// Crea un TitularDto a partir de un Cliente e Interviniente
    /// </summary>
    public static TitularDto CrearTitularDto(
        EntidadesCliente.Cliente cliente,
        EntidadesCliente.Interviniente interviniente)
    {
        var baseDto = CrearClienteIntervinienteDtoBase(cliente, interviniente);
        return TitularDto.FromBase(baseDto);
    }

    /// <summary>
    /// Crea un ContratanteDto a partir de un Cliente e Interviniente
    /// </summary>
    public static ContratanteDto CrearContratanteDto(
        EntidadesCliente.Cliente cliente,
        EntidadesCliente.Interviniente interviniente)
    {
        var baseDto = CrearClienteIntervinienteDtoBase(cliente, interviniente);
        return ContratanteDto.FromBase(baseDto, interviniente.RazonSocial, interviniente.GiroNegocio);
    }

    /// <summary>
    /// Crea un FacturacionDto a partir de un Interviniente
    /// </summary>
    public static FacturacionDto CrearFacturacionDto(EntidadesCliente.Interviniente interviniente)
    {
        var datos = MapearIntervinienteADatosComunes(interviniente);

        return new FacturacionDto(
            datos.IdIntervinientes,
            datos.NumeroIdentificacion,
            datos.TipoIdentificacion,
            datos.Nombres,
            datos.Apellidos,
            datos.NombreCompleto,
            interviniente.RazonSocial,
            datos.CorreoElectronico,
            datos.Telefono,
            datos.Celular,
            datos.IdCatProvincia,
            datos.IdCatCiudad,
            datos.Direccion);
    }

    /// <summary>
    /// Convierte una entidad Documento a DTO
    /// </summary>
    public static DocumentoDto ConvertirDocumentoADto(Documento documento)
    {
        var auditoria = ExtraerDatosAuditoria(documento);

        return new DocumentoDto(
            IdDocumentos: documento.IdDocumentos,
            IdVentas: documento.IdVentas,
            IdCatTipoDocumento: documento.IdCatTipoDocumento,
            NumeroCertificado: documento.NumeroCertificado,
            Repositorio: documento.Repositorio,
            NombreArchivo: documento.NombreArchivo,
            Extension: documento.Extension,
            Tamanio: documento.Tamanio,
            IdCatEstadoDocumento: documento.IdCatEstadoDocumento,
            IdGeneradoPorUsuario: documento.IdGeneradoPorUsuario,
            FechaGeneracion: documento.FechaGeneracion,
            ReferenciaExterna: documento.ReferenciaExterna,
            IdContratoAffinity: documento.IdContratoAffinity,
            CodigoDigitalizacion: documento.CodigoDigitalizacion,
            Activo: auditoria.Activo,
            FechaCreacion: auditoria.FechaCreacion,
            FechaModificacion: auditoria.FechaModificacion,
            FechaEliminacion: auditoria.FechaEliminacion,
            UsuarioCreacion: auditoria.UsuarioCreacion ?? string.Empty,
            UsuarioModificacion: auditoria.UsuarioModificacion,
            UsuarioEliminacion: auditoria.UsuarioEliminacion);
    }

    /// <summary>
    /// Convierte un método de pago del cliente a DTO
    /// Mapea las propiedades básicas de la entidad al DTO y asocia el ID de la venta
    /// </summary>
    /// <param name="metodoPagoCliente">Entidad de método de pago del cliente a convertir</param>
    /// <param name="idVentas">Identificador único de la venta para asociar el método de pago</param>
    /// <returns>DTO del método de pago con las propiedades mapeadas</returns>
    public static MetodoPagoDto ConvertirMetodoPagoClienteADto(EntidadesCliente.MetodoPagoCliente metodoPagoCliente, Guid idVentas)
    {
        return new MetodoPagoDto
        {
            IdMetodosPago = metodoPagoCliente.IdMetodosPago,
            IdVentas = idVentas,
            IdCatTipoMetodoPago = metodoPagoCliente.IdCatTipoMetodoPago,
            InformacionMetodoPago = metodoPagoCliente.InformacionMetodoPago,
            Observaciones = metodoPagoCliente.Observaciones,
            Activo = metodoPagoCliente.Activo,
            FechaCreacion = metodoPagoCliente.FechaCreacion
        };
    }
}
