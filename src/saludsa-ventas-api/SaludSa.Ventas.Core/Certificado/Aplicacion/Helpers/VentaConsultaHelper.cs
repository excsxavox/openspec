using System.Linq.Expressions;
using SaludSa.Ventas.Core.Certificado.Entidades;
using ClienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;
using IntervinienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Interviniente;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper para consultas comunes de ventas
/// Reduce duplicación de código en casos de uso
/// </summary>
public static class VentaConsultaHelper
{
    /// <summary>
    /// Código de catálogo para estado de venta completado.
    /// </summary>
    public const string CodigoEstadoCompletado = "COMPLETADO";

    /// <summary>
    /// GUID del catálogo para estado de venta "Completado" (alternativa al código "COMPLETADO").
    /// </summary>
    public static readonly Guid IdCatEstadoCompletadoGuid = new("87A8C705-9027-427A-8896-7FEF80AC75EB");

    /// <summary>
    /// Códigos y GUID aceptados como estado "completado" para filtros (lista para IdsCatEstado).
    /// Incluye GUID en mayúsculas y minúsculas por si la BD almacena con distinta grafía.
    /// </summary>
    public static readonly IReadOnlyList<string> IdsCatEstadoCompletado = new[]
    {
        CodigoEstadoCompletado,
        "87A8C705-9027-427A-8896-7FEF80AC75EB",
        "87a8c705-9027-427a-8896-7fef80ac75eb"
    };

    /// <summary>
    /// Obtiene la expresión para filtrar ventas activas con estados específicos
    /// </summary>
    public static Expression<Func<Venta, bool>> EsVentaActivaConEstadosValidos()
    {
        return v => v.Activo &&
                   (v.IdCatEstado == "ACTIVA" || v.IdCatEstado == CodigoEstadoCompletado || v.IdCatEstado == "APROBADO");
    }

    /// <summary>
    /// Verifica si un estado de venta es considerado activo
    /// </summary>
    public static bool EsEstadoVentaActivo(string? idCatEstado)
    {
        return idCatEstado == "ACTIVA" || idCatEstado == CodigoEstadoCompletado || idCatEstado == "APROBADO";
    }

    /// <summary>
    /// Verifica si el estado de venta es "completado" (código COMPLETADO o GUID del catálogo).
    /// </summary>
    public static bool EsEstadoCompletado(string? idCatEstado)
    {
        if (string.IsNullOrWhiteSpace(idCatEstado))
        {
            return false;
        }

        var valor = idCatEstado.Trim();
        if (string.Equals(valor, CodigoEstadoCompletado, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return Guid.TryParse(valor, out var guid) && guid == IdCatEstadoCompletadoGuid;
    }

    /// <summary>
    /// Filtra clientes activos y obtiene sus IDs
    /// </summary>
    public static IEnumerable<Guid> ObtenerIdsClientesActivos(IEnumerable<ClienteEntity> clientes)
    {
        return clientes.Where(c => c.Activo).Select(c => c.IdClientes);
    }

    /// <summary>
    /// Determina si un interviniente es cliente natural (sin razón social)
    /// </summary>
    public static bool EsClienteNatural(IntervinienteEntity? interviniente)
    {
        return interviniente != null && string.IsNullOrWhiteSpace(interviniente.RazonSocial);
    }

    /// <summary>
    /// Determina si un interviniente es cliente natural basándose en su razón social
    /// </summary>
    public static bool EsClienteNatural(string? razonSocial)
    {
        return string.IsNullOrWhiteSpace(razonSocial);
    }

}
