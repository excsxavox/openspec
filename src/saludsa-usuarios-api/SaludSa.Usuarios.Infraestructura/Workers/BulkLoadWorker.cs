using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SaludSa.Usuarios.Infraestructura.Servicios;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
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
        // Obtener la cadena de conexión desde Key Vault
        // El secreto "ServiceBus--ConnectionString" se mapea automáticamente a "ServiceBus:ConnectionString"
        var connectionString = _configuration["ServiceBus:ConnectionString"];

        _logger.LogInformation("=== BulkLoadWorker: ExecuteAsync iniciado - Verificando configuración de ServiceBus ===");

        // Validar que la cadena de conexión esté presente
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            _logger.LogWarning("=== BulkLoadWorker: ServiceBus:ConnectionString NO está configurado === BulkLoadWorker no se iniciará. Verifica que el secreto 'ServiceBus--ConnectionString' esté configurado en Key Vault");

            // Listar configuraciones relacionadas para diagnóstico
            _logger.LogInformation("Buscando configuraciones de ServiceBus:");
            var serviceBusSection = _configuration.GetSection("ServiceBus");
            foreach (var item in serviceBusSection.GetChildren())
            {
                var value = item.Key.Contains("Connection", StringComparison.OrdinalIgnoreCase)
                    ? "[NO CONFIGURADO]"
                    : item.Value ?? "[NULL]";
                _logger.LogInformation("  ServiceBus:{Key} = {Value}", item.Key, value);
            }

            await Task.Delay(Timeout.Infinite, stoppingToken);
            return;
        }

        // Validar formato básico de la cadena de conexión
        if (!connectionString.Contains("Endpoint=sb://") && !connectionString.Contains("Endpoint=https://"))
        {
            _logger.LogError("=== BulkLoadWorker: ServiceBus:ConnectionString tiene formato inválido === Debe empezar con 'Endpoint=sb://' o 'Endpoint=https://'. Valor recibido tiene formato inválido");
            await Task.Delay(Timeout.Infinite, stoppingToken);
            return;
        }

        var queueName = _configuration["ServiceBus:BulkLoadJobsQueue"] ?? "bulk-load-jobs-queue";

        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                var previewLength = Math.Min(30, connectionString.Length);
                var connectionStringPreview = string.Concat(connectionString.AsSpan(0, previewLength), "...");
                _logger.LogInformation("=== BulkLoadWorker: Iniciando conexión a Service Bus - Queue: {QueueName}, ConnectionString (primeros 30 caracteres): {Preview} ===",
                    queueName, connectionStringPreview);
            }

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
            catch (OperationCanceledException)
            {
                _logger.LogInformation("BulkLoadWorker recibió señal de cancelación");
            }

            _logger.LogInformation("BulkLoadWorker detenido");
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
    private async Task ProcesarMensajeAsync(ProcessMessageEventArgs args)
    {
        var jobId = args.Message.Body.ToString();
        _logger.LogInformation("Procesando job de carga masiva desde Service Bus: {JobId}", jobId);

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

            await ProcesarJobAsync(job, jobRepositorio, excelService, blobStorageService, serviceBusService, crearUsuarioCasoDeUso, mapperService, companiaRepositorio, servicioInternalEntraId, args.CancellationToken);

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

    private record ActualizarProgresoRequest(
        int Progreso,
        string Mensaje,
        List<ProgresoPasoDto> PasosProgreso,
        int TotalFilas = 0,
        int FilasExitosas = 0,
        int FilasConErrores = 0);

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

    private async Task<(HashSet<string> tiposZona, HashSet<string> nombresZona, Dictionary<string, int> nivelesPorTipo, Dictionary<string, int> nivelesPorNombre)> ObtenerZonasDisponiblesAsync(
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        var tiposZonaDisponibles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var nombresZonaDisponibles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var nivelesPorTipoZona = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var nivelesPorNombreZona = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        try
        {
            var jerarquiaZonas = await ObtenerJerarquiaZonasAsync(idCompania, cancellationToken);
            ProcesarZonas(jerarquiaZonas, tiposZonaDisponibles, nombresZonaDisponibles, nivelesPorTipoZona, nivelesPorNombreZona);
            LogZonasObtenidas(tiposZonaDisponibles, nombresZonaDisponibles, nivelesPorTipoZona);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudieron obtener las zonas disponibles para validación. Continuando con validación básica del Excel.");
        }

        return (tiposZonaDisponibles, nombresZonaDisponibles, nivelesPorTipoZona, nivelesPorNombreZona);
    }

    private async Task<JerarquiaZonasRespuesta> ObtenerJerarquiaZonasAsync(Guid idCompania, CancellationToken cancellationToken)
    {
        using var scopeZonas = _serviceProvider.CreateScope();
        var obtenerJerarquiaZonasCasoDeUso = scopeZonas.ServiceProvider.GetRequiredService<ObtenerJerarquiaZonasCasoDeUso>();
        return await obtenerJerarquiaZonasCasoDeUso.EjecutarAsync(idCompania, cancellationToken);
    }

    private static void ProcesarZonas(
        JerarquiaZonasRespuesta jerarquiaZonas,
        HashSet<string> tiposZonaDisponibles,
        HashSet<string> nombresZonaDisponibles,
        Dictionary<string, int> nivelesPorTipoZona,
        Dictionary<string, int> nivelesPorNombreZona)
    {
        foreach (var zona in jerarquiaZonas.Zonas)
        {
            ExtraerZonasRecursivamente(zona, tiposZonaDisponibles, nombresZonaDisponibles, nivelesPorTipoZona, nivelesPorNombreZona);
        }
    }

    private void LogZonasObtenidas(
        HashSet<string> tiposZonaDisponibles,
        HashSet<string> nombresZonaDisponibles,
        Dictionary<string, int> nivelesPorTipoZona)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Zonas disponibles obtenidas. Tipos: {TiposCount}, Nombres: {NombresCount}, Niveles: {NivelesCount}",
                tiposZonaDisponibles.Count, nombresZonaDisponibles.Count, nivelesPorTipoZona.Count);
        }
    }

    private static void ExtraerZonasRecursivamente(
        JerarquiaZonaDto zona,
        HashSet<string> tiposZonaDisponibles,
        HashSet<string> nombresZonaDisponibles,
        Dictionary<string, int> nivelesPorTipoZona,
        Dictionary<string, int> nivelesPorNombreZona)
    {
        AgregarTipoZonaSiExiste(zona, tiposZonaDisponibles, nivelesPorTipoZona);
        AgregarNombreZonaSiExiste(zona, nombresZonaDisponibles, nivelesPorNombreZona);

        if (zona.Hijos != null)
        {
            foreach (var hijo in zona.Hijos)
            {
                ExtraerZonasRecursivamente(hijo, tiposZonaDisponibles, nombresZonaDisponibles, nivelesPorTipoZona, nivelesPorNombreZona);
            }
        }
    }

    private static void AgregarTipoZonaSiExiste(
        JerarquiaZonaDto zona,
        HashSet<string> tiposZonaDisponibles,
        Dictionary<string, int> nivelesPorTipoZona)
    {
        if (string.IsNullOrWhiteSpace(zona.TipoZona))
            return;

        var tipoNormalizado = zona.TipoZona.Trim();
        tiposZonaDisponibles.Add(tipoNormalizado);
        
        if (!nivelesPorTipoZona.ContainsKey(tipoNormalizado))
        {
            nivelesPorTipoZona[tipoNormalizado] = zona.Nivel;
        }
    }

    private static void AgregarNombreZonaSiExiste(
        JerarquiaZonaDto zona,
        HashSet<string> nombresZonaDisponibles,
        Dictionary<string, int> nivelesPorNombreZona)
    {
        if (string.IsNullOrWhiteSpace(zona.NombreZona))
            return;

        var nombreNormalizado = zona.NombreZona.Trim();
        nombresZonaDisponibles.Add(nombreNormalizado);
        
        if (!nivelesPorNombreZona.TryGetValue(nombreNormalizado, out _))
        {
            nivelesPorNombreZona[nombreNormalizado] = zona.Nivel;
        }
    }

    private async Task<Dictionary<string, JerarquiaLugarDto>> ObtenerLugaresDisponiblesAsync(
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        var lugaresPorCodigo = new Dictionary<string, JerarquiaLugarDto>(StringComparer.OrdinalIgnoreCase);

        try
        {
            using var scopeLugares = _serviceProvider.CreateScope();
            var obtenerJerarquiaLugaresCasoDeUso = scopeLugares.ServiceProvider.GetRequiredService<ObtenerJerarquiaLugaresCasoDeUso>();
            var jerarquiaLugares = await obtenerJerarquiaLugaresCasoDeUso.EjecutarAsync(idCompania, cancellationToken);

            // Extraer todos los lugares y construir diccionario por código para validación
            void ProcesarLugar(JerarquiaLugarDto lugar)
            {
                // Agregar a diccionario por código (case-insensitive)
                if (!string.IsNullOrWhiteSpace(lugar.CodigoLugar))
                {
                    var codigo = lugar.CodigoLugar.Trim();
                    if (!lugaresPorCodigo.TryGetValue(codigo, out _))
                    {
                        lugaresPorCodigo[codigo] = lugar;
                    }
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

        return lugaresPorCodigo;
    }

    private async Task<HashSet<string>> ObtenerTiposIdentificacionValidosAsync(CancellationToken cancellationToken)
    {
        var tiposIdentificacionValidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            using var scopeCatalogos = _serviceProvider.CreateScope();
            var catalogosGrpcClient = scopeCatalogos.ServiceProvider.GetRequiredService<ICatalogosGrpcClient>();
            var respuesta = await catalogosGrpcClient.ObtenerCatalogoPorCodigoAsync("TIPOS_IDENTIFICACION", null, cancellationToken);

            if (respuesta.Exito && !string.IsNullOrEmpty(respuesta.DatosJson))
            {
                var catalogoCompleto = JsonSerializer.Deserialize<GrpcContratos.CatalogoCompletoDto>(respuesta.DatosJson, JsonOptionsCaseInsensitive);

                if (catalogoCompleto?.Detalles != null)
                {
                    var codigosValidos = catalogoCompleto.Detalles
                        .Where(d => d.Activo && !string.IsNullOrWhiteSpace(d.Codigo))
                        .Select(d => d.Codigo.Trim().ToUpperInvariant())
                        .ToList();
                    foreach (var codigo in codigosValidos)
                    {
                        tiposIdentificacionValidos.Add(codigo);
                    }
                }
            }
            else
            {
                _logger.LogWarning("No se pudo obtener el catálogo TIPOS_IDENTIFICACION. Mensaje: {Mensaje}", respuesta.Mensaje);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudieron obtener los tipos de identificación para validación.");
        }

        return tiposIdentificacionValidos;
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

    private async Task ProcesarJobAsync(
        BulkLoadJob job,
        IBulkLoadJobRepositorio jobRepositorio,
        ExcelBulkLoadService excelService,
        IBlobStorageService blobStorageService,
        BulkLoadServiceBusService serviceBusService,
        CrearUsuarioCasoDeUso crearUsuarioCasoDeUso,
        BulkLoadMapperService mapperService,
        ICompaniaRepositorio companiaRepositorio,
        IServicioInternalEntraId servicioInternalEntraId,
        CancellationToken cancellationToken)
    {
        // Lista para mantener el historial de pasos del proceso
        var pasosProgreso = new List<ProgresoPasoDto>();

        try
        {
            // Actualizar estado a Procesando
            job.Estado = EstadoBulkLoadJob.Procesando;
            job.FechaInicio = DateTime.UtcNow;
            await ActualizarProgresoAsync(job, jobRepositorio, serviceBusService, new ActualizarProgresoRequest(5, "Iniciando procesamiento del archivo Excel...", pasosProgreso), cancellationToken);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Procesando job: {JobId}, Archivo: {Archivo}", job.Id, job.NombreArchivo);
            }

            // Paso 1: Descargar Excel desde Blob Storage
            await ActualizarProgresoAsync(job, jobRepositorio, serviceBusService, new ActualizarProgresoRequest(10, "Descargando archivo Excel desde Blob Storage...", pasosProgreso), cancellationToken);

            Stream excelStream;
            try
            {
                excelStream = await blobStorageService.DescargarArchivoAsync(job.RutaBlob, cancellationToken);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Error al descargar el archivo Excel: {ex.Message}", ex);
            }

            // Paso 2: Leer Excel (hoja 3)
            await ActualizarProgresoAsync(job, jobRepositorio, serviceBusService, new ActualizarProgresoRequest(20, "Leyendo archivo Excel...", pasosProgreso), cancellationToken);

            List<FilaCargaMasivaDto> filas;
            try
            {
                filas = await excelService.LeerExcelAsync(excelStream, cancellationToken);
                job.TotalFilas = filas.Count;
            }
            finally
            {
                await excelStream.DisposeAsync();
            }

            if (filas.Count == 0)
            {
                throw new InvalidOperationException("El archivo Excel no contiene filas de datos");
            }

            // Paso 4: Obtener zonas disponibles de la compañía para validación (opcional, continuar si falla)
            await ActualizarProgresoAsync(job, jobRepositorio, serviceBusService, new ActualizarProgresoRequest(25, "Obteniendo zonas disponibles de la compañía...", pasosProgreso, filas.Count), cancellationToken);

            var (tiposZonaDisponibles, nombresZonaDisponibles, nivelesPorTipoZona, nivelesPorNombreZona) =
                await ObtenerZonasDisponiblesAsync(job.IdCompania, cancellationToken);

            // Paso 5: Obtener lugares disponibles de la compañía para validación de zonificación (opcional)
            await ActualizarProgresoAsync(job, jobRepositorio, serviceBusService, new ActualizarProgresoRequest(26, "Obteniendo lugares disponibles de la compañía...", pasosProgreso, filas.Count), cancellationToken);

            var lugaresPorCodigo = await ObtenerLugaresDisponiblesAsync(job.IdCompania, cancellationToken);

            // Paso 5.5: Obtener tipos de identificación válidos desde el catálogo para validación (opcional)
            var tiposIdentificacionValidos = await ObtenerTiposIdentificacionValidosAsync(cancellationToken);

            // Paso 6: Validar filas del Excel PRIMERO (antes de otras validaciones)
            await ActualizarProgresoAsync(job, jobRepositorio, serviceBusService, new ActualizarProgresoRequest(30, $"Validando {filas.Count} filas...", pasosProgreso, job.TotalFilas), cancellationToken);

            var resultadosValidacion = ExcelBulkLoadService.ValidarFilas(
                filas,
                tiposZonaDisponibles,
                nombresZonaDisponibles,
                lugaresPorCodigo,
                nivelesPorTipoZona,
                nivelesPorNombreZona,
                tiposIdentificacionValidos);

            // Separar filas validadas y con errores después de la validación del Excel
            var filasConErroresExcel = resultadosValidacion
                .Where(r => !r.EsValida)
                .ToList();

            // Si hay errores en el Excel, detener el proceso y devolver todos los errores
            if (filasConErroresExcel.Count > 0)
            {
                var erroresDto = filasConErroresExcel
                    .SelectMany(r => r.Errores.Select(e => new ErrorValidacionDto(r.NumeroFila, "Validación Excel", e)))
                    .ToList();

                job.ErroresJson = JsonSerializer.Serialize(erroresDto);
                job.FilasConErrores = filasConErroresExcel.Count;
                job.FilasExitosas = 0;
                job.TotalFilas = filas.Count;
                job.Progreso = 40;
                job.Estado = EstadoBulkLoadJob.Fallido;
                job.FechaFinalizacion = DateTime.UtcNow;
                job.Mensaje = $"Validación del Excel completada. Se encontraron {filasConErroresExcel.Count} fila(s) con error(es). El proceso se ha detenido. Revise los errores antes de continuar.";

                await jobRepositorio.ActualizarAsync(job, cancellationToken);
                await serviceBusService.PublicarEventoFallidoAsync(
                    job.Id, job.Mensaje, erroresDto, cancellationToken);

                _logger.LogWarning("Validación del Excel fallida. JobId: {JobId}", job.Id);
                return;
            }

            // Si no hay errores del Excel, continuar con las otras validaciones
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Validación del Excel exitosa. JobId: {JobId}", job.Id);
            }

            // Paso 3: Validar códigos de perfil contra el API de Perfiles (solo si no hay errores del Excel)
            await ActualizarProgresoAsync(job, jobRepositorio, serviceBusService, new ActualizarProgresoRequest(32, "Validando códigos de perfil contra el API de Perfiles...", pasosProgreso, filas.Count), cancellationToken);

            using (var scopePerfil = _serviceProvider.CreateScope())
            {
                var perfilApiService = scopePerfil.ServiceProvider.GetRequiredService<PerfilApiService>();
                var erroresPerfil = await perfilApiService.ValidarIdsPerfilAsync(filas, job.IdCompania, cancellationToken);

                // Si hay errores de perfil, detener el proceso y reportar
                if (erroresPerfil.Count > 0)
                {
                    var erroresDto = erroresPerfil
                        .Select(e => new ErrorValidacionDto(e.Fila, "IdPerfil", e.Mensaje))
                        .ToList();

                    job.ErroresJson = JsonSerializer.Serialize(erroresDto);
                    job.FilasConErrores = erroresPerfil.Count;
                    job.TotalFilas = filas.Count;
                    job.FilasExitosas = 0;
                    job.Progreso = 35;
                    job.Estado = EstadoBulkLoadJob.Fallido;
                    job.FechaFinalizacion = DateTime.UtcNow;
                    job.Mensaje = $"Validación de perfiles fallida. Se encontraron {erroresPerfil.Count} ID(s) de perfil inválido(s). El proceso se ha detenido.";

                    await jobRepositorio.ActualizarAsync(job, cancellationToken);
                    await serviceBusService.PublicarEventoFallidoAsync(
                        job.Id, job.Mensaje, erroresDto, cancellationToken);

                    _logger.LogWarning("Validación de perfiles fallida. JobId: {JobId}, Errores: {Errores}",
                        job.Id, string.Join("; ", erroresPerfil.Select(e => $"Fila {e.Fila}: {e.Mensaje}")));

                    // No lanzar excepción, solo retornar para detener el proceso
                    return;
                }
            }

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Validación de perfiles exitosa. JobId: {JobId}", job.Id);
            }

            // Paso 6.5: Validar usuarios contra Entra ID si la compañía es INTERNA
            var compania = await companiaRepositorio.ObtenerPorIdAsync(job.IdCompania, cancellationToken);
            if (compania != null && compania.TipoCompania == TipoUsuario.Interno)
            {
                await ActualizarProgresoAsync(job, jobRepositorio, serviceBusService, new ActualizarProgresoRequest(32, "Validando usuarios contra Entra ID...", pasosProgreso, filas.Count), cancellationToken);

                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation("Validando usuarios contra Entra ID para compañía INTERNA. JobId: {JobId}, Total filas: {Total}",
                        job.Id, filas.Count);
                }

                // Validar cada fila válida contra Entra ID
                var resultadosActualizados = new List<ResultadoValidacionFila>();
                foreach (var resultado in resultadosValidacion)
                {
                    var fila = filas.FirstOrDefault(f => f.NumeroFila == resultado.NumeroFila);
                    if (fila == null)
                    {
                        resultadosActualizados.Add(resultado);
                        continue;
                    }

                    // Solo validar contra Entra ID si la fila pasó las validaciones anteriores y tiene email
                    if (resultado.EsValida && !string.IsNullOrWhiteSpace(fila.Email))
                    {
                        try
                        {
                            var existeEnEntraId = await servicioInternalEntraId.UsuarioExisteAsync(
                                fila.Email.Trim(),
                                cancellationToken);

                            if (!existeEnEntraId)
                            {
                                // Agregar error de Entra ID y marcar como inválida
                                var erroresActualizados = new List<string>(resultado.Errores)
                                {
                                    $"Fila {fila.NumeroFila}: EMAIL - El usuario con correo {fila.Email} no se encuentra registrado en Entra ID"
                                };
                                resultadosActualizados.Add(new ResultadoValidacionFila(
                                    resultado.NumeroFila,
                                    false, // Marcar como inválida
                                    erroresActualizados));

                                _logger.LogWarning("Usuario no encontrado en Entra ID. Fila: {Fila}, Email: {Email}",
                                    fila.NumeroFila, fila.Email);
                            }
                            else
                            {
                                // Mantener el resultado válido
                                resultadosActualizados.Add(resultado);
                            }
                        }
                        catch (Exception ex)
                        {
                            // Si hay error al validar contra Entra ID, agregar error y marcar como inválida
                            var erroresActualizados = new List<string>(resultado.Errores)
                            {
                                $"Fila {fila.NumeroFila}: EMAIL - Error al validar el usuario en Entra ID: {ex.Message}"
                            };
                            resultadosActualizados.Add(new ResultadoValidacionFila(
                                resultado.NumeroFila,
                                false, // Marcar como inválida
                                erroresActualizados));

                            _logger.LogError(ex, "Error al validar usuario contra Entra ID. Fila: {Fila}, Email: {Email}",
                                fila.NumeroFila, fila.Email);
                        }
                    }
                    else
                    {
                        // Mantener el resultado original si ya tiene errores o no tiene email
                        resultadosActualizados.Add(resultado);
                    }
                }

                resultadosValidacion = resultadosActualizados;
            }

            var filasValidadas = resultadosValidacion
                .Where(r => r.EsValida)
                .Select(r => filas.First(f => f.NumeroFila == r.NumeroFila))
                .ToList();

            var filasConErrores = resultadosValidacion
                .Where(r => !r.EsValida)
                .ToList();

            job.FilasConErrores = filasConErrores.Count;
            job.FilasExitosas = filasValidadas.Count;

            // Si hay errores después de las validaciones adicionales (Entra ID), también detener
            if (filasConErrores.Count > 0)
            {
                await ManejarErroresValidacionAsync(
                    job, jobRepositorio, serviceBusService, filasConErrores, filas.Count,
                    $"Validación completada. Se encontraron {filasConErrores.Count} fila(s) con error(es) en validaciones adicionales. El proceso se ha detenido.",
                    cancellationToken);
                return;
            }

            // Paso 5: Procesar filas válidas
            if (filasValidadas.Count > 0)
            {
                await ActualizarProgresoAsync(job, jobRepositorio, serviceBusService, new ActualizarProgresoRequest(50, $"Procesando {filasValidadas.Count} filas válidas...", pasosProgreso, job.TotalFilas, job.FilasExitosas, job.FilasConErrores), cancellationToken);

                // Procesar filas válidas creando usuarios
                int usuariosCreados = 0;
                int procesadas = 0;

                foreach (var fila in filasValidadas)
                {
                    try
                    {
                        // Mapear fila a CrearUsuarioSolicitud
                        var crearUsuarioRequest = await mapperService.MapearFilaAUsuarioAsync(fila, job.IdCompania, cancellationToken);

                        if (crearUsuarioRequest == null)
                        {
                            _logger.LogWarning("No se pudo mapear la fila {Fila} a CrearUsuarioSolicitud", fila.NumeroFila);
                            job.FilasConErrores++;
                            job.FilasExitosas--;

                            // Agregar error al JSON
                            var erroresActuales = string.IsNullOrWhiteSpace(job.ErroresJson)
                                ? new List<ErrorValidacionDto>()
                                : JsonSerializer.Deserialize<List<ErrorValidacionDto>>(job.ErroresJson) ?? new List<ErrorValidacionDto>();
                            erroresActuales.Add(new ErrorValidacionDto(fila.NumeroFila, "Mapeo", "No se pudo mapear la fila a CrearUsuarioSolicitud"));
                            job.ErroresJson = JsonSerializer.Serialize(erroresActuales);

                            continue;
                        }

                        // Crear usuario usando el caso de uso existente
                        await crearUsuarioCasoDeUso.EjecutarAsync(crearUsuarioRequest, cancellationToken);
                        usuariosCreados++;

                        procesadas++;
                        var progreso = 50 + (int)((procesadas / (double)filasValidadas.Count) * 40);
                        job.Progreso = progreso;
                        job.FilasExitosas = usuariosCreados;

                        // Publicar progreso cada 10 filas o al final
                        if (procesadas % 10 == 0 || procesadas == filasValidadas.Count)
                        {
                            // Actualizar el paso de progreso si el porcentaje cambió significativamente
                            var mensajeProgreso = $"Procesadas {procesadas} de {filasValidadas.Count} filas";
                            pasosProgreso.Add(new ProgresoPasoDto(job.Progreso, mensajeProgreso, DateTime.UtcNow));
                            await jobRepositorio.ActualizarAsync(job, cancellationToken);
                            await serviceBusService.PublicarEventoProgresoAsync(
                                new PublicarEventoProgresoRequest(job.Id, job.Estado.ToString(), job.Progreso, job.TotalFilas, job.FilasExitosas, job.FilasConErrores, mensajeProgreso, pasosProgreso), cancellationToken);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error al procesar fila {Fila}: {Error}", fila.NumeroFila, ex.Message);
                        job.FilasConErrores++;
                        job.FilasExitosas--;

                        // Agregar error al JSON
                        var erroresActuales = string.IsNullOrWhiteSpace(job.ErroresJson)
                            ? new List<ErrorValidacionDto>()
                            : JsonSerializer.Deserialize<List<ErrorValidacionDto>>(job.ErroresJson) ?? new List<ErrorValidacionDto>();
                        erroresActuales.Add(new ErrorValidacionDto(fila.NumeroFila, "Procesamiento", $"Error al crear usuario: {ex.Message}"));
                        job.ErroresJson = JsonSerializer.Serialize(erroresActuales);
                    }
                }

                job.FilasExitosas = usuariosCreados;
            }
            else if (filasConErrores.Count > 0)
            {
                _logger.LogWarning("Todas las filas tienen errores. JobId: {JobId}, Total errores: {Errores}",
                    job.Id, filasConErrores.Count);
                await ActualizarProgresoAsync(job, jobRepositorio, serviceBusService, new ActualizarProgresoRequest(45, $"Todas las filas tienen errores de validación. Total: {filasConErrores.Count} error(es)", pasosProgreso, job.TotalFilas, job.FilasExitosas, job.FilasConErrores), cancellationToken);
            }

            // Paso 6: Completar job
            job.Progreso = 100;
            job.Estado = EstadoBulkLoadJob.Completado;
            job.FechaFinalizacion = DateTime.UtcNow;
            job.Mensaje = $"Proceso completado. Exitosas: {job.FilasExitosas}, Con errores: {job.FilasConErrores}";
            await jobRepositorio.ActualizarAsync(job, cancellationToken);
            await serviceBusService.PublicarEventoCompletadoAsync(
                job.Id, job.TotalFilas, job.FilasExitosas, job.FilasConErrores, cancellationToken);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Job completado: {JobId}", job.Id);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al procesar job: {JobId}", job.Id);

            job.Estado = EstadoBulkLoadJob.Fallido;
            job.FechaFinalizacion = DateTime.UtcNow;
            job.Mensaje = $"Error: {ex.Message}";
            await jobRepositorio.ActualizarAsync(job, cancellationToken);

            await serviceBusService.PublicarEventoFallidoAsync(
                job.Id, ex.Message, null, cancellationToken);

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

