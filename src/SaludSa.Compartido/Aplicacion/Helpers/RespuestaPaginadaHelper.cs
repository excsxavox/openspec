namespace SaludSa.Compartido.Aplicacion.Helpers;

using SaludSa.Compartido.Aplicacion.Contratos;

/// <summary>
/// Helper centralizado para construir respuestas API paginadas
/// Centraliza todos los cálculos de paginación (total de páginas, validaciones, etc.)
/// </summary>
public static class RespuestaPaginadaHelper
{
    /// <summary>
    /// Crea una respuesta API exitosa con datos paginados.
    /// Centraliza todos los cálculos de paginación: total de páginas, validaciones, normalizaciones.
    /// </summary>
    /// <typeparam name="T">Tipo de elementos en la lista de datos</typeparam>
    /// <param name="datos">Lista de datos de la página actual</param>
    /// <param name="totalRegistros">Total de registros encontrados en la consulta completa</param>
    /// <param name="paginaActual">Página actual solicitada (inicia en 1)</param>
    /// <param name="tamanoPagina">Tamaño de página solicitado (cantidad de registros por página)</param>
    /// <param name="mensaje">Mensaje opcional de la respuesta (por defecto: se genera automáticamente)</param>
    /// <returns>RespuestaApi con estructura estándar de datos paginados, con todos los cálculos realizados</returns>
    public static RespuestaApi<DatosPaginados<T>> CrearRespuestaExito<T>(
        List<T> datos,
        int? totalRegistros,
        int paginaActual,
        int tamanoPagina,
        string? mensaje = null)
    {
        // Normalizar y validar parámetros de entrada
        var totalRegistrosNormalizado = Math.Max(0, totalRegistros?? 0);
        var tamanoPaginaNormalizado = tamanoPagina > 0 ? tamanoPagina : 1;
        var paginaActualNormalizada = Math.Max(1, paginaActual);

        // Calcular total de páginas (centralizado)
        var totalPaginas = CalcularTotalPaginas(totalRegistrosNormalizado, tamanoPaginaNormalizado);

        // Asegurar que la página actual no exceda el total de páginas
        if (totalPaginas > 0 && paginaActualNormalizada > totalPaginas)
        {
            paginaActualNormalizada = totalPaginas;
        }

        // Construir información de paginación con todos los valores calculados
        var informacionPaginacion = new InformacionPaginacion(
            totalRegistros: totalRegistrosNormalizado,
            paginaActual: paginaActualNormalizada,
            tamanoPagina: tamanoPaginaNormalizado,
            totalPaginas: totalPaginas
        );

        var datosPaginados = new DatosPaginados<T>(
            datos: datos ?? new List<T>(),
            paginado: informacionPaginacion
        );

        // Generar mensaje por defecto si no se proporciona
        var mensajeFinal = mensaje ?? GenerarMensajePorDefecto(totalRegistrosNormalizado);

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
    /// Calcula el total de páginas basado en el total de registros y el tamaño de página.
    /// Lógica centralizada para todos los cálculos de paginación.
    /// </summary>
    /// <param name="totalRegistros">Total de registros encontrados</param>
    /// <param name="tamanoPagina">Tamaño de página (debe ser mayor a 0)</param>
    /// <returns>Total de páginas calculado</returns>
    private static int CalcularTotalPaginas(int totalRegistros, int tamanoPagina)
    {
        if (totalRegistros <= 0)
            return 0;

        if (tamanoPagina <= 0)
            return 1; // Si el tamaño de página es inválido, asumir 1 página

        return (int)Math.Ceiling(totalRegistros / (double)tamanoPagina);
    }

    /// <summary>
    /// Crea una respuesta API exitosa sin paginación (lista directa de datos).
    /// Usar cuando no se requieren parámetros de paginación en la URL.
    /// </summary>
    /// <typeparam name="T">Tipo de elementos en la lista de datos</typeparam>
    /// <param name="datos">Lista completa de datos (sin paginación)</param>
    /// <param name="mensaje">Mensaje opcional de la respuesta (por defecto: se genera automáticamente)</param>
    /// <returns>RespuestaApi con lista directa de datos (sin objeto paginado)</returns>
    public static RespuestaApi<List<T>> CrearRespuestaSinPaginacion<T>(
        List<T> datos,
        string? mensaje = null)
    {
        var datosLista = datos ?? new List<T>();
        var totalRegistros = datosLista.Count;
        
        var mensajeFinal = mensaje ?? GenerarMensajePorDefecto(totalRegistros);

        return RespuestaApi<List<T>>.Exito(datosLista, mensajeFinal);
    }

    /// <summary>
    /// Crea una respuesta API basada en la respuesta del repositorio.
    /// Determina automáticamente si debe ser paginada o no según los parámetros recibidos.
    /// Centraliza todos los cálculos y construcción de la respuesta.
    /// </summary>
    /// <typeparam name="T">Tipo de elementos en la lista de datos</typeparam>
    /// <param name="respuestaRepositorio">Respuesta del repositorio que encapsula datos, total y parámetros de paginación</param>
    /// <param name="mensaje">Mensaje opcional de la respuesta (por defecto: se genera automáticamente)</param>
    /// <returns>RespuestaApi paginada o sin paginación según corresponda</returns>
    public static object CrearRespuestaDesdeRepositorio<T>(
        RespuestaConsultaRepositorio<T> respuestaRepositorio,
        string? mensaje = null)
    {
        if (respuestaRepositorio == null)
        {
            throw new ArgumentNullException(nameof(respuestaRepositorio));
        }

        // Si es paginada, crear respuesta con paginación
        if (respuestaRepositorio.EsPaginada && respuestaRepositorio.Pagina.HasValue && respuestaRepositorio.TamanoPagina.HasValue)
        {
            return CrearRespuestaExito(
                datos: respuestaRepositorio.Datos,
                totalRegistros: respuestaRepositorio.TotalRegistros,
                paginaActual: respuestaRepositorio.Pagina.Value,
                tamanoPagina: respuestaRepositorio.TamanoPagina.Value,
                mensaje: mensaje
            );
        }

        // Si no es paginada, crear respuesta sin paginación
        return CrearRespuestaSinPaginacion(
            datos: respuestaRepositorio.Datos,
            mensaje: mensaje
        );
    }

    /// <summary>
    /// Crea una respuesta API paginada desde la respuesta del repositorio.
    /// Versión tipada que retorna específicamente RespuestaApi con paginación.
    /// </summary>
    public static RespuestaApi<DatosPaginados<T>> CrearRespuestaPaginadaDesdeRepositorio<T>(
        RespuestaConsultaRepositorio<T> respuestaRepositorio,
        string? mensaje = null)
    {
        if (respuestaRepositorio == null)
            throw new ArgumentNullException(nameof(respuestaRepositorio));

        if (!respuestaRepositorio.EsPaginada || !respuestaRepositorio.Pagina.HasValue || !respuestaRepositorio.TamanoPagina.HasValue)
            throw new InvalidOperationException("La respuesta del repositorio no contiene información de paginación");

        return CrearRespuestaExito(
            datos: respuestaRepositorio.Datos,
            totalRegistros: respuestaRepositorio.TotalRegistros,
            paginaActual: respuestaRepositorio.Pagina.Value,
            tamanoPagina: respuestaRepositorio.TamanoPagina.Value,
            mensaje: mensaje
        );
    }

    /// <summary>
    /// Crea una respuesta API sin paginación desde la respuesta del repositorio.
    /// Versión tipada que retorna específicamente RespuestaApi sin paginación.
    /// </summary>
    public static RespuestaApi<List<T>> CrearRespuestaSinPaginacionDesdeRepositorio<T>(
        RespuestaConsultaRepositorio<T> respuestaRepositorio,
        string? mensaje = null)
    {
        if (respuestaRepositorio == null)
            throw new ArgumentNullException(nameof(respuestaRepositorio));

        return CrearRespuestaSinPaginacion(
            datos: respuestaRepositorio.Datos,
            mensaje: mensaje
        );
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

