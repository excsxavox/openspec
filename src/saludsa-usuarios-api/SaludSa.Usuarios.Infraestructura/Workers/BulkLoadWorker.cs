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
        // Log inmediato para confirmar que el worker se está ejecutando
        _logger.LogInformation("=== BulkLoadWorker: ExecuteAsync iniciado ===");

        // Obtener la cadena de conexión desde Key Vault
        // El secreto "ServiceBus--ConnectionString" se mapea automáticamente a "ServiceBus:ConnectionString"
        var connectionString = _configuration["ServiceBus:ConnectionString"];

        _logger.LogInformation("BulkLoadWorker: Verificando configuración de ServiceBus:ConnectionString...");

        // Validar que la cadena de conexión esté presente
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            _logger.LogWarning("=== BulkLoadWorker: ServiceBus:ConnectionString NO está configurado ===");
            _logger.LogWarning("BulkLoadWorker no se iniciará. Verifica que el secreto 'ServiceBus--ConnectionString' esté configurado en Key Vault");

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

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("BulkLoadWorker: ServiceBus:ConnectionString encontrado (longitud: {Length} caracteres)", connectionString.Length);
        }

        // Validar formato básico de la cadena de conexión
        if (!connectionString.Contains("Endpoint=sb://") && !connectionString.Contains("Endpoint=https://"))
        {
            _logger.LogError("=== BulkLoadWorker: ServiceBus:ConnectionString tiene formato inválido ===");
            _logger.LogError("Debe empezar con 'Endpoint=sb://' o 'Endpoint=https://'");
            _logger.LogError("Valor recibido (primeros 50 caracteres): {ConnectionStringPreview}",
                connectionString.Length > 50 ? connectionString.Substring(0, 50) + "..." : connectionString);
            await Task.Delay(Timeout.Infinite, stoppingToken);
            return;
        }

        var queueName = _configuration["ServiceBus:BulkLoadJobsQueue"] ?? "bulk-load-jobs-queue";
        _logger.LogInformation("BulkLoadWorker: Queue configurada: {QueueName}", queueName);

        try
        {
            _logger.LogInformation("=== BulkLoadWorker: Iniciando conexión a Service Bus ===");
            _logger.LogInformation("Queue: {QueueName}", queueName);
            _logger.LogInformation("ConnectionString (primeros 30 caracteres): {Preview}",
                connectionString.Substring(0, Math.Min(30, connectionString.Length)) + "...");

            var client = new ServiceBusClient(connectionString);
            _processor = client.CreateProcessor(queueName, new ServiceBusProcessorOptions
            {
                MaxConcurrentCalls = 2,
                AutoCompleteMessages = false
            });

            _processor.ProcessMessageAsync += ProcesarMensajeAsync;
            _processor.ProcessErrorAsync += ProcesarErrorAsync;

            _logger.LogInformation("=== BulkLoadWorker INICIADO CORRECTAMENTE ===");
            _logger.LogInformation("Escuchando cola: {QueueName}", queueName);
            _logger.LogInformation("MaxConcurrentCalls: 2");

            await _processor.StartProcessingAsync(stoppingToken);

            _logger.LogInformation("BulkLoadWorker: Processor iniciado, esperando mensajes...");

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
            _logger.LogError(ex, "=== BulkLoadWorker: Error al parsear ServiceBus:ConnectionString ===");
            _logger.LogError("Verifica que el valor en Key Vault sea una cadena de conexión válida.");
            _logger.LogError("Valor recibido (primeros 100 caracteres): {ConnectionStringPreview}",
                connectionString.Length > 100 ? connectionString.Substring(0, 100) + "..." : connectionString);
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (Azure.Messaging.ServiceBus.ServiceBusException ex)
        {
            _logger.LogError(ex, "=== BulkLoadWorker: Error de Service Bus ===");
            _logger.LogError("Reason: {Reason}, Queue: {QueueName}", ex.Reason, queueName);
            _logger.LogError("Verifica que la cola '{QueueName}' exista y que la cadena de conexión tenga permisos", queueName);
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "=== BulkLoadWorker: Error inesperado ===");
            _logger.LogError("Tipo de excepción: {ExceptionType}", ex.GetType().Name);
            _logger.LogError("Mensaje: {Message}", ex.Message);
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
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
            _logger.LogError("ServiceBus Error - Reason: {Reason}, IsTransient: {IsTransient}",
                sbEx.Reason, sbEx.IsTransient);
        }

        return Task.CompletedTask;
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
            job.Progreso = 5;
            job.Mensaje = "Iniciando procesamiento del archivo Excel...";
            pasosProgreso.Add(new ProgresoPasoDto(job.Progreso, job.Mensaje, DateTime.UtcNow));
            await jobRepositorio.ActualizarAsync(job, cancellationToken);
            await serviceBusService.PublicarEventoProgresoAsync(
                job.Id, job.Estado.ToString(), job.Progreso, 0, 0, 0, job.Mensaje, pasosProgreso, cancellationToken);

            _logger.LogInformation("Procesando job: {JobId}, Archivo: {Archivo}", job.Id, job.NombreArchivo);

            // Paso 1: Descargar Excel desde Blob Storage
            job.Progreso = 10;
            job.Mensaje = "Descargando archivo Excel desde Blob Storage...";
            pasosProgreso.Add(new ProgresoPasoDto(job.Progreso, job.Mensaje, DateTime.UtcNow));
            await jobRepositorio.ActualizarAsync(job, cancellationToken);
            await serviceBusService.PublicarEventoProgresoAsync(
                job.Id, job.Estado.ToString(), job.Progreso, 0, 0, 0, job.Mensaje, pasosProgreso, cancellationToken);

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
            job.Progreso = 20;
            job.Mensaje = "Leyendo archivo Excel...";
            pasosProgreso.Add(new ProgresoPasoDto(job.Progreso, job.Mensaje, DateTime.UtcNow));
            await jobRepositorio.ActualizarAsync(job, cancellationToken);
            await serviceBusService.PublicarEventoProgresoAsync(
                job.Id, job.Estado.ToString(), job.Progreso, 0, 0, 0, job.Mensaje, pasosProgreso, cancellationToken);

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
            job.Progreso = 25;
            job.Mensaje = "Obteniendo zonas disponibles de la compañía...";
            pasosProgreso.Add(new ProgresoPasoDto(job.Progreso, job.Mensaje, DateTime.UtcNow));
            await jobRepositorio.ActualizarAsync(job, cancellationToken);
            await serviceBusService.PublicarEventoProgresoAsync(
                job.Id, job.Estado.ToString(), job.Progreso, filas.Count, 0, 0, job.Mensaje, pasosProgreso, cancellationToken);

            HashSet<string> tiposZonaDisponibles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> nombresZonaDisponibles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, int> nivelesPorTipoZona = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, int> nivelesPorNombreZona = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            try
            {
                using (var scopeZonas = _serviceProvider.CreateScope())
                {
                    var obtenerJerarquiaZonasCasoDeUso = scopeZonas.ServiceProvider.GetRequiredService<ObtenerJerarquiaZonasCasoDeUso>();
                    var jerarquiaZonas = await obtenerJerarquiaZonasCasoDeUso.EjecutarAsync(job.IdCompania, cancellationToken);

                    // Extraer todos los tipos, nombres y niveles de zona de la jerarquía (recursivamente)
                    void ExtraerZonas(JerarquiaZonaDto zona)
                    {
                        if (!string.IsNullOrWhiteSpace(zona.TipoZona))
                        {
                            var tipoNormalizado = zona.TipoZona.Trim();
                            tiposZonaDisponibles.Add(tipoNormalizado);
                            // Guardar el nivel asociado al tipo de zona
                            if (!nivelesPorTipoZona.ContainsKey(tipoNormalizado))
                            {
                                nivelesPorTipoZona[tipoNormalizado] = zona.Nivel;
                            }
                        }
                        if (!string.IsNullOrWhiteSpace(zona.NombreZona))
                        {
                            var nombreNormalizado = zona.NombreZona.Trim();
                            nombresZonaDisponibles.Add(nombreNormalizado);
                            // Guardar el nivel asociado al nombre de zona
                            if (!nivelesPorNombreZona.ContainsKey(nombreNormalizado))
                            {
                                nivelesPorNombreZona[nombreNormalizado] = zona.Nivel;
                            }
                        }

                        if (zona.Hijos != null)
                        {
                            foreach (var hijo in zona.Hijos)
                            {
                                ExtraerZonas(hijo);
                            }
                        }
                    }

                    foreach (var zona in jerarquiaZonas.Zonas)
                    {
                        ExtraerZonas(zona);
                    }

                    _logger.LogInformation("Zonas disponibles obtenidas. Tipos: {TiposCount}, Nombres: {NombresCount}, Niveles: {NivelesCount}",
                        tiposZonaDisponibles.Count, nombresZonaDisponibles.Count, nivelesPorTipoZona.Count);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No se pudieron obtener las zonas disponibles para validación. JobId: {JobId}. Continuando con validación básica del Excel.", job.Id);
                // Continuar sin validación de zonas si falla - se validará el Excel de todas formas
            }

            // Paso 5: Obtener lugares disponibles de la compañía para validación de zonificación (opcional)
            job.Progreso = 26;
            job.Mensaje = "Obteniendo lugares disponibles de la compañía...";
            pasosProgreso.Add(new ProgresoPasoDto(job.Progreso, job.Mensaje, DateTime.UtcNow));
            await jobRepositorio.ActualizarAsync(job, cancellationToken);
            await serviceBusService.PublicarEventoProgresoAsync(
                job.Id, job.Estado.ToString(), job.Progreso, filas.Count, 0, 0, job.Mensaje, pasosProgreso, cancellationToken);

            Dictionary<string, JerarquiaLugarDto> lugaresPorCodigo = new Dictionary<string, JerarquiaLugarDto>(StringComparer.OrdinalIgnoreCase);

            try
            {
                using (var scopeLugares = _serviceProvider.CreateScope())
                {
                    var obtenerJerarquiaLugaresCasoDeUso = scopeLugares.ServiceProvider.GetRequiredService<ObtenerJerarquiaLugaresCasoDeUso>();
                    var jerarquiaLugares = await obtenerJerarquiaLugaresCasoDeUso.EjecutarAsync(job.IdCompania, cancellationToken);

                    // Extraer todos los lugares y construir diccionario por código para validación
                    void ProcesarLugar(JerarquiaLugarDto lugar)
                    {
                        // Agregar a diccionario por código (case-insensitive)
                        if (!string.IsNullOrWhiteSpace(lugar.CodigoLugar))
                        {
                            var codigo = lugar.CodigoLugar.Trim();
                            if (!lugaresPorCodigo.ContainsKey(codigo))
                            {
                                lugaresPorCodigo[codigo] = lugar;
                            }
                        }

                        // Procesar hijos recursivamente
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

                    _logger.LogInformation("Lugares disponibles obtenidos. Total: {Count}", lugaresPorCodigo.Count);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No se pudieron obtener los lugares disponibles para validación. JobId: {JobId}", job.Id);
                // Continuar sin validación de zonificación si falla
            }

            // Paso 5.5: Obtener tipos de identificación válidos desde el catálogo para validación (opcional)
            HashSet<string> tiposIdentificacionValidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            try
            {
                using (var scopeCatalogos = _serviceProvider.CreateScope())
                {
                    var catalogosGrpcClient = scopeCatalogos.ServiceProvider.GetRequiredService<ICatalogosGrpcClient>();
                    var respuesta = await catalogosGrpcClient.ObtenerCatalogoPorCodigoAsync("TIPOS_IDENTIFICACION", null, cancellationToken);

                    if (respuesta.Exito && !string.IsNullOrEmpty(respuesta.DatosJson))
                    {
                        var catalogoCompleto = JsonSerializer.Deserialize<SaludSa.Compartido.Grpc.Contratos.CatalogoCompletoDto>(respuesta.DatosJson, new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });

                        if (catalogoCompleto?.Detalles != null)
                        {
                            foreach (var detalle in catalogoCompleto.Detalles.Where(d => d.Activo))
                            {
                                if (!string.IsNullOrWhiteSpace(detalle.Codigo))
                                {
                                    tiposIdentificacionValidos.Add(detalle.Codigo.Trim().ToUpperInvariant());
                                }
                            }
                        }

                        _logger.LogInformation("Tipos de identificación válidos obtenidos. Total: {Count}", tiposIdentificacionValidos.Count);
                    }
                    else
                    {
                        _logger.LogWarning("No se pudo obtener el catálogo TIPOS_IDENTIFICACION. Mensaje: {Mensaje}", respuesta.Mensaje);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No se pudieron obtener los tipos de identificación para validación. JobId: {JobId}", job.Id);
                // Continuar sin validación de tipos de identificación si falla
            }

            // Paso 6: Validar filas del Excel PRIMERO (antes de otras validaciones)
            job.Progreso = 30;
            job.Mensaje = $"Validando {filas.Count} filas...";
            pasosProgreso.Add(new ProgresoPasoDto(job.Progreso, job.Mensaje, DateTime.UtcNow));
            await jobRepositorio.ActualizarAsync(job, cancellationToken);
            await serviceBusService.PublicarEventoProgresoAsync(
                job.Id, job.Estado.ToString(), job.Progreso, job.TotalFilas, 0, 0, job.Mensaje, pasosProgreso, cancellationToken);

            var resultadosValidacion = excelService.ValidarFilas(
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
            if (filasConErroresExcel.Any())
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

                _logger.LogWarning("Validación del Excel fallida. JobId: {JobId}, Total filas: {Total}, Filas con errores: {Errores}",
                    job.Id, filas.Count, filasConErroresExcel.Count);

                // No lanzar excepción, solo retornar para detener el proceso
                return;
            }

            // Si no hay errores del Excel, continuar con las otras validaciones
            _logger.LogInformation("Validación del Excel exitosa. JobId: {JobId}, Total filas válidas: {Total}",
                job.Id, filas.Count);

            // Paso 3: Validar códigos de perfil contra el API de Perfiles (solo si no hay errores del Excel)
            job.Progreso = 32;
            job.Mensaje = "Validando códigos de perfil contra el API de Perfiles...";
            pasosProgreso.Add(new ProgresoPasoDto(job.Progreso, job.Mensaje, DateTime.UtcNow));
            await jobRepositorio.ActualizarAsync(job, cancellationToken);
            await serviceBusService.PublicarEventoProgresoAsync(
                job.Id, job.Estado.ToString(), job.Progreso, filas.Count, 0, 0, job.Mensaje, pasosProgreso, cancellationToken);

            using (var scopePerfil = _serviceProvider.CreateScope())
            {
                var perfilApiService = scopePerfil.ServiceProvider.GetRequiredService<PerfilApiService>();
                var erroresPerfil = await perfilApiService.ValidarCodigosPerfilAsync(filas, job.IdCompania, cancellationToken);

                // Si hay errores de perfil, detener el proceso y reportar
                if (erroresPerfil.Any())
                {
                    var erroresDto = erroresPerfil
                        .Select(e => new ErrorValidacionDto(e.Fila, "Perfil", e.Mensaje))
                        .ToList();

                    job.ErroresJson = JsonSerializer.Serialize(erroresDto);
                    job.FilasConErrores = erroresPerfil.Count;
                    job.TotalFilas = filas.Count;
                    job.FilasExitosas = 0;
                    job.Progreso = 35;
                    job.Estado = EstadoBulkLoadJob.Fallido;
                    job.FechaFinalizacion = DateTime.UtcNow;
                    job.Mensaje = $"Validación de perfiles fallida. Se encontraron {erroresPerfil.Count} código(s) de perfil inválido(s). El proceso se ha detenido.";

                    await jobRepositorio.ActualizarAsync(job, cancellationToken);
                    await serviceBusService.PublicarEventoFallidoAsync(
                        job.Id, job.Mensaje, erroresDto, cancellationToken);

                    _logger.LogWarning("Validación de perfiles fallida. JobId: {JobId}, Errores: {Errores}",
                        job.Id, string.Join("; ", erroresPerfil.Select(e => $"Fila {e.Fila}: {e.Mensaje}")));

                    // No lanzar excepción, solo retornar para detener el proceso
                    return;
                }
            }

            _logger.LogInformation("Validación de perfiles exitosa. JobId: {JobId}, Total filas: {Total}",
                job.Id, filas.Count);

            // Paso 6.5: Validar usuarios contra Entra ID si la compañía es INTERNA
            var compania = await companiaRepositorio.ObtenerPorIdAsync(job.IdCompania, cancellationToken);
            if (compania != null && compania.TipoCompania == TipoUsuario.Interno)
            {
                job.Progreso = 32;
                job.Mensaje = "Validando usuarios contra Entra ID...";
                pasosProgreso.Add(new ProgresoPasoDto(job.Progreso, job.Mensaje, DateTime.UtcNow));
                await jobRepositorio.ActualizarAsync(job, cancellationToken);
                await serviceBusService.PublicarEventoProgresoAsync(
                    job.Id, job.Estado.ToString(), job.Progreso, filas.Count, 0, 0, job.Mensaje, pasosProgreso, cancellationToken);

                _logger.LogInformation("Validando usuarios contra Entra ID para compañía INTERNA. JobId: {JobId}, Total filas: {Total}",
                    job.Id, filas.Count);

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
                _logger.LogInformation("Validación contra Entra ID completada. JobId: {JobId}", job.Id);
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
            if (filasConErrores.Any())
            {
                var erroresDto = filasConErrores
                    .SelectMany(r => r.Errores.Select(e => new ErrorValidacionDto(r.NumeroFila, "Validación", e)))
                    .ToList();
                job.ErroresJson = JsonSerializer.Serialize(erroresDto);

                job.Progreso = 40;
                job.Mensaje = $"Validación completada. Se encontraron {filasConErrores.Count} fila(s) con error(es) en validaciones adicionales. El proceso se ha detenido.";
                await jobRepositorio.ActualizarAsync(job, cancellationToken);
                await serviceBusService.PublicarEventoFallidoAsync(
                    job.Id, job.Mensaje, erroresDto, cancellationToken);

                _logger.LogWarning("Validación adicional fallida. JobId: {JobId}, Filas con errores: {Errores}",
                    job.Id, filasConErrores.Count);

                // No lanzar excepción, solo retornar para detener el proceso
                return;
            }

            // Paso 5: Procesar filas válidas
            if (filasValidadas.Any())
            {
                job.Progreso = 50;
                job.Mensaje = $"Procesando {filasValidadas.Count} filas válidas...";
                pasosProgreso.Add(new ProgresoPasoDto(job.Progreso, job.Mensaje, DateTime.UtcNow));
                await jobRepositorio.ActualizarAsync(job, cancellationToken);
                await serviceBusService.PublicarEventoProgresoAsync(
                    job.Id, job.Estado.ToString(), job.Progreso, job.TotalFilas, job.FilasExitosas, job.FilasConErrores, job.Mensaje, pasosProgreso, cancellationToken);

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
                                job.Id, job.Estado.ToString(), job.Progreso, job.TotalFilas, job.FilasExitosas, job.FilasConErrores,
                                mensajeProgreso, pasosProgreso, cancellationToken);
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
            else if (filasConErrores.Any())
            {
                // Si todas las filas tienen errores, actualizar progreso
                _logger.LogWarning("Todas las filas tienen errores. JobId: {JobId}, Total errores: {Errores}",
                    job.Id, filasConErrores.Count);
                job.Progreso = 45;
                job.Mensaje = $"Todas las filas tienen errores de validación. Total: {filasConErrores.Count} error(es)";
                pasosProgreso.Add(new ProgresoPasoDto(job.Progreso, job.Mensaje, DateTime.UtcNow));
                await jobRepositorio.ActualizarAsync(job, cancellationToken);
                await serviceBusService.PublicarEventoProgresoAsync(
                    job.Id, job.Estado.ToString(), job.Progreso, job.TotalFilas, job.FilasExitosas, job.FilasConErrores, job.Mensaje, pasosProgreso, cancellationToken);
            }

            // Paso 6: Completar job
            job.Progreso = 100;
            job.Estado = EstadoBulkLoadJob.Completado;
            job.FechaFinalizacion = DateTime.UtcNow;
            job.Mensaje = $"Proceso completado. Exitosas: {job.FilasExitosas}, Con errores: {job.FilasConErrores}";
            await jobRepositorio.ActualizarAsync(job, cancellationToken);
            await serviceBusService.PublicarEventoCompletadoAsync(
                job.Id, job.TotalFilas, job.FilasExitosas, job.FilasConErrores, cancellationToken);

            _logger.LogInformation("Job completado: {JobId}, Exitosas: {Exitosas}, Errores: {Errores}",
                job.Id, job.FilasExitosas, job.FilasConErrores);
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

