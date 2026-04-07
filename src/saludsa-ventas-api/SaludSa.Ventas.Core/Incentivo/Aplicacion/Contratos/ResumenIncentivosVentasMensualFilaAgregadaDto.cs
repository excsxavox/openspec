namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Fila agregada devuelta por el puerto de infraestructura (antes de enriquecer con Usuarios / Perfil).
/// </summary>
public class ResumenIncentivosVentasMensualFilaAgregadaDto
{
    /// <summary>Usuario de la fila (vendedor o gerente según el informe).</summary>
    public Guid IdUsuario { get; set; }

    /// <summary>Ventas distintas con plan titular solo.</summary>
    public int VentasTitularSolo { get; set; }

    /// <summary>Ventas distintas con plan titular + familia.</summary>
    public int VentasTitularFamilia { get; set; }

    /// <summary>Total de ventas distintas en el mes.</summary>
    public int TotalVentas { get; set; }

    /// <summary>En informe gerente: tamaño del equipo; en vendedor suele ser 0.</summary>
    public int NumeroVendedores { get; set; }

    /// <summary>Indicador de presupuesto para vendedor; null en filas de gerente o sin dato.</summary>
    public bool? ConPresupuesto { get; set; }

    /// <summary>Perfil Nexsa desde zonificación, si existe.</summary>
    public Guid? IdPerfilNexsa { get; set; }

    /// <summary>
    /// <see langword="true"/> si la fila es agregación por gerente (informe gerente); <see langword="false"/> si es por vendedor.
    /// Permite aplicar motor de comisión ejecutivo solo donde corresponde aunque el <c>CodigoPerfil</c> del informe combine roles.
    /// </summary>
    public bool EsFilaInformeGerente { get; set; }

    /// <summary>Lugares distintos en las ventas agregadas de la fila.</summary>
    public List<Guid> IdsLugaresEnVentas { get; set; } = [];
}
