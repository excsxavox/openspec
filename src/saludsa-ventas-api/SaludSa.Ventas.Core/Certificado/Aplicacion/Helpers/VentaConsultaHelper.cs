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
    /// Obtiene la expresión para filtrar ventas activas con estados específicos
    /// </summary>
    public static Expression<Func<Venta, bool>> EsVentaActivaConEstadosValidos()
    {
        return v => v.Activo &&
                   (v.IdCatEstado == "ACTIVA" || v.IdCatEstado == "COMPLETADO" || v.IdCatEstado == "APROBADO");
    }

    /// <summary>
    /// Verifica si un estado de venta es considerado activo
    /// </summary>
    public static bool EsEstadoVentaActivo(string? idCatEstado)
    {
        return idCatEstado == "ACTIVA" || idCatEstado == "COMPLETADO" || idCatEstado == "APROBADO";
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
