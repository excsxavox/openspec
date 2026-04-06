using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;

/// <summary>
/// Datos para crear o actualizar un presupuesto de incentivos.
/// </summary>
/// <param name="IdCompania">Identificador del tenant de negocio (IdTenant de CompaniaNegocio)</param>
/// <param name="IdLugar">Identificador del lugar</param>
/// <param name="Mes">Mes de referencia del presupuesto</param>
/// <param name="NumeroVendedores">Número de vendedores</param>
/// <param name="NumeroEmpresas">Número de empresas</param>
/// <param name="NumeroGerente">Número de gerentes</param>
public record DatosPresupuesto(
    Guid IdCompania,
    Guid IdLugar,
    DateTime Mes,
    int NumeroVendedores,
    int NumeroEmpresas,
    int NumeroGerente);

/// <summary>
/// Entidad que representa un presupuesto del esquema Incentivos.Presupuesto
/// </summary>
public class Presupuesto : EntidadAuditableConCompania
{
    /// <summary>Identificador único del presupuesto</summary>
    public Guid IdPresupuesto { get; private set; }

    /// <summary>Identificador del lugar</summary>
    public Guid IdLugar { get; private set; }

    /// <summary>Mes de referencia del presupuesto</summary>
    public DateTime Mes { get; private set; }

    /// <summary>Número de vendedores</summary>
    public int NumeroVendedores { get; private set; }

    /// <summary>Número de empresas</summary>
    public int NumeroEmpresas { get; private set; }

    /// <summary>Número de gerentes</summary>
    public int NumeroGerente { get; private set; }

    /// <summary>
    /// Constructor para Entity Framework
    /// </summary>
    private Presupuesto()
    {
    }

    /// <summary>
    /// Crea un nuevo presupuesto de incentivos
    /// </summary>
    /// <param name="datos">Datos del presupuesto</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la creación</param>
    public Presupuesto(DatosPresupuesto datos, string usuarioAuditoria)
    {
        ArgumentNullException.ThrowIfNull(datos);
        ValidarDatos(datos);

        IdPresupuesto = Guid.NewGuid();
        EstablecerCompania(datos.IdCompania);
        IdLugar = datos.IdLugar;
        Mes = datos.Mes;
        NumeroVendedores = datos.NumeroVendedores;
        NumeroEmpresas = datos.NumeroEmpresas;
        NumeroGerente = datos.NumeroGerente;

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza los datos del presupuesto
    /// </summary>
    /// <param name="datos">Datos actualizados</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la modificación</param>
    public void Actualizar(DatosPresupuesto datos, string usuarioAuditoria)
    {
        ArgumentNullException.ThrowIfNull(datos);
        ValidarDatos(datos);

        EstablecerCompania(datos.IdCompania);
        IdLugar = datos.IdLugar;
        Mes = datos.Mes;
        NumeroVendedores = datos.NumeroVendedores;
        NumeroEmpresas = datos.NumeroEmpresas;
        NumeroGerente = datos.NumeroGerente;

        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Realiza soft delete del presupuesto
    /// </summary>
    /// <param name="usuarioAuditoria">Usuario que realiza la eliminación lógica</param>
    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    private static void ValidarDatos(DatosPresupuesto datos)
    {
        if (datos.IdCompania == Guid.Empty)
            throw new ArgumentException("El IdCompania no puede ser un Guid vacío", nameof(datos));
        if (datos.IdLugar == Guid.Empty)
            throw new ArgumentException("El IdLugar no puede ser un Guid vacío", nameof(datos));
    }
}
