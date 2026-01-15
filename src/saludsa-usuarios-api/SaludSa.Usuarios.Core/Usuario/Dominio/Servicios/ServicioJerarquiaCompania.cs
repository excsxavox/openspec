using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;

/// <summary>
/// Implementación del servicio de dominio para construir jerarquía de compañías
/// La jerarquía se construye directamente desde CompaniaNegocio sin necesidad de JerarquiaRol
/// </summary>
public class ServicioJerarquiaCompania : IServicioJerarquiaCompania
{
    private readonly ICompaniaRepositorio _companiaRepositorio;
    private readonly ICompaniaNegocioRepositorio _companiaNegocioRepositorio;

    public ServicioJerarquiaCompania(
        ICompaniaRepositorio companiaRepositorio,
        ICompaniaNegocioRepositorio companiaNegocioRepositorio)
    {
        _companiaRepositorio = companiaRepositorio;
        _companiaNegocioRepositorio = companiaNegocioRepositorio;
    }

    public async Task<ICompaniaComponente> ConstruirJerarquiaAsync(Guid idCompaniaRaiz, CancellationToken cancellationToken = default)
    {
        // Obtener la compañía raíz
        var companiaRaiz = await _companiaRepositorio.ObtenerPorIdAsync(idCompaniaRaiz, cancellationToken);
        if (companiaRaiz == null)
        {
            throw new InvalidOperationException($"No se encontró la compañía con ID: {idCompaniaRaiz}");
        }

        // Obtener los negocios de la compañía raíz
        var negociosRaiz = await _companiaNegocioRepositorio.ObtenerPorCompaniaAsync(idCompaniaRaiz, cancellationToken);
        
        if (negociosRaiz.Count == 0)
        {
            // Si no tiene negocios, es una hoja
            return new CompaniaHoja(companiaRaiz.IdCompania, companiaRaiz.CodigoCompania, companiaRaiz.RazonSocial);
        }

        // Crear el composite raíz
        var raizComposite = new CompaniaComposite(
            companiaRaiz.IdCompania,
            companiaRaiz.CodigoCompania,
            companiaRaiz.RazonSocial);

        // Construir la jerarquía recursivamente desde las relaciones de negocio
        var companiasProcesadas = new HashSet<Guid> { idCompaniaRaiz };
        
        foreach (var companiaNegocio in negociosRaiz.Where(cn => cn.Activo))
        {
            // Si tiene compañía relacionada, construir jerarquía desde ahí
            if (companiaNegocio.IdCompaniaRelacionada.HasValue)
            {
                await ConstruirJerarquiaDesdeCompaniaAsync(
                    companiaNegocio.IdCompaniaRelacionada.Value,
                    raizComposite,
                    companiasProcesadas,
                    cancellationToken);
            }
        }

        return raizComposite;
    }

    private async Task ConstruirJerarquiaDesdeCompaniaAsync(
        Guid idCompania,
        CompaniaComposite padreComposite,
        HashSet<Guid> companiasProcesadas,
        CancellationToken cancellationToken)
    {
        // Evitar ciclos infinitos
        if (companiasProcesadas.Contains(idCompania))
        {
            return;
        }

        companiasProcesadas.Add(idCompania);

        // Obtener la compañía
        var compania = await _companiaRepositorio.ObtenerPorIdAsync(idCompania, cancellationToken);
        if (compania == null || !compania.Activo)
        {
            return;
        }

        // Obtener los negocios de esta compañía
        var negocios = await _companiaNegocioRepositorio.ObtenerPorCompaniaAsync(idCompania, cancellationToken);
        var negociosActivos = negocios.Where(cn => cn.Activo).ToList();

        // Verificar si tiene compañías relacionadas (hijos)
        var tieneHijos = negociosActivos.Any(cn => cn.IdCompaniaRelacionada.HasValue);

        if (tieneHijos)
        {
            // Crear un composite para la compañía
            var hijoComposite = new CompaniaComposite(
                compania.IdCompania,
                compania.CodigoCompania,
                compania.RazonSocial);

            padreComposite.AgregarHijo(hijoComposite);

            // Construir recursivamente desde las compañías relacionadas
            foreach (var negocio in negociosActivos.Where(cn => cn.IdCompaniaRelacionada.HasValue))
            {
                await ConstruirJerarquiaDesdeCompaniaAsync(
                    negocio.IdCompaniaRelacionada!.Value,
                    hijoComposite,
                    companiasProcesadas,
                    cancellationToken);
            }
        }
        else
        {
            // Es una hoja
            var hoja = new CompaniaHoja(
                compania.IdCompania,
                compania.CodigoCompania,
                compania.RazonSocial);
            padreComposite.AgregarHijo(hoja);
        }
    }
}

