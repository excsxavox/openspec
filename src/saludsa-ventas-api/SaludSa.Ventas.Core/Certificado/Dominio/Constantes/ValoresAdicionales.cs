using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Constantes;

/// <summary>
/// Constantes para valores adicionales repetidos (S1192)
/// </summary>
public static class ValoresAdicionales
{
    public const string Cedula = "CED";
    public const string Cel = "CEL";
    public const string Tel = "TEL";
    public const string Null = "null";
    public const int VendedorIdAffinityFallback = 227;
    
    /// <summary>
    /// IdTipoCliente = 1 cuando el contratante y el titular son la misma persona
    /// </summary>
    public const int IdTipoClienteMismoContratanteTitular = 1;
    
    /// <summary>
    /// IdTipoCliente = 2 cuando el contratante y el titular son personas diferentes
    /// </summary>
    public const int IdTipoClienteContratanteTitularDiferentes = 2;

    /// <summary>
    /// Valor a enviar cuando el interviniente no tiene dirección (generar certificado / Affinity).
    /// </summary>
    public const string DireccionSinEspecificar = "N/A";

    /// <summary>
    /// Código de tipo de cuenta en catálogo cuando se registra persona sin método de pago (ej. Familia Protegida Nómina).
    /// Debe existir en catálogos y mapear a <c>tipoCuentaId</c> en Affinity.
    /// </summary>
    public const string TipoCuentaRegistroPersonaSinMetodoPagoNomina = "AHORROS";

    /// <summary>
    /// Número de cuenta placeholder cuando el cobro es por nómina y aún no hay débito capturado en venta.
    /// </summary>
    public const string NumeroCuentaRegistroPersonaSinMetodoPagoNomina = "0";

    /// <summary>
    /// Apellido enviado a Affinity cuando el titular/contratante es empresa (solo razón social) o falta apellido natural.
    /// </summary>
    public const string ApellidoPlaceholderTitularEmpresaAffinity = "N/A";

    /// <summary>
    /// Calcula el idTipoCliente comparando los IDs de cliente contratante y titular de la venta
    /// </summary>
    /// <param name="venta">Venta con los IDs de contratante y titular</param>
    /// <returns>1 si son iguales, 2 si son diferentes</returns>
    public static long CalcularIdTipoCliente(Venta venta)
    {
        return venta.IdClienteTipoContratante == venta.IdClienteTipoTitular
            ? IdTipoClienteMismoContratanteTitular
            : IdTipoClienteContratanteTitularDiferentes;
    }
}
