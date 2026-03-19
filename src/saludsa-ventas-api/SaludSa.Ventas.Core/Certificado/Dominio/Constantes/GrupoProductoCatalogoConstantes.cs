namespace SaludSa.Ventas.Core.Certificado.Dominio.Constantes;

/// <summary>
/// Códigos de catálogo para resolver el IdGrupoProducto de la venta sin hardcodear IDs.
/// </summary>
public static class GrupoProductoCatalogoConstantes
{
    /// <summary>
    /// Código del catálogo maestro cuyos detalles definen variables con <c>CodigoVariable</c> y el id numérico en <c>CodigoAffinity</c>.
    /// </summary>
    public const string CodigoCatalogoGrupoProductoVentaEspecial = "VENTA_GRUPO_PRODUCTO_ESPECIAL";

    /// <summary>
    /// Código de variable del detalle que identifica el grupo Familia Protegida Nómina; su CodigoAffinity debe ser el IdGrupoProducto.
    /// </summary>
    public const string CodigoVariableFamiliaProtegidaNomina = "FAMILIA_PROTEGIDA_NOMINA";

    /// <summary>
    /// Fragmento del nombre de grupo en catálogo de planes (Affinity) para identificar Familia Protegida Nómina.
    /// </summary>
    public const string TextoParcialNombreGrupoFamiliaProtegida = "Familia Protegida";

    /// <summary>
    /// Fragmento de nómina con tilde en el nombre del grupo.
    /// </summary>
    public const string TextoParcialNombreGrupoNominaConTilde = "Nómina";

    /// <summary>
    /// Fragmento de nómina sin tilde en el nombre del grupo.
    /// </summary>
    public const string TextoParcialNombreGrupoNominaSinTilde = "Nomina";
}
