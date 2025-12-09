namespace SaludSa.Compartido.Aplicacion.Helpers;

using SaludSa.Compartido.Aplicacion.Contratos;

/// <summary>
/// Helper centralizado para construir respuestas API paginadas
/// </summary>
public static class RespuestaPaginadaHelper
{
    /// <summary>
    /// Crea una respuesta API exitosa con datos paginados
    /// </summary>
    /// <typeparam name="T">Tipo de elementos en la lista de datos</typeparam>
    /// <param name="datos">Lista de datos de la página actual</param>
    /// <param name="totalRegistros">Total de registros encontrados</param>
    /// <param name="paginaActual">Página actual (inicia en 1)</param>
    /// <param name="tamanoPagina">Tamaño de página (cantidad de registros por página)</param>
    /// <param name="mensaje">Mensaje opcional de la respuesta (por defecto: "Consulta completada")</param>
    /// <returns>RespuestaApi con estructura estándar de datos paginados</returns>
    public static RespuestaApi<DatosPaginados<T>> CrearRespuestaExito<T>(
        List<T> datos,
        int totalRegistros,
        int paginaActual,
        int tamanoPagina,
        string? mensaje = null)
    {
        var totalPaginas = tamanoPagina > 0 
            ? (int)Math.Ceiling(totalRegistros / (double)tamanoPagina)
            : 0;

        var informacionPaginacion = new InformacionPaginacion(
            totalRegistros: totalRegistros,
            paginaActual: paginaActual,
            tamanoPagina: tamanoPagina,
            totalPaginas: totalPaginas
        );

        var datosPaginados = new DatosPaginados<T>(
            datos: datos ?? new List<T>(),
            paginado: informacionPaginacion
        );

        // Generar mensaje por defecto si no se proporciona
        var mensajeFinal = mensaje ?? GenerarMensajePorDefecto(totalRegistros);

        return RespuestaApi<DatosPaginados<T>>.Exito(datosPaginados, mensajeFinal);
    }

    /// <summary>
    /// Crea una respuesta API exitosa con datos paginados usando información de paginación precalculada
    /// </summary>
    /// <typeparam name="T">Tipo de elementos en la lista de datos</typeparam>
    /// <param name="datos">Lista de datos de la página actual</param>
    /// <param name="informacionPaginacion">Información de paginación precalculada</param>
    /// <param name="mensaje">Mensaje opcional de la respuesta (por defecto: "Consulta completada")</param>
    /// <returns>RespuestaApi con estructura estándar de datos paginados</returns>
    public static RespuestaApi<DatosPaginados<T>> CrearRespuestaExito<T>(
        List<T> datos,
        InformacionPaginacion informacionPaginacion,
        string? mensaje = null)
    {
        var datosPaginados = new DatosPaginados<T>(
            datos: datos ?? new List<T>(),
            paginado: informacionPaginacion ?? new InformacionPaginacion()
        );

        var mensajeFinal = mensaje ?? GenerarMensajePorDefecto(informacionPaginacion?.TotalRegistros ?? 0);

        return RespuestaApi<DatosPaginados<T>>.Exito(datosPaginados, mensajeFinal);
    }

    /// <summary>
    /// Genera un mensaje por defecto basado en el total de registros
    /// </summary>
    private static string GenerarMensajePorDefecto(int totalRegistros)
    {
        return totalRegistros switch
        {
            0 => "Consulta completada. No se encontraron registros",
            1 => "Consulta completada. Se encontró 1 registro",
            _ => $"Consulta completada. Se encontraron {totalRegistros} registros"
        };
    }
}

