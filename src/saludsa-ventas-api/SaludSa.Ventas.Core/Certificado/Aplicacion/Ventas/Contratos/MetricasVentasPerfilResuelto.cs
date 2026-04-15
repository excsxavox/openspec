namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Contratos;

/// <summary>
/// Perfil de métricas de ventas resuelto a partir de los códigos de componente del usuario.
/// </summary>
public enum MetricasVentasPerfilResuelto
{
    /// <summary>No se pudo determinar; solo se exponen las métricas básicas (día/semana/mes).</summary>
    Desconocido = 0,

    /// <summary>Métricas de asesor/vendedor.</summary>
    Vendedor = 1,

    /// <summary>Métricas de gerente de agencia (incluye agencia y propias).</summary>
    Gerente = 2,

    /// <summary>Métricas de comisiona (mismo bloque que vendedor/asesor).</summary>
    Comisiona = 3
}
