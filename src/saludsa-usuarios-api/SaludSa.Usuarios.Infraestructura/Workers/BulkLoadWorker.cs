using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SaludSa.Usuarios.Infraestructura.Servicios;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Infraestructura.Handlers;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Grpc.Clientes;
using GrpcContratos = SaludSa.Compartido.Grpc.Contratos;

namespace SaludSa.Usuarios.Infraestructura.Workers;

/// <summary>
/// Worker que consume mensajes de Service Bus Queue para procesar jobs de carga masiva
/// </summary>
public class BulkLoadWorker : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptionsCaseInsensitive = new JsonSerializerOptions
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<BulkLoadWorker> _logger;
    private readonly IConfiguration _configuration;
    private ServiceBusProcessor? _processor;

    public BulkLoadWorker(
        IServiceProvider serviceProvider,
        ILogger<BulkLoadWorker> logger,
        IConfiguration configuration)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("=== BulkLoadWorker: ExecuteAsync iniciado - Verificando configuración de ServiceBus ===");

        var connectionString = ObtenerConnectionString();
        if (connectionString == null)
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
            return;
        }

        var queueName = _configuration["ServiceBus:BulkLoadJobsQueue"] ?? "bulk-load-jobs-queue";

        try
        {
            await InicializarYEjecutarProcessorAsync(connectionString, queueName, stoppingToken);
        }
        catch (FormatException ex)
        {
            _logger.LogError(ex, "=== BulkLoadWorker: Error al parsear ServiceBus:ConnectionString === Verifica que el valor en Key Vault sea una cadena de conexión válida. Valor recibido tiene formato inválido");
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (Azure.Messaging.ServiceBus.ServiceBusException ex)
        {
            _logger.LogError(ex, "=== BulkLoadWorker: Error de Service Bus - Reason: {Reason}, Queue: {QueueName}. Verifica que la cola exista y que la cadena de conexión tenga permisos", ex.Reason, queueName);
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "=== BulkLoadWorker: Error inesperado - Tipo: {ExceptionType}, Mensaje: {Message} ===", ex.GetType().Name, ex.Message);
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
    }

    private string? ObtenerConnectionString()
    {
        // Obtener la cadena de conexión desde Key Vault
        // El secreto "ServiceBus--ConnectionString" se mapea automáticamente a "ServiceBus:ConnectionString"
        var connectionString = _configuration["ServiceBus:ConnectionString"];

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            LogearAdvertenciaConnectionStringNoConfigurado();
            return null;
        }

        if (!EsFormatoValidoConnectionString(connectionString))
        {
            _logger.LogError("=== BulkLoadWorker: ServiceBus:ConnectionString tiene formato inválido === Debe empezar con 'Endpoint=sb://' o 'Endpoint=https://'. Valor recibido tiene formato inválido");
            return null;
        }

        return connectionString;
    }

    private void LogearAdvertenciaConnectionStringNoConfigurado()
    {
        _logger.LogWarning("=== BulkLoadWorker: ServiceBus:ConnectionString NO está configurado === BulkLoadWorker no se iniciará. Verifica que el secreto 'ServiceBus--ConnectionString' esté configurado en Key Vault");

        if (!_logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        _logger.LogInformation("Buscando configuraciones de ServiceBus:");
        var serviceBusSection = _configuration.GetSection("ServiceBus");
        foreach (var item in serviceBusSection.GetChildren())
        {
            var value = item.Key.Contains("Connection", StringComparison.OrdinalIgnoreCase)
                ? "[NO CONFIGURADO]"
                : item.Value ?? "[NULL]";
            _logger.LogInformation("  ServiceBus:{Key} = {Value}", item.Key, value);
        }
    }

    private static bool EsFormatoValidoConnectionString(string connectionString)
    {
        return connectionString.Contains("Endpoint=sb://") || connectionString.Contains("Endpoint=https://");
    }

    private async Task InicializarYEjecutarProcessorAsync(string connectionString, string queueName, CancellationToken stoppingToken)
    {
        LogearInicioConexion(connectionString, queueName);

        var client = new ServiceBusClient(connectionString);
        _processor = client.CreateProcessor(queueName, new ServiceBusProcessorOptions
        {
            MaxConcurrentCalls = 2,
            AutoCompleteMessages = false
        });

        _processor.ProcessMessageAsync += ProcesarMensajeAsync;
        _processor.ProcessErrorAsync += ProcesarErrorAsync;

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("=== BulkLoadWorker INICIADO CORRECTAMENTE ===");
        }

        await _processor.StartProcessingAsync(stoppingToken);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException ex)
        {
            _logger.LogInformation(ex, "BulkLoadWorker recibió señal de cancelación");
        }

        _logger.LogInformation("BulkLoadWorker detenido");
    }

    private void LogearInicioConexion(string connectionString, string queueName)
    {
        if (!_logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        var previewLength = Math.Min(30, connectionString.Length);
        var connectionStringPreview = string.Concat(connectionString.AsSpan(0, previewLength), "...");
        _logger.LogInformation("=== BulkLoadWorker: Iniciando conexión a Service Bus - Queue: {QueueName}, ConnectionString (primeros 30 caracteres): {Preview} ===",
            queueName, connectionStringPreview);
    }

    private async Task ProcesarMensajeAsync(ProcessMessageEventArgs args)
    {
        var jobId = args.Message.Body.ToString();
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Procesando job de carga masiva desde Service Bus: {JobId}", jobId);
        }

        try
        {
            using var scope = _serviceProvider.CreateScope();
            var jobRepositorio = scope.ServiceProvider.GetRequiredService<IBulkLoadJobRepositorio>();
            var excelService = scope.ServiceProvider.GetRequiredService<ExcelBulkLoadService>();
            var blobStorageService = scope.ServiceProvider.GetRequiredService<IBlobStorageService>();
            var serviceBusService = scope.ServiceProvider.GetRequiredService<BulkLoadServiceBusService>();
            var crearUsuarioCasoDeUso = scope.ServiceProvider.GetRequiredService<CrearUsuarioCasoDeUso>();
            var mapperService = scope.ServiceProvider.GetRequiredService<BulkLoadMapperService>();
            var companiaRepositorio = scope.ServiceProvider.GetRequiredService<ICompaniaRepositorio>();
            var servicioInternalEntraId = scope.ServiceProvider.GetRequiredService<IServicioInternalEntraId>();

            var job = await jobRepositorio.ObtenerPorIdAsync(jobId, args.CancellationToken);
            if (job == null)
            {
                _logger.LogWarning("Job no encontrado: {JobId}", jobId);
                await args.CompleteMessageAsync(args.Message, args.CancellationToken);
                return;
            }

            var usuarioRepositorio = scope.ServiceProvider.GetRequiredService<IUsuarioRepositorio>();

            var context = new ProcesarJobContext(
                jobRepositorio,
                excelService,
                blobStorageService,
                serviceBusService,
                crearUsuarioCasoDeUso,
                mapperService,
                companiaRepositorio,
                servicioInternalEntraId,
                usuarioRepositorio,
                _logger);

            await ProcesarJobAsync(job, context, args.CancellationToken);

            await args.CompleteMessageAsync(args.Message, args.CancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al procesar job desde Service Bus: {JobId}", jobId);
            await args.AbandonMessageAsync(args.Message, cancellationToken: args.CancellationToken);
        }
    }

    private Task ProcesarErrorAsync(ProcessErrorEventArgs args)
    {
        _logger.LogError(args.Exception,
            "Error en Service Bus Processor. Source: {ErrorSource}, EntityPath: {EntityPath}, FullyQualifiedNamespace: {FullyQualifiedNamespace}",
            args.ErrorSource,
            args.EntityPath,
            args.FullyQualifiedNamespace);

        // Si es un error de conexión, loguear información adicional
        if (args.Exception is Azure.Messaging.ServiceBus.ServiceBusException sbEx)
        {
            _logger.LogError(sbEx, "ServiceBus Error - Reason: {Reason}, IsTransient: {IsTransient}",
                sbEx.Reason, sbEx.IsTransient);
        }

        return Task.CompletedTask;
    }

    private sealed record ActualizarProgresoRequest(
        int Progreso,
        string Mensaje,
        List<ProgresoPasoDto> PasosProgreso,
        int TotalFilas = 0,
        int FilasExitosas = 0,
        int FilasConErrores = 0);

    private sealed record ProcesarFilasValidadasContext(
        BulkLoadJob Job,
        IBulkLoadJobRepositorio JobRepositorio,
        BulkLoadServiceBusService ServiceBusService,
        BulkLoadMapperService MapperService,
        CrearUsuarioCasoDeUso CrearUsuarioCasoDeUso,
        List<ProgresoPasoDto> PasosProgreso,
        ILogger<BulkLoadWorker> Logger);

    private sealed record ValidarFilasExcelContext(
        BulkLoadJob Job,
        IBulkLoadJobRepositorio JobRepositorio,
        BulkLoadServiceBusService ServiceBusService,
        Dictionary<Guid, int> NivelesPorIdZona, // Para validar jerarquía por GUID
        Dictionary<Guid, JerarquiaLugarDto> LugaresPorId, // Para validar zonificación por GUID
        HashSet<string> TiposIdentificacionValidos,
        List<ProgresoPasoDto> PasosProgreso,
        ILogger<BulkLoadWorker> Logger);

    private sealed record ValidarYProcesarFilasContext(
        BulkLoadJob Job,
        IBulkLoadJobRepositorio JobRepositorio,
        BulkLoadServiceBusService ServiceBusService,
        ICompaniaRepositorio CompaniaRepositorio,
        IServicioInternalEntraId ServicioInternalEntraId,
        IUsuarioRepositorio UsuarioRepositorio,
        List<ProgresoPasoDto> PasosProgreso,
        ILogger<BulkLoadWorker> Logger);

    private sealed record ValidarHeadersZonificacionContext(
        BulkLoadJob Job,
        IBulkLoadJobRepositorio JobRepositorio,
        BulkLoadServiceBusService ServiceBusService,
        ILogger<BulkLoadWorker> Logger,
        List<string> HeadersZonificacion,
        List<string> TiposZonaPorNivel);

    /// <summary>
    /// Contexto para obtener datos de validación (zonas, lugares, tipos identificación) de la compañía.
    /// </summary>
    private sealed record ObtenerDatosValidacionContext(
        BulkLoadJob Job,
        IBulkLoadJobRepositorio JobRepositorio,
        BulkLoadServiceBusService ServiceBusService,
        List<ProgresoPasoDto> PasosProgreso,
        int TotalFilas);

    /// <summary>
    /// Contexto para descargar y leer el Excel de un job de carga masiva.
    /// </summary>
    private sealed record DescargarYLeerExcelContext(
        BulkLoadJob Job,
        IBulkLoadJobRepositorio JobRepositorio,
        ExcelBulkLoadService ExcelService,
        IBlobStorageService BlobStorageService,
        BulkLoadServiceBusService ServiceBusService,
        List<ProgresoPasoDto> PasosProgreso,
        List<string> TiposZonaPorNivel);

    private sealed record ProcesarJobContext(
        IBulkLoadJobRepositorio JobRepositorio,
        ExcelBulkLoadService ExcelService,
        IBlobStorageService BlobStorageService,
        BulkLoadServiceBusService ServiceBusService,
        CrearUsuarioCasoDeUso CrearUsuarioCasoDeUso,
        BulkLoadMapperService MapperService,
        ICompaniaRepositorio CompaniaRepositorio,
        IServicioInternalEntraId ServicioInternalEntraId,
        IUsuarioRepositorio UsuarioRepositorio,
        ILogger<BulkLoadWorker> Logger);

    private static async Task ActualizarProgresoAsync(
        BulkLoadJob job,
        IBulkLoadJobRepositorio jobRepositorio,
        BulkLoadServiceBusService serviceBusService,
        ActualizarProgresoRequest request,
        CancellationToken cancellationToken = default)
    {
        job.Progreso = request.Progreso;
        job.Mensaje = request.Mensaje;
        request.PasosProgreso.Add(new ProgresoPasoDto(request.Progreso, request.Mensaje, DateTime.UtcNow));
        await jobRepositorio.ActualizarAsync(job, cancellationToken);
        await serviceBusService.PublicarEventoProgresoAsync(
            new PublicarEventoProgresoRequest(job.Id, job.Estado.ToString(), request.Progreso, request.TotalFilas, request.FilasExitosas, request.FilasConErrores, request.Mensaje, request.PasosProgreso), cancellationToken);
    }

    private async Task<(Dictionary<Guid, int> NivelesPorIdZona, List<string> TiposZonaPorNivel)> ObtenerZonasDisponiblesAsync(
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        var nivelesPorIdZona = new Dictionary<Guid, int>();
        var tiposZonaPorNivel = new List<string>();

        try
        {
            var jerarquiaZonas = await ObtenerJerarquiaZonasAsync(idCompania, cancellationToken);
            ProcesarZonasPorId(jerarquiaZonas, nivelesPorIdZona);
            tiposZonaPorNivel = ExtraerTiposZonaPorNivelOrdenados(jerarquiaZonas);
            LogZonasObtenidas(nivelesPorIdZona);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudieron obtener las zonas disponibles para validación. Continuando con validación básica del Excel.");
        }

        return (nivelesPorIdZona, tiposZonaPorNivel);
    }

    /// <summary>
    /// Extrae los tipos de zona (o nombres) por nivel ordenados según la jerarquía de la compañía.
    /// Se usa para validar que los headers del Excel concuerden con la plantilla esperada.
    /// </summary>
    private static List<string> ExtraerTiposZonaPorNivelOrdenados(JerarquiaZonasRespuesta jerarquiaZonas)
    {
        var porNivel = new List<(int Nivel, string TipoONombre)>();

        foreach (var zona in jerarquiaZonas.Zonas)
        {
            ExtraerTiposRecursivamente(zona, porNivel);
        }

        return porNivel
            .OrderBy(x => x.Nivel)
            .Select(x => x.TipoONombre)
            .ToList();
    }

    private static void ExtraerTiposRecursivamente(
        JerarquiaZonaDto zona,
        List<(int Nivel, string TipoONombre)> porNivel)
    {
        var tipoONombre = !string.IsNullOrWhiteSpace(zona.TipoZona)
            ? zona.TipoZona.Trim()
            : (zona.NombreZona ?? string.Empty).Trim();

        if (!string.IsNullOrEmpty(tipoONombre))
        {
            porNivel.Add((zona.Nivel, tipoONombre));
        }

        if (zona.Hijos != null)
        {
            foreach (var hijo in zona.Hijos)
            {
                ExtraerTiposRecursivamente(hijo, porNivel);
            }
        }
    }

    private async Task<JerarquiaZonasRespuesta> ObtenerJerarquiaZonasAsync(Guid idCompania, CancellationToken cancellationToken)
    {
        using var scopeZonas = _serviceProvider.CreateScope();
        var obtenerJerarquiaZonasCasoDeUso = scopeZonas.ServiceProvider.GetRequiredService<ObtenerJerarquiaZonasCasoDeUso>();
        return await obtenerJerarquiaZonasCasoDeUso.EjecutarAsync(idCompania, cancellationToken);
    }

    private static void ProcesarZonasPorId(
        JerarquiaZonasRespuesta jerarquiaZonas,
        Dictionary<Guid, int> nivelesPorIdZona)
    {
        foreach (var zona in jerarquiaZonas.Zonas)
        {
            ExtraerZonasPorIdRecursivamente(zona, nivelesPorIdZona);
        }
    }

    private void LogZonasObtenidas(Dictionary<Guid, int> nivelesPorIdZona)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Zonas disponibles obtenidas. Total zonas: {ZonasCount}",
                nivelesPorIdZona.Count);
        }
    }

    private static void ExtraerZonasPorIdRecursivamente(
        JerarquiaZonaDto zona,
        Dictionary<Guid, int> nivelesPorIdZona)
    {
        // Solo agregar zonas activas al diccionario
        if (zona.Activo && !nivelesPorIdZona.ContainsKey(zona.IdZona))
        {
            nivelesPorIdZona[zona.IdZona] = zona.Nivel;
        }

        if (zona.Hijos != null)
        {
            foreach (var hijo in zona.Hijos)
            {
                ExtraerZonasPorIdRecursivamente(hijo, nivelesPorIdZona);
            }
        }
    }

    private async Task<Dictionary<Guid, JerarquiaLugarDto>> ObtenerLugaresDisponiblesAsync(
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        var lugaresPorId = new Dictionary<Guid, JerarquiaLugarDto>();

        try
        {
            using var scopeLugares = _serviceProvider.CreateScope();
            var obtenerJerarquiaLugaresCasoDeUso = scopeLugares.ServiceProvider.GetRequiredService<ObtenerJerarquiaLugaresCasoDeUso>();
            var jerarquiaLugares = await obtenerJerarquiaLugaresCasoDeUso.EjecutarAsync(idCompania, cancellationToken);

            // Extraer todos los lugares activos y construir diccionario por GUID para validación
            void ProcesarLugar(JerarquiaLugarDto lugar)
            {
                // Solo agregar lugares activos al diccionario por GUID
                if (lugar.Activo && !lugaresPorId.ContainsKey(lugar.IdLugar))
                {
                    lugaresPorId[lugar.IdLugar] = lugar;
                }

                if (lugar.Hijos != null)
                {
                    foreach (var hijo in lugar.Hijos)
                    {
                        ProcesarLugar(hijo);
                    }
                }
            }

            foreach (var lugar in jerarquiaLugares.Lugares)
            {
                ProcesarLugar(lugar);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudieron obtener los lugares disponibles para validación.");
        }

        return lugaresPorId;
    }

    private async Task<HashSet<string>> ObtenerTiposIdentificacionValidosAsync(CancellationToken cancellationToken)
    {
        var tiposIdentificacionValidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            var catalogoCompleto = await ObtenerCatalogoTiposIdentificacionAsync(cancellationToken);
            if (catalogoCompleto != null)
            {
                LlenarTiposIdentificacionDesdeDetalles(catalogoCompleto.Detalles, tiposIdentificacionValidos);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudieron obtener los tipos de identificación para validación.");
        }

        return tiposIdentificacionValidos;
    }

    private async Task<GrpcContratos.CatalogoCompletoDto?> ObtenerCatalogoTiposIdentificacionAsync(CancellationToken cancellationToken)
    {
        using var scopeCatalogos = _serviceProvider.CreateScope();
        var catalogosGrpcClient = scopeCatalogos.ServiceProvider.GetRequiredService<ICatalogosGrpcClient>();
        var respuesta = await catalogosGrpcClient.ObtenerCatalogoPorCodigoAsync("TIPOS_IDENTIFICACION", null, cancellationToken);

        if (!respuesta.Exito || string.IsNullOrEmpty(respuesta.DatosJson))
        {
            _logger.LogWarning("No se pudo obtener el catálogo TIPOS_IDENTIFICACION. Mensaje: {Mensaje}", respuesta.Mensaje);
            return null;
        }

        return JsonSerializer.Deserialize<GrpcContratos.CatalogoCompletoDto>(respuesta.DatosJson, JsonOptionsCaseInsensitive);
    }

    private static void LlenarTiposIdentificacionDesdeDetalles(
        IEnumerable<GrpcContratos.CatalogoDetalleDto>? detalles,
        HashSet<string> tiposIdentificacionValidos)
    {
        if (detalles == null)
        {
            return;
        }

        foreach (var detalle in detalles.Where(d => d.Activo && !string.IsNullOrWhiteSpace(d.Codigo)))
        {
            var codigo = detalle.Codigo!.Trim().ToUpperInvariant();
            tiposIdentificacionValidos.Add(codigo);
            AgregarCodigoNormalizadoTipoIdentificacion(codigo, tiposIdentificacionValidos);
        }
    }

    private static void AgregarCodigoNormalizadoTipoIdentificacion(string codigo, HashSet<string> tiposIdentificacionValidos)
    {
        var codigoNormalizado = codigo switch
        {
            "PASAPORTE" or "PAS" => "PAS",
            "CEDULA" or "CÉDULA" or "CED" => "CED",
            "RUC" => "RUC",
            _ => null
        };
        if (codigoNormalizado != null)
        {
            tiposIdentificacionValidos.Add(codigoNormalizado);
        }
    }

    private async Task ManejarErroresValidacionAsync(
        BulkLoadJob job,
        IBulkLoadJobRepositorio jobRepositorio,
        BulkLoadServiceBusService serviceBusService,
        List<ResultadoValidacionFila> filasConErrores,
        int totalFilas,
        string mensaje,
        CancellationToken cancellationToken)
    {
        var erroresDto = filasConErrores
            .SelectMany(r => r.Errores.Select(e => new ErrorValidacionDto(r.NumeroFila, "Validación", e)))
            .ToList();

        job.ErroresJson = JsonSerializer.Serialize(erroresDto);
        job.FilasConErrores = filasConErrores.Count;
        job.FilasExitosas = 0;
        job.TotalFilas = totalFilas;
        job.Progreso = 40;
        job.Estado = EstadoBulkLoadJob.Fallido;
        job.FechaFinalizacion = DateTime.UtcNow;
        job.Mensaje = mensaje;

        await jobRepositorio.ActualizarAsync(job, cancellationToken);
        await serviceBusService.PublicarEventoFallidoAsync(
            job.Id, job.Mensaje, erroresDto, cancellationToken);

        _logger.LogWarning("Validación fallida. JobId: {JobId}", job.Id);
    }

    private static async Task ManejarErroresExcelAsync(
        BulkLoadJob job,
        IBulkLoadJobRepositorio jobRepositorio,
        BulkLoadServiceBusService serviceBusService,
        List<ResultadoValidacionFila> filasConErroresExcel,
        int totalFilas,
        CancellationToken cancellationToken)
    {
        var erroresDto = filasConErroresExcel
            .SelectMany(r => r.Errores.Select(e => new ErrorValidacionDto(r.NumeroFila, "Validación Excel", e)))
            .ToList();

        job.ErroresJson = JsonSerializer.Serialize(erroresDto);
        job.FilasConErrores = filasConErroresExcel.Count;
        job.FilasExitosas = 0;
        job.TotalFilas = totalFilas;
        job.Progreso = 40;
        job.Estado = EstadoBulkLoadJob.Fallido;
        job.FechaFinalizacion = DateTime.UtcNow;
        job.Mensaje = $"Validación del Excel completada. Se encontraron {filasConErroresExcel.Count} fila(s) con error(es). El proceso se ha detenido. Revise los errores antes de continuar.";

        await jobRepositorio.ActualizarAsync(job, cancellationToken);
        await serviceBusService.PublicarEventoFallidoAsync(
            job.Id, job.Mensaje, erroresDto, cancellationToken);
    }


    /// <summary>
    /// Valida los IDs de perfil. Devuelve la lista de errores encontrados sin marcar el job.
    /// Permite acumular con el resto de validaciones para un único listado.
    /// </summary>
    private async Task<List<ErrorValidacionDto>> ObtenerErroresValidacionPerfilesAsync(
        BulkLoadJob job,
        List<FilaCargaMasivaDto> filas,
        ILogger<BulkLoadWorker> logger,
        CancellationToken cancellationToken)
    {
        try
        {
            using var scopePerfil = _serviceProvider.CreateScope();
            var perfilApiService = scopePerfil.ServiceProvider.GetRequiredService<PerfilApiService>();
            var erroresPerfil = await perfilApiService.ValidarIdsPerfilAsync(filas, job.IdCompania, cancellationToken);

            if (erroresPerfil.Count == 0)
            {
                return new List<ErrorValidacionDto>();
            }

            logger.LogWarning("Validación de perfiles: {Count} error(es). JobId: {JobId}",
                erroresPerfil.Count, job.Id);

            return erroresPerfil
                .Select(e => new ErrorValidacionDto(e.Fila, "IdPerfil", e.Mensaje))
                .ToList();
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Perfil API no está disponible"))
        {
            logger.LogError(ex, "El servicio de Perfil API no está disponible durante la validación de perfiles. JobId: {JobId}", job.Id);
            return new List<ErrorValidacionDto> { new ErrorValidacionDto(0, "ServicioPerfil", ex.Message) };
        }
    }

    private static async Task<List<ResultadoValidacionFila>> ValidarUsuariosEntraIdAsync(
        List<ResultadoValidacionFila> resultadosValidacion,
        List<FilaCargaMasivaDto> filas,
        IServicioInternalEntraId servicioInternalEntraId,
        ILogger<BulkLoadWorker> logger,
        CancellationToken cancellationToken)
    {
        var resultadosActualizados = new List<ResultadoValidacionFila>();

        foreach (var resultado in resultadosValidacion)
        {
            var fila = filas.FirstOrDefault(f => f.NumeroFila == resultado.NumeroFila);
            if (fila == null)
            {
                resultadosActualizados.Add(resultado);
                continue;
            }

            if (string.IsNullOrWhiteSpace(fila.Email))
            {
                resultadosActualizados.Add(resultado);
                continue;
            }

            try
            {
                var existeEnEntraId = await servicioInternalEntraId.UsuarioExisteAsync(
                    fila.Email.Trim(),
                    cancellationToken);

                if (!existeEnEntraId)
                {
                    var erroresActualizados = new List<string>(resultado.Errores)
                    {
                        $"Fila {fila.NumeroFila}: EMAIL - El usuario con correo {fila.Email} no se encuentra registrado en Entra ID"
                    };
                    resultadosActualizados.Add(new ResultadoValidacionFila(
                        resultado.NumeroFila,
                        false,
                        erroresActualizados));

                    logger.LogWarning("Usuario no encontrado en Entra ID. Fila: {Fila}, Email: {Email}",
                        fila.NumeroFila, fila.Email);
                }
                else
                {
                    resultadosActualizados.Add(resultado);
                }
            }
            catch (Exception ex)
            {
                var erroresActualizados = new List<string>(resultado.Errores)
                {
                    $"Fila {fila.NumeroFila}: EMAIL - Error al validar el usuario en Entra ID: {ex.Message}"
                };
                resultadosActualizados.Add(new ResultadoValidacionFila(
                    resultado.NumeroFila,
                    false,
                    erroresActualizados));

                logger.LogError(ex, "Error al validar usuario contra Entra ID. Fila: {Fila}, Email: {Email}",
                    fila.NumeroFila, fila.Email);
            }
        }

        return resultadosActualizados;
    }

    private static async Task ProcesarFilasValidadasAsync(
        List<FilaCargaMasivaDto> filasValidadas,
        ProcesarFilasValidadasContext context,
        CancellationToken cancellationToken)
    {
        int usuariosCreados = 0;
        int procesadas = 0;

        foreach (var fila in filasValidadas)
        {
            try
            {
                var crearUsuarioRequest = await context.MapperService.MapearFilaAUsuarioAsync(fila, context.Job.IdCompania, cancellationToken);

                if (crearUsuarioRequest == null)
                {
                    context.Logger.LogWarning("No se pudo mapear la fila {Fila} a CrearUsuarioSolicitud", fila.NumeroFila);
                    context.Job.FilasConErrores++;
                    context.Job.FilasExitosas--;

                    var erroresActuales = string.IsNullOrWhiteSpace(context.Job.ErroresJson)
                        ? new List<ErrorValidacionDto>()
                        : JsonSerializer.Deserialize<List<ErrorValidacionDto>>(context.Job.ErroresJson) ?? new List<ErrorValidacionDto>();
                    erroresActuales.Add(new ErrorValidacionDto(fila.NumeroFila, "Mapeo", "No se pudo mapear la fila a CrearUsuarioSolicitud"));
                    context.Job.ErroresJson = JsonSerializer.Serialize(erroresActuales);

                    continue;
                }

                await context.CrearUsuarioCasoDeUso.EjecutarAsync(crearUsuarioRequest, cancellationToken);
                usuariosCreados++;

                procesadas++;
                var progreso = 50 + (int)((procesadas / (double)filasValidadas.Count) * 40);
                context.Job.Progreso = progreso;
                context.Job.FilasExitosas = usuariosCreados;

                if (procesadas % 10 == 0 || procesadas == filasValidadas.Count)
                {
                    var mensajeProgreso = $"Procesadas {procesadas} de {filasValidadas.Count} filas";
                    context.PasosProgreso.Add(new ProgresoPasoDto(context.Job.Progreso, mensajeProgreso, DateTime.UtcNow));
                    await context.JobRepositorio.ActualizarAsync(context.Job, cancellationToken);
                    await context.ServiceBusService.PublicarEventoProgresoAsync(
                        new PublicarEventoProgresoRequest(context.Job.Id, context.Job.Estado.ToString(), context.Job.Progreso, context.Job.TotalFilas, context.Job.FilasExitosas, context.Job.FilasConErrores, mensajeProgreso, context.PasosProgreso), cancellationToken);
                }
            }
            catch (Exception ex)
            {
                context.Logger.LogError(ex, "Error al procesar fila {Fila}: {Error}", fila.NumeroFila, ex.Message);
                context.Job.FilasConErrores++;
                context.Job.FilasExitosas--;

                var erroresActuales = string.IsNullOrWhiteSpace(context.Job.ErroresJson)
                    ? new List<ErrorValidacionDto>()
                    : JsonSerializer.Deserialize<List<ErrorValidacionDto>>(context.Job.ErroresJson) ?? new List<ErrorValidacionDto>();
                erroresActuales.Add(new ErrorValidacionDto(fila.NumeroFila, "Procesamiento", $"Error al crear usuario: {ex.Message}"));
                context.Job.ErroresJson = JsonSerializer.Serialize(erroresActuales);
            }
        }

        context.Job.FilasExitosas = usuariosCreados;
    }

    private static async Task FinalizarJobAsync(
        BulkLoadJob job,
        IBulkLoadJobRepositorio jobRepositorio,
        BulkLoadServiceBusService serviceBusService,
        ILogger<BulkLoadWorker> logger,
        List<ProgresoPasoDto> pasosProgreso,
        CancellationToken cancellationToken)
    {
        job.Progreso = 100;
        job.Estado = EstadoBulkLoadJob.Completado;
        job.FechaFinalizacion = DateTime.UtcNow;
        job.Mensaje = $"Proceso completado. Exitosas: {job.FilasExitosas}, Con errores: {job.FilasConErrores}";
        
        // Agregar paso de progreso al 100%
        pasosProgreso.Add(new ProgresoPasoDto(100, job.Mensaje, DateTime.UtcNow));
        
        await jobRepositorio.ActualizarAsync(job, cancellationToken);
        
        await serviceBusService.PublicarEventoProgresoAsync(
            new PublicarEventoProgresoRequest(
                job.Id,
                job.Estado.ToString(),
                100,
                job.TotalFilas,
                job.FilasExitosas,
                job.FilasConErrores,
                job.Mensaje,
                pasosProgreso),
            cancellationToken);
        
        await Task.Delay(100, cancellationToken);
        
        await serviceBusService.PublicarEventoCompletadoAsync(
            job.Id, job.TotalFilas, job.FilasExitosas, job.FilasConErrores, cancellationToken);
    }

    #region Métodos Auxiliares para ProcesarJobAsync

    private async Task<List<ProgresoPasoDto>> InicializarProcesamientoAsync(
        BulkLoadJob job,
        IBulkLoadJobRepositorio jobRepositorio,
        BulkLoadServiceBusService serviceBusService,
        CancellationToken cancellationToken)
    {
        var pasosProgreso = new List<ProgresoPasoDto>();
        job.Estado = EstadoBulkLoadJob.Procesando;
        job.FechaInicio = DateTime.UtcNow;
        await ActualizarProgresoAsync(job, jobRepositorio, serviceBusService, new ActualizarProgresoRequest(5, "Iniciando procesamiento del archivo Excel...", pasosProgreso), cancellationToken);

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Procesando job: {JobId}, Archivo: {Archivo}", job.Id, job.NombreArchivo);
        }

        return pasosProgreso;
    }

    private static async Task<(List<FilaCargaMasivaDto> Filas, List<string> HeadersZonificacion)> DescargarYLeerExcelAsync(
        DescargarYLeerExcelContext context,
        CancellationToken cancellationToken)
    {
        await ActualizarProgresoAsync(context.Job, context.JobRepositorio, context.ServiceBusService, new ActualizarProgresoRequest(10, "Descargando archivo Excel desde Blob Storage...", context.PasosProgreso), cancellationToken);

        Stream excelStream;
        try
        {
            excelStream = await context.BlobStorageService.DescargarArchivoAsync(context.Job.RutaBlob, cancellationToken);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Error al descargar el archivo Excel: {ex.Message}", ex);
        }

        await ActualizarProgresoAsync(context.Job, context.JobRepositorio, context.ServiceBusService, new ActualizarProgresoRequest(20, "Leyendo archivo Excel...", context.PasosProgreso), cancellationToken);

        try
        {
            var (filas, headersZonificacion) = await context.ExcelService.LeerExcelAsync(excelStream, context.TiposZonaPorNivel, cancellationToken);
            context.Job.TotalFilas = filas.Count;

            if (filas.Count == 0)
            {
                throw new InvalidOperationException("El archivo Excel no contiene filas de datos");
            }

            return (filas, headersZonificacion);
        }
        finally
        {
            await excelStream.DisposeAsync();
        }
    }

    private async Task<(Dictionary<Guid, int> nivelesPorIdZona, Dictionary<Guid, JerarquiaLugarDto> lugaresPorId, HashSet<string> tiposIdentificacion, List<string> tiposZonaPorNivel)> ObtenerDatosValidacionAsync(
        ObtenerDatosValidacionContext context,
        CancellationToken cancellationToken)
    {
        await ActualizarProgresoAsync(context.Job, context.JobRepositorio, context.ServiceBusService, new ActualizarProgresoRequest(25, "Obteniendo zonas disponibles de la compañía...", context.PasosProgreso, context.TotalFilas), cancellationToken);
        var (nivelesPorIdZona, tiposZonaPorNivel) = await ObtenerZonasDisponiblesAsync(context.Job.IdCompania, cancellationToken);

        await ActualizarProgresoAsync(context.Job, context.JobRepositorio, context.ServiceBusService, new ActualizarProgresoRequest(26, "Obteniendo lugares disponibles de la compañía...", context.PasosProgreso, context.TotalFilas), cancellationToken);
        var lugaresPorId = await ObtenerLugaresDisponiblesAsync(context.Job.IdCompania, cancellationToken);

        var tiposIdentificacionValidos = await ObtenerTiposIdentificacionValidosAsync(cancellationToken);

        return (nivelesPorIdZona, lugaresPorId, tiposIdentificacionValidos, tiposZonaPorNivel);
    }

    /// <summary>
    /// Valida que los headers de zonificación del Excel concuerden con la jerarquía de la compañía (tipos por nivel).
    /// Devuelve los errores encontrados sin marcar el job, para consolidarlos con el resto de validaciones.
    /// </summary>
    /// <returns>Tupla: (tieneErrores, lista de errores). Si no hay errores, lista vacía.</returns>
    private static Task<(bool TieneErrores, List<ErrorValidacionDto> Errores)> ValidarHeadersZonificacionAsync(
        ValidarHeadersZonificacionContext context,
        CancellationToken cancellationToken)
    {
        if (DebeOmitirValidacionHeadersZonificacion(context.TiposZonaPorNivel))
        {
            return Task.FromResult((false, new List<ErrorValidacionDto>()));
        }

        var errores = ObtenerErroresValidacionHeadersZonificacion(context.HeadersZonificacion, context.TiposZonaPorNivel);
        if (errores.Count == 0)
        {
            return Task.FromResult((false, new List<ErrorValidacionDto>()));
        }

        var erroresDto = errores.Select((e, idx) => new ErrorValidacionDto(idx + 1, "HeadersZonificacion", e)).ToList();
        return Task.FromResult((true, erroresDto));
    }

    /// <summary>
    /// Indica si debe omitirse la validación de headers porque no hay tipos de zona por nivel configurados.
    /// </summary>
    private static bool DebeOmitirValidacionHeadersZonificacion(List<string>? tiposZonaPorNivel) =>
        tiposZonaPorNivel == null || tiposZonaPorNivel.Count == 0;

    private static List<string> ObtenerErroresValidacionHeadersZonificacion(
        List<string> headersZonificacion,
        List<string> tiposZonaPorNivel)
    {
        var errores = new List<string>();

        if (headersZonificacion.Count != tiposZonaPorNivel.Count)
        {
            var esperado = string.Join(", ", tiposZonaPorNivel);
            var encontrado = headersZonificacion.Count > 0
                ? string.Join(", ", headersZonificacion)
                : "(ninguna columna de zonificación detectada)";
            errores.Add($"La plantilla debe tener columnas de zonificación que concuerden con la jerarquía de la compañía. Esperado: {tiposZonaPorNivel.Count} nivel(es) ({esperado}). Encontrado: {headersZonificacion.Count} columna(s) ({encontrado}).");
            return errores;
        }

        for (int i = 0; i < tiposZonaPorNivel.Count; i++)
        {
            var tipoEsperado = tiposZonaPorNivel[i].Trim();
            var headerEncontrado = i < headersZonificacion.Count ? headersZonificacion[i] : string.Empty;

            if (string.IsNullOrWhiteSpace(headerEncontrado) ||
                !headerEncontrado.Contains(tipoEsperado, StringComparison.OrdinalIgnoreCase))
            {
                errores.Add($"Columna de zonificación nivel {i + 1}: se esperaba un header que contenga '{tipoEsperado}' (ej: COD. {tipoEsperado}*). Encontrado: '{headerEncontrado}'.");
            }
        }

        return errores;
    }

    private static async Task<List<ResultadoValidacionFila>> ValidarFilasExcelAsync(
        List<FilaCargaMasivaDto> filas,
        ValidarFilasExcelContext context,
        CancellationToken cancellationToken)
    {
        await ActualizarProgresoAsync(context.Job, context.JobRepositorio, context.ServiceBusService, new ActualizarProgresoRequest(30, $"Validando {filas.Count} filas...", context.PasosProgreso, context.Job.TotalFilas), cancellationToken);

        var resultadosValidacion = ExcelBulkLoadService.ValidarFilas(
            filas,
            context.NivelesPorIdZona,
            context.LugaresPorId,
            context.TiposIdentificacionValidos);

        // No detenerse aquí: devolver todos los resultados para acumular con headers, Perfil y Entra ID
        return resultadosValidacion;
    }

    private async Task<(List<FilaCargaMasivaDto> filasValidadas, List<ResultadoValidacionFila> filasConErrores)> ValidarYProcesarFilasAsync(
        List<FilaCargaMasivaDto> filas,
        List<ResultadoValidacionFila> resultadosValidacion,
        ValidarYProcesarFilasContext context,
        CancellationToken cancellationToken)
    {
        await ActualizarProgresoAsync(context.Job, context.JobRepositorio, context.ServiceBusService,
            new ActualizarProgresoRequest(32, "Validando códigos de perfil contra el API de Perfiles...",
                context.PasosProgreso, filas.Count), cancellationToken);

        var erroresPerfil = await ObtenerErroresValidacionPerfilesAsync(context.Job, filas, context.Logger, cancellationToken);
        resultadosValidacion = FusionarErroresPerfilEnResultadosValidacion(resultadosValidacion, erroresPerfil);

        await ActualizarProgresoAsync(context.Job, context.JobRepositorio, context.ServiceBusService,
            new ActualizarProgresoRequest(32, "Validando usuarios existentes en la base de datos...",
                context.PasosProgreso, filas.Count), cancellationToken);

        var erroresUsuariosExistentes = await ObtenerErroresValidacionUsuariosExistentesAsync(filas, context.UsuarioRepositorio, context.Logger, cancellationToken);
        resultadosValidacion = FusionarErroresPerfilEnResultadosValidacion(resultadosValidacion, erroresUsuariosExistentes);

        resultadosValidacion = await ValidarEntraIdSiEsNecesarioAsync(
            resultadosValidacion, filas, context, cancellationToken);

        return SepararFilasValidadasYConErrores(filas, resultadosValidacion);
    }

    /// <summary>
    /// Comprueba si el correo ya existe en la base de datos. Devuelve lista de errores sin marcar el job.
    /// Se ejecuta antes de Entra ID para que "ya existe en base" aparezca primero y no se llame a Entra ID para esos usuarios.
    /// </summary>
    private static async Task<List<ErrorValidacionDto>> ObtenerErroresValidacionUsuariosExistentesAsync(
        List<FilaCargaMasivaDto> filas,
        IUsuarioRepositorio usuarioRepositorio,
        ILogger<BulkLoadWorker> logger,
        CancellationToken cancellationToken)
    {
        const string CampoErrorUsuarioExistente = "Usuario Existente";
        var errores = new List<ErrorValidacionDto>();

        foreach (var fila in filas)
        {
            if (string.IsNullOrWhiteSpace(fila.Email))
            {
                continue;
            }

            var emailTrimmed = fila.Email.Trim();
            try
            {
                var existePorEmail = await usuarioRepositorio.ExistePorCorreoAsync(emailTrimmed, cancellationToken);
                if (existePorEmail)
                {
                    errores.Add(new ErrorValidacionDto(
                        fila.NumeroFila,
                        CampoErrorUsuarioExistente,
                        $"El usuario con correo '{emailTrimmed}' ya existe en la base de datos"));
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error al validar existencia por email. Fila: {Fila}, Email: {Email}", fila.NumeroFila, emailTrimmed);
                errores.Add(new ErrorValidacionDto(fila.NumeroFila, CampoErrorUsuarioExistente, $"Error al validar existencia por email: {ex.Message}"));
            }
        }

        return errores;
    }

    /// <summary>
    /// Fusiona los errores de validación de perfil en los resultados de validación por fila.
    /// Las filas con error de perfil pasan a EsValida=false y se añade el mensaje a Errores.
    /// </summary>
    private static List<ResultadoValidacionFila> FusionarErroresPerfilEnResultadosValidacion(
        List<ResultadoValidacionFila> resultadosValidacion,
        List<ErrorValidacionDto> erroresPerfil)
    {
        if (erroresPerfil.Count == 0)
        {
            return resultadosValidacion;
        }

        var porFila = resultadosValidacion.ToDictionary(r => r.NumeroFila, r => r);
        foreach (var e in erroresPerfil)
        {
            var mensaje = $"[{e.Campo}] {e.Mensaje}";
            if (porFila.TryGetValue(e.Fila, out var existente))
            {
                var erroresNuevos = existente.Errores.ToList();
                erroresNuevos.Add(mensaje);
                porFila[e.Fila] = new ResultadoValidacionFila(existente.NumeroFila, false, erroresNuevos);
            }
            else
            {
                porFila[e.Fila] = new ResultadoValidacionFila(e.Fila, false, new List<string> { mensaje });
            }
        }

        return porFila.Values.OrderBy(r => r.NumeroFila).ToList();
    }

    /// <summary>
    /// Ejecuta la validación contra Entra ID solo cuando la compañía es tipo Interno (1).
    /// Si la compañía no es Interno, no se valida Entra ID y se devuelven los resultados sin cambios.
    /// </summary>
    private static async Task<List<ResultadoValidacionFila>> ValidarEntraIdSiEsNecesarioAsync(
        List<ResultadoValidacionFila> resultadosValidacion,
        List<FilaCargaMasivaDto> filas,
        ValidarYProcesarFilasContext context,
        CancellationToken cancellationToken)
    {
        var compania = await context.CompaniaRepositorio.ObtenerPorIdAsync(context.Job.IdCompania, cancellationToken);

        if (compania == null || compania.TipoCompania != TipoUsuario.Interno)
        {
            return resultadosValidacion;
        }

        await ActualizarProgresoAsync(context.Job, context.JobRepositorio, context.ServiceBusService,
            new ActualizarProgresoRequest(32, "Validando usuarios contra Entra ID...",
                context.PasosProgreso, filas.Count), cancellationToken);

        return await ValidarUsuariosEntraIdAsync(
            resultadosValidacion, filas, context.ServicioInternalEntraId, context.Logger, cancellationToken);
    }

    private static (List<FilaCargaMasivaDto> filasValidadas, List<ResultadoValidacionFila> filasConErrores) SepararFilasValidadasYConErrores(
        List<FilaCargaMasivaDto> filas,
        List<ResultadoValidacionFila> resultadosValidacion)
    {
        var filasValidadas = resultadosValidacion
            .Where(r => r.EsValida)
            .Select(r => filas.First(f => f.NumeroFila == r.NumeroFila))
            .ToList();

        var filasConErrores = resultadosValidacion
            .Where(r => !r.EsValida)
            .ToList();

        return (filasValidadas, filasConErrores);
    }

    /// <summary>
    /// Obtiene un ErrorValidacionDto a partir del número de fila y el mensaje de error.
    /// Infiere el Campo según el contenido del mensaje para que el frontend muestre cada error por separado (Usuario Existente, Entra ID, etc.).
    /// </summary>
    private static ErrorValidacionDto ObtenerErrorValidacionDtoDesdeMensaje(int numeroFila, string mensaje)
    {
        if (mensaje.StartsWith("[Usuario Existente]", StringComparison.OrdinalIgnoreCase))
        {
            var mensajeLimpio = mensaje.Length > 19 ? mensaje.Substring(19).TrimStart() : mensaje;
            return new ErrorValidacionDto(numeroFila, "Usuario Existente", mensajeLimpio);
        }

        if (mensaje.Contains("Entra ID", StringComparison.OrdinalIgnoreCase))
        {
            return new ErrorValidacionDto(numeroFila, "Entra ID", mensaje);
        }

        if (mensaje.StartsWith("[IdPerfil]", StringComparison.OrdinalIgnoreCase))
        {
            var mensajeLimpio = mensaje.Length > 10 ? mensaje.Substring(10).TrimStart() : mensaje;
            return new ErrorValidacionDto(numeroFila, "IdPerfil", mensajeLimpio);
        }

        return new ErrorValidacionDto(numeroFila, "Validación", mensaje);
    }

    /// <summary>
    /// Marca el job como Fallido con todos los errores consolidados (headers, Excel, zonificación, Perfil, usuarios existentes en base, Entra ID)
    /// y publica el evento fallido una sola vez.
    /// </summary>
    private static async Task MarcarJobFallidoConErroresConsolidadosAsync(
        BulkLoadJob job,
        IBulkLoadJobRepositorio jobRepositorio,
        BulkLoadServiceBusService serviceBusService,
        ILogger<BulkLoadWorker> logger,
        List<ErrorValidacionDto> allErrors,
        int totalFilas,
        CancellationToken cancellationToken)
    {
        job.ErroresJson = JsonSerializer.Serialize(allErrors);
        job.FilasConErrores = allErrors.Where(e => e.Fila > 0).Select(e => e.Fila).Distinct().Count();
        job.FilasExitosas = 0;
        job.TotalFilas = totalFilas;
        job.Progreso = 40;
        job.Estado = EstadoBulkLoadJob.Fallido;
        job.FechaFinalizacion = DateTime.UtcNow;
        job.Mensaje = $"Validación completada. Se encontraron {allErrors.Count} error(es) (headers, Excel, zonificación, Perfil, usuarios existentes en base y/o Entra ID). Revise el listado antes de continuar.";

        await jobRepositorio.ActualizarAsync(job, cancellationToken);
        await serviceBusService.PublicarEventoFallidoAsync(job.Id, job.Mensaje, allErrors, cancellationToken);
        logger.LogWarning("Validación fallida con errores consolidados. JobId: {JobId}, Total errores: {Count}", job.Id, allErrors.Count);
    }

    private async Task<bool> ManejarErroresValidacionYRetornarAsync(
        BulkLoadJob job,
        IBulkLoadJobRepositorio jobRepositorio,
        BulkLoadServiceBusService serviceBusService,
        List<ResultadoValidacionFila> filasConErrores,
        int totalFilas,
        CancellationToken cancellationToken)
    {
        if (filasConErrores.Count == 0)
        {
            return false;
        }

        await ManejarErroresValidacionAsync(
            job, jobRepositorio, serviceBusService, filasConErrores, totalFilas,
            $"Validación completada. Se encontraron {filasConErrores.Count} fila(s) con error(es) en validaciones adicionales. El proceso se ha detenido.",
            cancellationToken);
        return true;
    }

    private static async Task ProcesarFilasValidadasOManejarErroresAsync(
        List<FilaCargaMasivaDto> filasValidadas,
        List<ResultadoValidacionFila> filasConErrores,
        ProcesarFilasValidadasContext context,
        CancellationToken cancellationToken)
    {
        if (filasValidadas.Count > 0)
        {
            await ActualizarProgresoAsync(context.Job, context.JobRepositorio, context.ServiceBusService, new ActualizarProgresoRequest(50, $"Procesando {filasValidadas.Count} filas válidas...", context.PasosProgreso, context.Job.TotalFilas, context.Job.FilasExitosas, context.Job.FilasConErrores), cancellationToken);

            await ProcesarFilasValidadasAsync(filasValidadas, context, cancellationToken);
        }
        else if (filasConErrores.Count > 0)
        {
            context.Logger.LogWarning("Todas las filas tienen errores. JobId: {JobId}, Total errores: {Errores}",
                context.Job.Id, filasConErrores.Count);
            await ActualizarProgresoAsync(context.Job, context.JobRepositorio, context.ServiceBusService, new ActualizarProgresoRequest(45, $"Todas las filas tienen errores de validación. Total: {filasConErrores.Count} error(es)", context.PasosProgreso, context.Job.TotalFilas, context.Job.FilasExitosas, context.Job.FilasConErrores), cancellationToken);
        }
    }

    private async Task ManejarExcepcionProcesamientoAsync(
        BulkLoadJob job,
        IBulkLoadJobRepositorio jobRepositorio,
        BulkLoadServiceBusService serviceBusService,
        Exception ex)
    {
        _logger.LogError(ex, "Error al procesar job: {JobId}", job.Id);

        job.Estado = EstadoBulkLoadJob.Fallido;
        job.FechaFinalizacion = DateTime.UtcNow;
        job.Mensaje = $"Error: {ex.Message}";
        await jobRepositorio.ActualizarAsync(job, CancellationToken.None);

        await serviceBusService.PublicarEventoFallidoAsync(
            job.Id, ex.Message, null, CancellationToken.None);
    }

    #endregion

    private async Task ProcesarJobAsync(
        BulkLoadJob job,
        ProcesarJobContext context,
        CancellationToken cancellationToken)
    {
        try
        {
            var pasosProgreso = await InicializarProcesamientoAsync(job, context.JobRepositorio, context.ServiceBusService, cancellationToken);

            var contextDatosValidacion = new ObtenerDatosValidacionContext(job, context.JobRepositorio, context.ServiceBusService, pasosProgreso, 0);
            var (nivelesPorIdZona, lugaresPorId, tiposIdentificacion, tiposZonaPorNivel) =
                await ObtenerDatosValidacionAsync(contextDatosValidacion, cancellationToken);

            var contextDescargar = new DescargarYLeerExcelContext(job, context.JobRepositorio, context.ExcelService, context.BlobStorageService, context.ServiceBusService, pasosProgreso, tiposZonaPorNivel);
            var (filas, headersZonificacion) = await DescargarYLeerExcelAsync(contextDescargar, cancellationToken);

            var contextHeaders = new ValidarHeadersZonificacionContext(job, context.JobRepositorio, context.ServiceBusService, context.Logger, headersZonificacion, tiposZonaPorNivel);
            var (tieneErroresHeaders, erroresHeaders) = await ValidarHeadersZonificacionAsync(contextHeaders, cancellationToken);

            var allErrors = new List<ErrorValidacionDto>();
            if (tieneErroresHeaders)
            {
                allErrors.AddRange(erroresHeaders);
            }

            var contextValidacion = new ValidarFilasExcelContext(
                job,
                context.JobRepositorio,
                context.ServiceBusService,
                nivelesPorIdZona,
                lugaresPorId,
                tiposIdentificacion,
                pasosProgreso,
                context.Logger);

            var resultadosValidacion = await ValidarFilasExcelAsync(filas, contextValidacion, cancellationToken);

            var contextValidarYProcesar = new ValidarYProcesarFilasContext(
                job,
                context.JobRepositorio,
                context.ServiceBusService,
                context.CompaniaRepositorio,
                context.ServicioInternalEntraId,
                context.UsuarioRepositorio,
                pasosProgreso,
                context.Logger);

            var (filasValidadas, filasConErrores) = await ValidarYProcesarFilasAsync(
                filas, resultadosValidacion, contextValidarYProcesar, cancellationToken);

            var erroresFilas = filasConErrores
                .SelectMany(r => r.Errores.Select(e => ObtenerErrorValidacionDtoDesdeMensaje(r.NumeroFila, e)))
                .ToList();
            allErrors.AddRange(erroresFilas);

            if (allErrors.Count > 0)
            {
                await MarcarJobFallidoConErroresConsolidadosAsync(
                    job,
                    context.JobRepositorio,
                    context.ServiceBusService,
                    context.Logger,
                    allErrors,
                    filas.Count,
                    cancellationToken);
                return;
            }

            job.FilasConErrores = filasConErrores.Count;
            job.FilasExitosas = filasValidadas.Count;

            // Usar cadena de responsabilidad para validar usuarios existentes y crear usuarios
            var contextoProcesamiento = new ContextoProcesamiento(
                job.IdCompania,
                job,
                context.JobRepositorio,
                context.ServiceBusService,
                context.MapperService,
                context.CrearUsuarioCasoDeUso,
                context.UsuarioRepositorio,
                pasosProgreso,
                context.Logger,
                filasValidadas); // Pasar solo las filas validadas para creación

            // Construir cadena: Validar usuarios existentes -> Crear usuarios
            var validarUsuariosHandler = new ValidarUsuariosExistentesHandler();
            var crearUsuariosHandler = new CrearUsuariosHandler();
            validarUsuariosHandler.SetNext(crearUsuariosHandler);

            // Ejecutar cadena de responsabilidad
            // IMPORTANTE: Usar TODAS las filas del Excel para validar usuarios existentes
            // El handler de creación usará solo las filas validadas del contexto
            var resultadoProcesamiento = await validarUsuariosHandler.ProcesarAsync(
                filas, contextoProcesamiento, cancellationToken);

            // Si falló pero el job no se marcó Fallido (ej. errores en creación), finalizar al 100% para no dejarlo colgado.
            if (!resultadoProcesamiento.Exitoso)
            {
                if (job.Estado != EstadoBulkLoadJob.Fallido)
                {
                    await FinalizarJobAsync(job, context.JobRepositorio, context.ServiceBusService, context.Logger, pasosProgreso, cancellationToken);
                }
                return;
            }

            await FinalizarJobAsync(job, context.JobRepositorio, context.ServiceBusService, context.Logger, pasosProgreso, cancellationToken);
        }
        catch (Exception ex)
        {
            await ManejarExcepcionProcesamientoAsync(job, context.JobRepositorio, context.ServiceBusService, ex);
            throw;
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_processor != null)
        {
            await _processor.StopProcessingAsync(cancellationToken);
        }
        await base.StopAsync(cancellationToken);
    }
}

