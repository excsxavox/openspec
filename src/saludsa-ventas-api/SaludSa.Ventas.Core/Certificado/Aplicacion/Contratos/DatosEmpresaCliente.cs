namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

/// <summary>
/// Agrupa el identificador de empresa (Affinity) y el tipo de cliente para la generación del certificado
/// </summary>
/// <param name="IdEmpresa">Identificador de la empresa en Affinity</param>
/// <param name="IdTipoCliente">Identificador del tipo de cliente (1 si contratante == titular, 2 si son diferentes)</param>
public sealed record DatosEmpresaCliente(
    int? IdEmpresa,
    long IdTipoCliente);
