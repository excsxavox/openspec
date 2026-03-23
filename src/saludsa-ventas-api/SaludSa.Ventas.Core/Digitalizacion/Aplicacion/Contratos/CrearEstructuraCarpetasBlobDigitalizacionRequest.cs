namespace SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;

/// <summary>
/// Solicitud para crear en Blob Storage una carpeta raíz con subcarpetas ACTUALIZADOS, DESTINO y ELIMINADOS.
/// </summary>
/// <param name="NombreCarpetaRaiz">Nombre de la carpeta principal (sin barras); se sanitiza en el caso de uso.</param>
public record CrearEstructuraCarpetasBlobDigitalizacionRequest(string NombreCarpetaRaiz);
