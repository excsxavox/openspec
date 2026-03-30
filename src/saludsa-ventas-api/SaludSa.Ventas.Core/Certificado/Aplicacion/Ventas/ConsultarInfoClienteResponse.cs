using System.Collections.Generic;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Response con información completa del cliente (reestructurado para el front: solo lo necesario).
/// </summary>
public record ConsultarInfoClienteResponse
{
    /// <summary>Datos generales del cliente (nombres, apellidos, identificación, etc.).</summary>
    public DatosGeneralesDto DatosGenerales { get; init; } = new();

    /// <summary>Información del producto/venta actual: póliza, estado, certificado, fechas, período, gracia, tarifa.</summary>
    public InformacionProductoDto? InformacionProducto { get; init; }

    /// <summary>Información del contratante de la venta: identificación, cuenta, banco, dirección, tipo cuenta.</summary>
    public IInformacionContratanteDto? InformacionContratante { get; init; }

    /// <summary>Información del titular de la venta: identificación, nombres, dirección (y datos de cuenta si aplica).</summary>
    public IInformacionTitularDto? InformacionTitular { get; init; }

    /// <summary>Datos de facturación: identificación, teléfono, nombres, email, dirección.</summary>
    public DatosFacturacionDto? DatosFacturacion { get; init; }

    /// <summary>Contactos del cliente.</summary>
    public DatosContactoDto DatosContacto { get; init; } = new();

    /// <summary>Direcciones domicilio y laboral.</summary>
    public DireccionDto DireccionDomicilio { get; init; } = new();
    public DireccionDto DireccionLaboral { get; init; } = new();

    /// <summary>Datos por sponsor (legacy).</summary>
    public List<ClientePorSponsorDto> DatosPorSponsor { get; init; } = new();

    /// <summary>Lista de sponsors con planes (para selector de producto en el front).</summary>
    public List<SponsorConPlanesDto> Sponsors { get; init; } = new();

    /// <summary>Opciones de catálogos para formularios (opcional).</summary>
    public OpcionesSelectsDto? OpcionesSelects { get; init; }
}

/// <summary>
/// Información del producto/venta para la ficha, separada por tema: venta, vendedor y documentación.
/// </summary>
public record InformacionProductoDto
{
    /// <summary>Datos de la venta: póliza, estado, certificado, vigencia, tarifa, producto/plan.</summary>
    public InformacionVentaDto Venta { get; init; } = new();

    /// <summary>Datos del vendedor: nombre y zona.</summary>
    public InformacionVendedorDto Vendedor { get; init; } = new();

    /// <summary>Datos de documentación: si tiene o no documentación asociada.</summary>
    public InformacionDocumentacionDto Documentacion { get; init; } = new();
}

/// <summary>
/// Información de la venta (póliza, estado, certificado, fechas, período, tarifa, coberturas).
/// </summary>
public record InformacionVentaDto
{
    public Guid IdVenta { get; init; }

    /// <summary>Número de póliza de la venta (<c>Ventas.Ventas.NumeroPoliza</c>); vacío si no está registrado.</summary>
    public string Poliza { get; init; } = string.Empty;
    public string Estado { get; init; } = string.Empty;
    public string Certificado { get; init; } = string.Empty;
    public string FechaCreacion { get; init; } = string.Empty;
    public string FechaVenta { get; init; } = string.Empty;
    public string FechaVence { get; init; } = string.Empty;
    public string Vence { get; init; } = string.Empty;
    /// <summary>Periodicidad de pago del contrato (ej. Mensual): texto desde catálogo PERIODICIDADES según <c>Ventas.IdCatPeriodicidadPago</c>; si no hay, respaldo desde <c>IdCatPeriodo</c>.</summary>
    public string Periodo { get; init; } = string.Empty;
    public string GraciaDias { get; init; } = string.Empty;
    public string Tarifa { get; init; } = string.Empty;
    public string Moneda { get; init; } = "USD";
    public string? Coverages { get; init; }
    public string? AssistanceServices { get; init; }
}

/// <summary>
/// Información del vendedor de la venta: IdVendedor (nombre desde tabla Usuarios), IdLugar de la venta (nombre desde tabla Lugares vía servicio de usuarios).
/// Si no existen en las tablas correspondientes se devuelven vacíos.
/// </summary>
public record InformacionVendedorDto
{
    /// <summary>ID del vendedor (IdVendedor de la venta).</summary>
    public Guid IdVendedor { get; init; }
    /// <summary>Nombre del vendedor desde tabla Usuarios (por IdVendedor). Vacío si no existe.</summary>
    public string NombreVendedor { get; init; } = string.Empty;
    /// <summary>ID del lugar de la venta (Venta.IdLugar). Guid.Empty si no tiene.</summary>
    public Guid IdLugar { get; init; }
    /// <summary>Nombre del lugar desde tabla Lugares (por Venta.IdLugar, vía servicio de usuarios). Vacío si no existe.</summary>
    public string NombreLugar { get; init; } = string.Empty;
}

/// <summary>
/// Información de documentación asociada a la venta (si tiene o no documentación).
/// </summary>
public record InformacionDocumentacionDto
{
    public bool SinDocumentacion { get; init; } = true;
}

/// <summary>
/// Contrato con los datos comunes de interviniente (contratante o titular).
/// </summary>
public interface IInformacionIntervinienteDto
{
    /// <summary>Número de identificación.</summary>
    string Identificacion { get; }
    /// <summary>Número de cuenta enmascarado.</summary>
    string NumeroCuentaEnmascarado { get; }
    /// <summary>Nombres y apellidos.</summary>
    string NombresApellidos { get; }
    /// <summary>Nombre del banco.</summary>
    string Banco { get; }
    /// <summary>Dirección.</summary>
    string Direccion { get; }
    /// <summary>Identificador de la ciudad (IdCatCiudad del interviniente).</summary>
    string IdCiudad { get; }
    /// <summary>Identificador de la provincia (IdCatProvincia del interviniente).</summary>
    string IdProvincia { get; }
    /// <summary>Parroquia si existe; null si no se tiene.</summary>
    string? Parroquia { get; }
    /// <summary>Identificador de género (IdCatGenero de la tabla Cliente).</summary>
    string? IdGenero { get; }
    /// <summary>Identificador de estado civil (IdCatEstadoCivil de la tabla Cliente).</summary>
    string? IdEstadoCivil { get; }
    /// <summary>Descripción del tipo de cuenta (ej. "CUENTA AHORROS", "TARJETA VISA").</summary>
    string TipoCuenta { get; }
    /// <summary>Indica si el medio de pago es tarjeta (crédito/débito).</summary>
    bool EsTarjeta { get; }
    /// <summary>Indica si el medio de pago es número de cuenta bancaria (ahorros, corriente, digital).</summary>
    bool EsNumeroCuenta { get; }
    /// <summary>Correo electrónico del interviniente (desde interviniente).</summary>
    string Email { get; }
    /// <summary>Fecha de nacimiento del cliente (tabla Cliente), formato dd/MM/yyyy; vacío si no existe.</summary>
    string FechaNacimiento { get; }
}

/// <summary>
/// Información del contratante (identificación, cuenta enmascarada, banco, dirección, IdCiudad, IdProvincia, parroquia si aplica, estado civil).
/// </summary>
public interface IInformacionContratanteDto : IInformacionIntervinienteDto
{
}

/// <summary>
/// Información del titular de la venta (identificación, nombres, dirección, ids ciudad/provincia, parroquia si aplica, estado civil; datos de cuenta si es el mismo que el contratante).
/// </summary>
public interface IInformacionTitularDto : IInformacionIntervinienteDto
{
}

/// <summary>
/// Datos comunes de interviniente (contratante o titular): identificación, cuenta, banco, dirección, ciudad, provincia, parroquia, género, estado civil, tipo de cuenta y correo.
/// </summary>
public record InformacionIntervinienteBaseDto : IInformacionContratanteDto, IInformacionTitularDto
{
    /// <summary>Número de identificación.</summary>
    public string Identificacion { get; init; } = string.Empty;
    /// <summary>Número de cuenta enmascarado.</summary>
    public string NumeroCuentaEnmascarado { get; init; } = string.Empty;
    /// <summary>Nombres y apellidos.</summary>
    public string NombresApellidos { get; init; } = string.Empty;
    /// <summary>Nombre del banco.</summary>
    public string Banco { get; init; } = string.Empty;
    /// <summary>Dirección.</summary>
    public string Direccion { get; init; } = string.Empty;
    /// <summary>Identificador de la ciudad (IdCatCiudad del interviniente).</summary>
    public string IdCiudad { get; init; } = string.Empty;
    /// <summary>Identificador de la provincia (IdCatProvincia del interviniente).</summary>
    public string IdProvincia { get; init; } = string.Empty;
    /// <summary>Parroquia si existe; null si no se tiene.</summary>
    public string? Parroquia { get; init; }
    /// <summary>Identificador de género (IdCatGenero de la tabla Cliente).</summary>
    public string? IdGenero { get; init; }
    /// <summary>Identificador de estado civil (IdCatEstadoCivil de la tabla Cliente).</summary>
    public string? IdEstadoCivil { get; init; }
    /// <summary>Descripción del tipo de cuenta (ej. "CUENTA AHORROS", "TARJETA VISA").</summary>
    public string TipoCuenta { get; init; } = string.Empty;
    /// <summary>Indica si el medio de pago es tarjeta (crédito/débito).</summary>
    public bool EsTarjeta { get; init; }
    /// <summary>Indica si el medio de pago es número de cuenta bancaria (ahorros, corriente, digital).</summary>
    public bool EsNumeroCuenta { get; init; }
    /// <summary>Correo electrónico del interviniente (desde interviniente).</summary>
    public string Email { get; init; } = string.Empty;
    /// <summary>Fecha de nacimiento del cliente (tabla Cliente), formato dd/MM/yyyy; vacío si no existe.</summary>
    public string FechaNacimiento { get; init; } = string.Empty;
}

/// <summary>
/// Datos de facturación (identificación, teléfono, nombres, email, dirección).
/// </summary>
public record DatosFacturacionDto
{
    public string Identificacion { get; init; } = string.Empty;
    public string Telefono { get; init; } = string.Empty;
    public string NombresApellidos { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Direccion { get; init; } = string.Empty;
}

/// <summary>
/// DTO con datos generales del cliente
/// </summary>
public record DatosGeneralesDto
{
    public string Nombres { get; init; } = string.Empty;
    public string Apellidos { get; init; } = string.Empty;

    /// <summary>Razón social (persona jurídica); vacío si no aplica.</summary>
    public string RazonSocial { get; init; } = string.Empty;
    public string IdProvincia { get; init; } = string.Empty;
    public string IdCiudad { get; init; } = string.Empty;
    public string? Parroquia { get; init; }
    public string IdGenero { get; init; } = string.Empty;
    public string FechaNacimiento { get; init; } = string.Empty;
    public string IdEstadoCivil { get; init; } = string.Empty;
    public string Identificacion { get; init; } = string.Empty;
    public string FechaFallecimiento { get; init; } = string.Empty;
    public string IdPaisOrigen { get; init; } = string.Empty;
    public string NumeroHijos { get; init; } = "0";
    /// <summary>Correo electrónico del cliente (desde interviniente o contactos).</summary>
    public string Correo { get; init; } = string.Empty;
}

/// <summary>
/// DTO con datos de contacto
/// </summary>
public record DatosContactoDto
{
    public List<ContactoInfoDto> Contactos { get; init; } = new();
}

/// <summary>
/// DTO de contacto para información del cliente
/// </summary>
public record ContactoInfoDto
{
    public string Id { get; init; } = string.Empty;
    public string TipoContacto { get; init; } = string.Empty;
    public string TipoTelefono { get; init; } = string.Empty;
    public string Numero { get; init; } = string.Empty;
}

/// <summary>
/// DTO de dirección
/// </summary>
public record DireccionDto
{
    public string CallePrincipal { get; init; } = string.Empty;
    public string CalleSecundaria { get; init; } = string.Empty;
    public string NumeroCasa { get; init; } = string.Empty;
    public string Sector { get; init; } = string.Empty;
    public string Referencia { get; init; } = string.Empty;

    /// <summary>Parroquia desde <c>ClienteDireccion.Parroquia</c> para esta fila de dirección.</summary>
    public string Parroquia { get; init; } = string.Empty;
}

/// <summary>
/// DTO con opciones de selects (catálogos)
/// </summary>
public record OpcionesSelectsDto
{
    public List<OpcionSelectDto> Provincias { get; init; } = new();
    public List<OpcionSelectDto> Ciudades { get; init; } = new();
    public List<OpcionSelectDto> Parroquias { get; init; } = new();
    public List<OpcionSelectDto> Generos { get; init; } = new();
    public List<OpcionSelectDto> EstadosCiviles { get; init; } = new();
    public List<OpcionSelectDto> Paises { get; init; } = new();
    public List<OpcionSelectDto> TiposContacto { get; init; } = new();
    public List<OpcionSelectDto> TiposTelefono { get; init; } = new();
}

/// <summary>
/// DTO de opción para selects
/// </summary>
public record OpcionSelectDto
{
    public string Value { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
}

/// <summary>
/// DTO que representa un sponsor con sus planes
/// </summary>
public record SponsorConPlanesDto
{
    /// <summary>
    /// Nombre del sponsor
    /// </summary>
    public string Nombre { get; init; } = string.Empty;

    /// <summary>
    /// Resumen de roles del cliente en este sponsor
    /// </summary>
    public ResumenSponsorDto Resumen { get; init; } = new();

    /// <summary>
    /// Lista de planes asociados al sponsor
    /// </summary>
    public List<PlanSponsorDto> Planes { get; init; } = new();
}

/// <summary>
/// DTO con resumen de roles del cliente por sponsor
/// </summary>
public record ResumenSponsorDto
{
    /// <summary>
    /// Cantidad de titulares
    /// </summary>
    public int Titulares { get; init; }

    /// <summary>
    /// Cantidad de contratantes
    /// </summary>
    public int Contratantes { get; init; }

    /// <summary>
    /// Total de registros
    /// </summary>
    public int Total { get; init; }
}

/// <summary>
/// DTO que representa un plan dentro de un sponsor
/// </summary>
public record PlanSponsorDto
{
    /// <summary>
    /// Nombre del plan
    /// </summary>
    public string NombrePlan { get; init; } = string.Empty;

    /// <summary>
    /// Código de la póliza
    /// </summary>
    public string CodigoPoliza { get; init; } = string.Empty;

    /// <summary>
    /// Estado del plan (Activo, Inactivo, etc.)
    /// </summary>
    public string Estado { get; init; } = string.Empty;

    /// <summary>
    /// Rol del cliente en este plan (Titular, Contratante)
    /// </summary>
    public string Rol { get; init; } = string.Empty;

    /// <summary>
    /// Información de la venta
    /// </summary>
    public VentaPlanDto Venta { get; init; } = new();

    /// <summary>
    /// Información de cobertura
    /// </summary>
    public CoberturaPlanDto Cobertura { get; init; } = new();

    /// <summary>
    /// Información de costos
    /// </summary>
    public CostosPlanDto Costos { get; init; } = new();

    /// <summary>
    /// Cantidad de dependientes asociados (opcional)
    /// </summary>
    public int? DependientesAsociados { get; init; }
}

/// <summary>
/// DTO con información de venta del plan
/// </summary>
public record VentaPlanDto
{
    /// <summary>
    /// Fecha de venta (formato: yyyy-MM-dd)
    /// </summary>
    public string FechaVenta { get; init; } = string.Empty;

    /// <summary>
    /// Número de certificado
    /// </summary>
    public string Certificado { get; init; } = string.Empty;
}

/// <summary>
/// DTO con información de cobertura del plan
/// </summary>
public record CoberturaPlanDto
{
    /// <summary>
    /// Fecha de inicio de cobertura (formato: yyyy-MM-dd)
    /// </summary>
    public string Desde { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de fin de cobertura (formato: yyyy-MM-dd)
    /// </summary>
    public string Hasta { get; init; } = string.Empty;
}

/// <summary>
/// DTO con información de costos del plan
/// </summary>
public record CostosPlanDto
{
    /// <summary>
    /// Tarifa del plan
    /// </summary>
    public decimal Tarifa { get; init; }

    /// <summary>
    /// Moneda (USD, EUR, etc.)
    /// </summary>
    public string Moneda { get; init; } = string.Empty;
}
