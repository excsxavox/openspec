using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;

/// <summary>
/// Implementación del servicio de dominio para construir jerarquía de compañías
/// </summary>
public class ServicioJerarquiaCompania : IServicioJerarquiaCompania
{
    private readonly ICompaniaRepositorio _companiaRepositorio;
    private readonly ICompaniaRolRepositorio _companiaRolRepositorio;
    private readonly IJerarquiaRolRepositorio _jerarquiaRolRepositorio;

    public ServicioJerarquiaCompania(
        ICompaniaRepositorio companiaRepositorio,
        ICompaniaRolRepositorio companiaRolRepositorio,
        IJerarquiaRolRepositorio jerarquiaRolRepositorio)
    {
        _companiaRepositorio = companiaRepositorio;
        _companiaRolRepositorio = companiaRolRepositorio;
        _jerarquiaRolRepositorio = jerarquiaRolRepositorio;
    }

    public async Task<ICompaniaComponente> ConstruirJerarquiaAsync(Guid idCompaniaRaiz, CancellationToken cancellationToken = default)
    {
        // Obtener la compañía raíz
        var companiaRaiz = await _companiaRepositorio.ObtenerPorIdAsync(idCompaniaRaiz, cancellationToken);
        if (companiaRaiz == null)
        {
            throw new InvalidOperationException($"No se encontró la compañía con ID: {idCompaniaRaiz}");
        }

        // Obtener los roles de la compañía raíz
        var rolesRaiz = await _companiaRolRepositorio.ObtenerPorCompaniaAsync(idCompaniaRaiz, cancellationToken);
        
        if (!rolesRaiz.Any())
        {
            // Si no tiene roles, es una hoja
            return new CompaniaHoja(companiaRaiz.IdCompania, companiaRaiz.CodigoCompania, companiaRaiz.RazonSocial);
        }

        // Crear el composite raíz
        var raizComposite = new CompaniaComposite(
            companiaRaiz.IdCompania,
            companiaRaiz.CodigoCompania,
            companiaRaiz.RazonSocial);

        // Construir la jerarquía recursivamente desde los roles
        var companiasProcesadas = new HashSet<Guid> { idCompaniaRaiz };
        
        foreach (var companiaRol in rolesRaiz.Where(cr => cr.Activo))
        {
            await ConstruirJerarquiaDesdeRolAsync(
                companiaRol.IdRol,
                raizComposite,
                companiasProcesadas,
                cancellationToken);
        }

        return raizComposite;
    }

    private async Task ConstruirJerarquiaDesdeRolAsync(
        Guid idRol,
        CompaniaComposite padreComposite,
        HashSet<Guid> companiasProcesadas,
        CancellationToken cancellationToken)
    {
        // Obtener los roles hijos
        var rolesHijos = await _jerarquiaRolRepositorio.ObtenerHijosAsync(idRol, cancellationToken);

        foreach (var rolHijo in rolesHijos.Where(r => r.Activo))
        {
            // Obtener todas las compañías que tienen este rol
            var companiasConRol = await _companiaRolRepositorio.ObtenerPorRolAsync(rolHijo.IdRol, cancellationToken);
            
            foreach (var companiaRol in companiasConRol.Where(cr => cr.Activo))
            {
                var idCompaniaHija = companiaRol.IdCompania;

                // Evitar ciclos infinitos
                if (companiasProcesadas.Contains(idCompaniaHija))
                {
                    continue;
                }

                companiasProcesadas.Add(idCompaniaHija);

                // Obtener la compañía hija
                var companiaHija = await _companiaRepositorio.ObtenerPorIdAsync(idCompaniaHija, cancellationToken);
                if (companiaHija == null || !companiaHija.Activo)
                {
                    continue;
                }

                // Verificar si esta compañía tiene más roles hijos
                var rolesCompaniaHija = await _companiaRolRepositorio.ObtenerPorCompaniaAsync(idCompaniaHija, cancellationToken);
                
                // Verificar si tiene roles hijos
                var tieneHijos = false;
                foreach (var cr in rolesCompaniaHija.Where(cr => cr.Activo))
                {
                    var hijos = await _jerarquiaRolRepositorio.ObtenerHijosAsync(cr.IdRol, cancellationToken);
                    if (hijos.Any(r => r.Activo))
                    {
                        tieneHijos = true;
                        break;
                    }
                }

                if (tieneHijos)
                {
                    // Crear un composite para la compañía hija
                    var hijoComposite = new CompaniaComposite(
                        companiaHija.IdCompania,
                        companiaHija.CodigoCompania,
                        companiaHija.RazonSocial);

                    padreComposite.AgregarHijo(hijoComposite);

                    // Construir recursivamente desde los roles de la compañía hija
                    foreach (var cr in rolesCompaniaHija.Where(cr => cr.Activo))
                    {
                        await ConstruirJerarquiaDesdeRolAsync(
                            cr.IdRol,
                            hijoComposite,
                            companiasProcesadas,
                            cancellationToken);
                    }
                }
                else
                {
                    // Es una hoja
                    var hoja = new CompaniaHoja(
                        companiaHija.IdCompania,
                        companiaHija.CodigoCompania,
                        companiaHija.RazonSocial);
                    padreComposite.AgregarHijo(hoja);
                }
            }
        }
    }
}

