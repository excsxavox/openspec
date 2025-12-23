using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;

/// <summary>
/// Servicio para transformar parámetros según configuración de catálogos
/// </summary>
public interface ITransformadorParametrosServicio
{
    Dictionary<string, string> Transformar(
        Dictionary<string, string> parametrosOriginales,
        CatalogoConfig config);
}

