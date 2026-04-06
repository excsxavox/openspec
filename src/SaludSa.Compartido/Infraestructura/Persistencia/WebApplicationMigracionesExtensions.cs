using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace SaludSa.Compartido.Infraestructura.Persistencia;

/// <summary>
/// Extensiones para aplicar migraciones de EF Core condicionadas por configuración al arranque de una <see cref="WebApplication"/>.
/// </summary>
public static class WebApplicationMigracionesExtensions
{
    /// <summary>
    /// Si en configuración la sección <paramref name="nombreSeccion"/> tiene
    /// <see cref="BaseDatosMigracionesAlInicioOpciones.AplicarMigracionesAlInicio"/> en <c>true</c>,
    /// resuelve <typeparamref name="TContext"/> desde el contenedor y ejecuta las migraciones pendientes (<c>Database.MigrateAsync</c>).
    /// </summary>
    /// <typeparam name="TContext">Tipo del <see cref="DbContext"/> registrado (p. ej. scoped).</typeparam>
    /// <param name="aplicacion">Aplicación web ya construida (<c>builder.Build()</c>).</param>
    /// <param name="nombreSeccion">Sección de configuración; por defecto <see cref="BaseDatosMigracionesAlInicioOpciones.NombreSeccionPredeterminado"/>.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <example>
    /// Tras <c>var app = builder.Build();</c>:
    /// <code>await app.AplicarMigracionesEsquemaSiCorrespondeAsync&lt;MiDbContext&gt;();</code>
    /// </example>
    public static async Task AplicarMigracionesEsquemaSiCorrespondeAsync<TContext>(
        this WebApplication aplicacion,
        string nombreSeccion = BaseDatosMigracionesAlInicioOpciones.NombreSeccionPredeterminado,
        CancellationToken cancellationToken = default)
        where TContext : DbContext
    {
        var opciones = aplicacion.Configuration
            .GetSection(nombreSeccion)
            .Get<BaseDatosMigracionesAlInicioOpciones>();
        if (opciones?.AplicarMigracionesAlInicio != true)
            return;

        if (aplicacion.Logger.IsEnabled(LogLevel.Information))
        {
            aplicacion.Logger.LogInformation(
                "Aplicando migraciones pendientes de Entity Framework al inicio ({Seccion}:{Clave}=true).",
                nombreSeccion,
                BaseDatosMigracionesAlInicioOpciones.ClaveAplicarMigracionesAlInicio);
        }

        await using var alcance = aplicacion.Services.CreateAsyncScope();
        var contexto = alcance.ServiceProvider.GetRequiredService<TContext>();
        await contexto.Database.MigrateAsync(cancellationToken);
    }
}
