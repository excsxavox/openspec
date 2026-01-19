namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;

/// <summary>
/// Opciones de configuracion para la precarga automatica de catalogos
/// REQUERIDO: Debe configurarse en appsettings.json o Key Vault en la seccion "Precarga"
/// </summary>
public class PrecargaOptions
{
    public const string SectionName = "Precarga";

    /// <summary>
    /// Habilita o deshabilita la precarga automatica al iniciar la aplicacion
    /// REQUERIDO: Debe configurarse explicitamente
    /// </summary>
    public bool? HabilitarPrecargaAutomatica { get; set; }

    /// <summary>
    /// Tiempo de espera en segundos antes de la primera precarga
    /// Permite que Redis y otros servicios esten listos
    /// REQUERIDO: Debe configurarse explicitamente
    /// </summary>
    public int? DelayInicialSegundos { get; set; }

    /// <summary>
    /// Intervalo en horas para renovar los catalogos
    /// Recomendado: menor que el tiempo de expiracion del cache
    /// REQUERIDO: Debe configurarse explicitamente
    /// </summary>
    public double? IntervaloRenovacionHoras { get; set; }

    /// <summary>
    /// Si es true, limpia el cache antes de cada precarga
    /// REQUERIDO: Debe configurarse explicitamente
    /// </summary>
    public bool? LimpiarCacheAntesDePrecarga { get; set; }

    /// <summary>
    /// Si es true, habilita la renovación periódica automática cada IntervaloRenovacionHoras
    /// Si es false, solo se ejecuta la precarga inicial cuando Redis está vacío
    /// Por defecto: true (para producción). En desarrollo local, configurar como false
    /// </summary>
    public bool? HabilitarRenovacionPeriodica { get; set; } = true;

    /// <summary>
    /// Obtiene el TimeSpan para el delay inicial
    /// </summary>
    public TimeSpan DelayInicial => TimeSpan.FromSeconds(DelayInicialSegundos!.Value);

    /// <summary>
    /// Obtiene el TimeSpan para el intervalo de renovacion
    /// </summary>
    public TimeSpan IntervaloRenovacion => TimeSpan.FromHours(IntervaloRenovacionHoras!.Value);
}
