using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;

/// <summary>
/// Servicio de dominio para construir jerarquía de lugares usando el patrón Composite
/// </summary>
public interface IServicioJerarquiaLugar
{
    /// <summary>
    /// Construye la jerarquía completa de lugares de una compañía
    /// </summary>
    /// <param name="idCompania">ID de la compañía</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de componentes de lugar (raíces) con sus jerarquías</returns>
    Task<List<ILugarComponente>> ConstruirJerarquiaPorCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default);

    /// <summary>
    /// Construye la jerarquía desde un lugar raíz específico
    /// </summary>
    /// <param name="idLugarRaiz">ID del lugar raíz</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Componente de lugar con su jerarquía</returns>
    Task<ILugarComponente> ConstruirJerarquiaDesdeLugarAsync(Guid idLugarRaiz, CancellationToken cancellationToken = default);
}

