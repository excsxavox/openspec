using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Servicios;

/// <summary>
/// Implementación del servicio de aplicación para construir jerarquía de zonas
/// </summary>
public class ServicioJerarquiaZona : IServicioJerarquiaZona
{
    private readonly IJerarquiaZonaRepositorio _jerarquiaZonaRepositorio;

    public ServicioJerarquiaZona(IJerarquiaZonaRepositorio jerarquiaZonaRepositorio)
    {
        _jerarquiaZonaRepositorio = jerarquiaZonaRepositorio;
    }

    public async Task<List<IZonaComponente>> ConstruirJerarquiaPorCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default)
    {
        // Obtener todas las zonas raíz de la compañía
        var zonasRaiz = await _jerarquiaZonaRepositorio.ObtenerRaicesPorCompaniaAsync(idCompania, cancellationToken);

        if (zonasRaiz.Count == 0)
        {
            return new List<IZonaComponente>();
        }

        // Obtener todas las zonas de la compañía para construir el árbol completo
        var todasLasZonas = await _jerarquiaZonaRepositorio.ObtenerPorCompaniaAsync(idCompania, cancellationToken);

        // Construir la jerarquía para cada raíz
        var resultado = new List<IZonaComponente>();

        foreach (var zonaRaiz in zonasRaiz)
        {
            var componenteRaiz = await ConstruirComponenteDesdeZonaAsync(zonaRaiz, todasLasZonas, cancellationToken);
            resultado.Add(componenteRaiz);
        }

        return resultado;
    }

    public async Task<IZonaComponente> ConstruirJerarquiaDesdeZonaAsync(Guid idZonaRaiz, CancellationToken cancellationToken = default)
    {
        var zonaRaiz = await _jerarquiaZonaRepositorio.ObtenerPorIdAsync(idZonaRaiz, cancellationToken);
        
        if (zonaRaiz == null)
        {
            throw new InvalidOperationException($"No se encontró la zona con ID: {idZonaRaiz}");
        }

        if (!zonaRaiz.Activo)
        {
            throw new InvalidOperationException($"La zona con ID {idZonaRaiz} no está activa");
        }

        // Obtener todas las zonas de la compañía para construir el árbol completo
        var todasLasZonas = await _jerarquiaZonaRepositorio.ObtenerPorCompaniaAsync(zonaRaiz.IdCompania, cancellationToken);

        return await ConstruirComponenteDesdeZonaAsync(zonaRaiz, todasLasZonas, cancellationToken);
    }

    private static async Task<IZonaComponente> ConstruirComponenteDesdeZonaAsync(
        JerarquiaZona zona,
        List<JerarquiaZona> todasLasZonas,
        CancellationToken cancellationToken)
    {
        // Obtener los hijos directos de esta zona
        var hijosDirectos = todasLasZonas
            .Where(z => z.IdZonaPadre == zona.IdZona && z.Activo)
            .OrderBy(z => z.Nivel)
            .ThenBy(z => z.NombreZona)
            .ToList();

        // Si no tiene hijos, es una hoja
        if (hijosDirectos.Count == 0)
        {
            return FabricaZonaHoja.Crear(new DatosZonaHoja(
                zona.IdZona,
                zona.IdCompania,
                zona.IdZonaPadre,
                zona.TipoZona,
                zona.NombreZona,
                zona.RutaZona,
                zona.Nivel,
                zona.Activo,
                zona.IdAffinity));
        }

        // Si tiene hijos, es un composite
        var composite = FabricaZonaComposite.Crear(new DatosZonaComposite(
            zona.IdZona,
            zona.IdCompania,
            zona.IdZonaPadre,
            zona.TipoZona,
            zona.NombreZona,
            zona.RutaZona,
            zona.Nivel,
            zona.Activo,
            zona.IdAffinity));

        // Construir recursivamente los hijos
        foreach (var hijo in hijosDirectos)
        {
            var componenteHijo = await ConstruirComponenteDesdeZonaAsync(hijo, todasLasZonas, cancellationToken);
            composite.AgregarHijo(componenteHijo);
        }

        return composite;
    }
}
