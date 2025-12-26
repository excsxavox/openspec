namespace SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;

/// <summary>
/// Servicio para determinar códigos de error y status HTTP
/// </summary>
public interface IDeterminadorErrorServicio
{
    string DeterminarCodigoError(string? mensajeError);
    int DeterminarStatusCode(string codigoError);
}

