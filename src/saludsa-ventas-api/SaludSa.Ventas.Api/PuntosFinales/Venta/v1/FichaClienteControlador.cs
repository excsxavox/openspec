using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para consultar información de la ficha del cliente
/// </summary>
[ApiController]
[Route("api/ventas/v1/ficha-cliente/")]
[Produces("application/json")]
public class FichaClienteControlador : ControllerBase
{
    private static readonly Guid GuidDefaultDesarrollo = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private readonly ILoggerPort _loggerEventGrid;
    private readonly ConsultarActividadRecienteCasoDeUso _consultarActividadRecienteCasoDeUso;
    private readonly ConsultarDatosClientePorSponsorCasoDeUso _consultarDatosClientePorSponsorCasoDeUso;
    private readonly ConsultarProductosClienteCasoDeUso _consultarProductosClienteCasoDeUso;
    private readonly ConsultarInfoClienteCasoDeUso _consultarInfoClienteCasoDeUso;
    private readonly ConsultarClientesListadoCasoDeUso _consultarClientesListadoCasoDeUso;

    public FichaClienteControlador(
        ILoggerPort loggerEventGrid,
        ConsultarActividadRecienteCasoDeUso consultarActividadRecienteCasoDeUso,
        ConsultarDatosClientePorSponsorCasoDeUso consultarDatosClientePorSponsorCasoDeUso,
        ConsultarProductosClienteCasoDeUso consultarProductosClienteCasoDeUso,
        ConsultarInfoClienteCasoDeUso consultarInfoClienteCasoDeUso,
        ConsultarClientesListadoCasoDeUso consultarClientesListadoCasoDeUso)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _consultarActividadRecienteCasoDeUso = consultarActividadRecienteCasoDeUso ?? throw new ArgumentNullException(nameof(consultarActividadRecienteCasoDeUso));
        _consultarDatosClientePorSponsorCasoDeUso = consultarDatosClientePorSponsorCasoDeUso ?? throw new ArgumentNullException(nameof(consultarDatosClientePorSponsorCasoDeUso));
        _consultarProductosClienteCasoDeUso = consultarProductosClienteCasoDeUso ?? throw new ArgumentNullException(nameof(consultarProductosClienteCasoDeUso));
        _consultarInfoClienteCasoDeUso = consultarInfoClienteCasoDeUso ?? throw new ArgumentNullException(nameof(consultarInfoClienteCasoDeUso));
        _consultarClientesListadoCasoDeUso = consultarClientesListadoCasoDeUso ?? throw new ArgumentNullException(nameof(consultarClientesListadoCasoDeUso));
    }

    /// <summary>
    /// Obtiene la actividad reciente de un cliente
    /// </summary>
    /// <param name="idCliente">ID del cliente (requerido)</param>
    /// <param name="limite">Cantidad máxima de registros a retornar (default: 10)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de actividades recientes</returns>
    [HttpGet("actividad-reciente")]
    [ProducesResponseType(typeof(RespuestaApi<ConsultarActividadRecienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerActividadReciente(
        [FromQuery] Guid idCliente,
        [FromQuery] int limite = 10,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de actividad reciente", new Dictionary<string, string>
            {
                { "Accion", "ObtenerActividadReciente" },
                { "IdCliente", idCliente.ToString() },
                { "Limite", limite.ToString() }
            });

            // Validar que el ID del cliente esté presente
            if (idCliente == Guid.Empty)
            {
                return this.BadRequest("El idCliente es requerido");
            }

            // Validar límite
            if (limite <= 0 || limite > 100)
            {
                return this.BadRequest("El límite debe estar entre 1 y 100");
            }

            // ============================================
            // CÓDIGO NUEVO: Usa caso de uso normal
            // ============================================
            var request = new ConsultarActividadRecienteRequest
            {
                IdCliente = idCliente,
                Limite = limite
            };

            var respuesta = await _consultarActividadRecienteCasoDeUso.EjecutarAsync(request, cancellationToken);

            // ============================================
            // CÓDIGO ANTERIOR (COMENTADO): Datos hardcoded de prueba
            // ============================================
            // GUIDs de prueba para los IDs de clientes
            // var guid1 = Guid.Parse("11111111-1111-1111-1111-111111111111");
            // var guid2 = Guid.Parse("22222222-2222-2222-2222-222222222222");
            // var guid3 = Guid.Parse("33333333-3333-3333-3333-333333333333");
            // var guid4 = Guid.Parse("44444444-4444-4444-4444-444444444444");
            // var guid5 = Guid.Parse("55555555-5555-5555-5555-555555555555");
            // var guid6 = Guid.Parse("66666666-6666-6666-6666-666666666666");
            // var guid7 = Guid.Parse("77777777-7777-7777-7777-777777777777");

            // Actividades agrupadas por ID de cliente
            // var actividadesPorCliente = new Dictionary<Guid, List<ActividadRecienteDto>>
            // {
            //     [guid1] = new List<ActividadRecienteDto>
            //     {
            //         new ActividadRecienteDto
            //         {
            //             Fecha = "Enero 15, 2026",
            //             Hora = "10:30 AM",
            //             Titulo = "Pago mensual - Plan Oro Plus",
            //             Sponsor = "Banco Internacional",
            //             Estado = "Completado"
            //         },
            //         // ... más actividades hardcoded
            //     },
            //     // ... más clientes con actividades hardcoded
            // };

            // Obtener actividades del cliente solicitado
            // if (!actividadesPorCliente.TryGetValue(idCliente, out var actividades))
            // {
            //     actividades = new List<ActividadRecienteDto>();
            // }

            // Aplicar límite y ordenar por fecha más reciente
            // var actividadesFiltradas = actividades
            //     .OrderByDescending(a => a.Fecha)
            //     .ThenByDescending(a => a.Hora)
            //     .Take(limite)
            //     .ToList();

            // var respuesta = new ConsultarActividadRecienteResponse
            // {
            //     Actividades = actividadesFiltradas
            // };

            return this.Ok(respuesta, "Actividad reciente obtenida exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener actividad reciente",
                ex,
                new Dictionary<string, string>
                {
                    { "IdCliente", idCliente.ToString() },
                    { "Mensaje", ex.Message }
                });

            return this.ErrorDesdeExcepcion(ex, "Error al obtener actividad reciente");
        }
    }

    /// <summary>
    /// Obtiene datos de clientes agrupados por sponsor
    /// </summary>
    /// <param name="numeroIdentificacion">Número de identificación del cliente (opcional)</param>
    /// <param name="idSponsor">ID del sponsor para filtrar (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de clientes agrupados por sponsor</returns>
    [HttpGet("datos-por-sponsor")]
    [ProducesResponseType(typeof(RespuestaApi<ConsultarDatosClientePorSponsorResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerDatosClientePorSponsor(
        [FromQuery] string? numeroIdentificacion = null,
        [FromQuery] Guid? idSponsor = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de datos de cliente por sponsor", new Dictionary<string, string>
            {
                { "Accion", "ObtenerDatosClientePorSponsor" },
                { "NumeroIdentificacion", numeroIdentificacion ?? "null" },
                { "IdSponsor", idSponsor?.ToString() ?? "null" }
            });

            // Si no se proporciona ningún filtro, intentar obtener el ID del sponsor del token JWT
            if (string.IsNullOrWhiteSpace(numeroIdentificacion) && !idSponsor.HasValue)
            {
                try
                {
                    var idCompaniaGuid = User.ObtenerIdCompania();
                    if (idCompaniaGuid.HasValue)
                    {
                        idSponsor = idCompaniaGuid.Value;
                    }
                }
                catch
                {
                    // Para desarrollo sin JWT, usar un GUID por defecto
                    idSponsor = GuidDefaultDesarrollo;
                }
            }

            // ============================================
            // CÓDIGO NUEVO: Usa caso de uso normal
            // ============================================
            var request = new ConsultarDatosClientePorSponsorRequest
            {
                NumeroIdentificacion = numeroIdentificacion,
                IdSponsor = idSponsor
            };

            var respuesta = await _consultarDatosClientePorSponsorCasoDeUso.EjecutarAsync(request, cancellationToken);

            // ============================================
            // CÓDIGO ANTERIOR (COMENTADO): Datos hardcoded de prueba
            // ============================================
            // var respuesta = new ConsultarDatosClientePorSponsorResponse
            // {
            //     ClientesPorSponsor = new List<ClientePorSponsorDto>
            //     {
            //         new ClientePorSponsorDto
            //         {
            //             Id = Guid.NewGuid().ToString(),
            //             Nombre = "Empresa ABC S.A.",
            //             Identificacion = "1234567890",
            //             Ubicacion = "Guayaquil, Guayas - Ecuador",
            //             Email = "cliente@ejemplo.com",
            //             Contactos = new List<ContactoClienteDto>
            //             {
            //                 new ContactoClienteDto
            //                 {
            //                     Tipo = "Titular",
            //                     TipoTelefono = "Celular",
            //                     Numero = "0991234567"
            //                 },
            //                 new ContactoClienteDto
            //                 {
            //                     Tipo = "Titular",
            //                     TipoTelefono = "Fijo",
            //                     Numero = "042345678"
            //                 }
            //             }
            //         },
            //         new ClientePorSponsorDto
            //         {
            //             Id = Guid.NewGuid().ToString(),
            //             Nombre = "Empresa XYZ Ltda.",
            //             Identificacion = "0987654321",
            //             Ubicacion = "Quito, Pichincha - Ecuador",
            //             Email = "cliente2@ejemplo.com",
            //             Contactos = new List<ContactoClienteDto>
            //             {
            //                 new ContactoClienteDto
            //                 {
            //                     Tipo = "Titular",
            //                     TipoTelefono = "Celular",
            //                     Numero = "0987654321"
            //                 }
            //             }
            //         }
            //     }
            // };

            return this.Ok(respuesta, "Datos del cliente por sponsor obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener datos de cliente por sponsor",
                ex,
                new Dictionary<string, string>
                {
                    { "NumeroIdentificacion", numeroIdentificacion ?? "null" },
                    { "IdSponsor", idSponsor?.ToString() ?? "null" },
                    { "Mensaje", ex.Message }
                });

            return this.ErrorDesdeExcepcion(ex, "Error al obtener datos de cliente por sponsor");
        }
    }

    /// <summary>
    /// Obtiene los productos (planes/pólizas) de un cliente
    /// </summary>
    /// <param name="numeroIdentificacion">Número de identificación del cliente (opcional)</param>
    /// <param name="idCliente">ID del cliente (opcional, alternativa a numeroIdentificacion)</param>
    /// <param name="soloActivos">Solo productos activos (default: false)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de productos del cliente</returns>
    [HttpGet("productos")]
    [ProducesResponseType(typeof(RespuestaApi<ConsultarProductosClienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerProductosCliente(
        [FromQuery] string? numeroIdentificacion = null,
        [FromQuery] Guid? idCliente = null,
        [FromQuery] bool soloActivos = false,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de productos del cliente", new Dictionary<string, string>
            {
                { "Accion", "ObtenerProductosCliente" },
                { "NumeroIdentificacion", numeroIdentificacion ?? "null" },
                { "IdCliente", idCliente?.ToString() ?? "null" },
                { "SoloActivos", soloActivos.ToString() }
            });

            // Validar que al menos uno de los parámetros esté presente
            if (string.IsNullOrWhiteSpace(numeroIdentificacion) && !idCliente.HasValue)
            {
                return this.BadRequest("Debe proporcionar numeroIdentificacion o idCliente");
            }

            // ============================================
            // CÓDIGO NUEVO: Usa caso de uso con cache automático
            // ============================================
            // Crear request para consultar productos (con cache automático)
            var request = new ConsultarProductosClienteRequest
            {
                NumeroIdentificacion = numeroIdentificacion,
                IdCliente = idCliente,
                SoloActivos = soloActivos
            };

            // Ejecutar consulta con cache (el cache se maneja automáticamente en el caso de uso)
            // El cache evita saturación de consultas a BD y servicios externos
            var respuesta = await _consultarProductosClienteCasoDeUso.EjecutarAsync(request, cancellationToken);

            // ============================================
            // CÓDIGO ANTERIOR (COMENTADO): Datos hardcoded de prueba
            // ============================================
            // var respuesta = new ConsultarProductosClienteResponse
            // {
            //     Productos = new List<ProductoClienteDto>
            //     {
            //         new ProductoClienteDto
            //         {
            //             Id = Guid.NewGuid().ToString(),
            //             Nombre = "Plan Oro Plus",
            //             IdPoliza = "POL-2026-001",
            //             Certificado = "CERT-2026-001",
            //             Tarifa = "$150.00",
            //             FechaCoberturaHasta = "31-12-2026",
            //             Activo = true,
            //             Rol = "Titular",
            //             Dependientes = new List<DependienteDto> { ... }
            //         },
            //         // ... más productos de prueba
            //     },
            //     TotalRegistros = 3
            // };

            return this.Ok(respuesta, "Productos del cliente obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener productos del cliente",
                ex,
                new Dictionary<string, string>
                {
                    { "NumeroIdentificacion", numeroIdentificacion ?? "null" },
                    { "IdCliente", idCliente?.ToString() ?? "null" },
                    { "Mensaje", ex.Message }
                });

            return this.ErrorDesdeExcepcion(ex, "Error al obtener productos del cliente");
        }
    }

    /// <summary>
    /// Obtiene información completa del cliente incluyendo datos generales, contactos, direcciones y datos por sponsor
    /// </summary>
    /// <param name="numeroIdentificacion">Número de identificación del cliente (opcional)</param>
    /// <param name="idCliente">ID del cliente (opcional, alternativa a numeroIdentificacion)</param>
    /// <param name="incluirOpcionesSelects">Incluir opciones de selects (catálogos) en la respuesta (default: true)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Información completa del cliente</returns>
    [HttpGet("info")]
    [ProducesResponseType(typeof(RespuestaApi<ConsultarInfoClienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerInfoCliente(
        [FromQuery] string? numeroIdentificacion = null,
        [FromQuery] Guid? idCliente = null,
        [FromQuery] bool incluirOpcionesSelects = true,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de información completa del cliente", new Dictionary<string, string>
            {
                { "Accion", "ObtenerInfoCliente" },
                { "NumeroIdentificacion", numeroIdentificacion ?? "null" },
                { "IdCliente", idCliente?.ToString() ?? "null" },
                { "IncluirOpcionesSelects", incluirOpcionesSelects.ToString() }
            });

            // Validar que al menos uno de los parámetros esté presente
            if (string.IsNullOrWhiteSpace(numeroIdentificacion) && !idCliente.HasValue)
            {
                return this.BadRequest("Debe proporcionar numeroIdentificacion o idCliente");
            }

            // ============================================
            // CÓDIGO NUEVO: Usa caso de uso normal
            // ============================================
            var request = new ConsultarInfoClienteRequest
            {
                NumeroIdentificacion = numeroIdentificacion,
                IdCliente = idCliente,
                IncluirOpcionesSelects = incluirOpcionesSelects
            };

            // Obtener información básica del cliente
            var respuesta = await _consultarInfoClienteCasoDeUso.EjecutarAsync(request, cancellationToken);

            // Construir Sponsors desde los productos del cliente
            var sponsors = await ConstruirSponsorsDesdeProductosAsync(numeroIdentificacion, idCliente, cancellationToken);

            // Combinar respuesta con sponsors
            respuesta = respuesta with
            {
                Sponsors = sponsors
            };

            // ============================================
            // CÓDIGO ANTERIOR (COMENTADO): Datos hardcoded de prueba
            // ============================================
            /*
            var respuesta = new ConsultarInfoClienteResponse
            {
                DatosGenerales = new DatosGeneralesDto
                {
                    Nombres = "Juan Carlos",
                    Apellidos = "Pérez González",
                    Provincia = "Guayas",
                    Ciudad = "Guayaquil",
                    Parroquia = "Centro",
                    Genero = "Masculino",
                    FechaNacimiento = "15-05-1985",
                    EstadoCivil = "Casado",
                    Identificacion = "1234567890",
                    FechaFallecimiento = string.Empty,
                    PaisOrigen = "Ecuador",
                    NumeroHijos = "2"
                },
                DatosContacto = new DatosContactoDto
                {
                    Contactos = new List<ContactoInfoDto>
                    {
                        new ContactoInfoDto
                        {
                            Id = Guid.NewGuid().ToString(),
                            TipoContacto = "Titular",
                            TipoTelefono = "Celular",
                            Numero = "0991234567"
                        },
                        new ContactoInfoDto
                        {
                            Id = Guid.NewGuid().ToString(),
                            TipoContacto = "Titular",
                            TipoTelefono = "Fijo",
                            Numero = "042345678"
                        },
                        new ContactoInfoDto
                        {
                            Id = Guid.NewGuid().ToString(),
                            TipoContacto = "Cónyuge",
                            TipoTelefono = "Celular",
                            Numero = "0987654321"
                        }
                    }
                },
                DireccionDomicilio = new DireccionDto
                {
                    CallePrincipal = "Av. 9 de Octubre",
                    CalleSecundaria = "Av. Olmedo",
                    NumeroCasa = "123",
                    Sector = "Centro",
                    Referencia = "Frente al parque"
                },
                DireccionLaboral = new DireccionDto
                {
                    CallePrincipal = "Av. Francisco de Orellana",
                    CalleSecundaria = "Av. Las Monjas",
                    NumeroCasa = "456",
                    Sector = "Samborondón",
                    Referencia = "Edificio corporativo, piso 5"
                },
                DatosPorSponsor = new List<ClientePorSponsorDto>
                {
                    new ClientePorSponsorDto
                    {
                        Id = Guid.NewGuid().ToString(),
                        Nombre = "Empresa ABC S.A.",
                        Identificacion = "1234567890",
                        Ubicacion = "Guayaquil, Guayas - Ecuador",
                        Email = "cliente@ejemplo.com",
                        Contactos = new List<ContactoClienteDto>
                        {
                            new ContactoClienteDto
                            {
                                Tipo = "Titular",
                                TipoTelefono = "Celular",
                                Numero = "0991234567"
                            }
                        }
                    }
                },
                Sponsors = new List<SponsorConPlanesDto>
                {
                    new SponsorConPlanesDto
                    {
                        Nombre = "Banco Internacional",
                        Resumen = new ResumenSponsorDto
                        {
                            Titulares = 2,
                            Contratantes = 0,
                            Total = 2
                        },
                        Planes = new List<PlanSponsorDto>
                        {
                            new PlanSponsorDto
                            {
                                NombrePlan = "Plan Oro Plus",
                                CodigoPoliza = "POL-2025-001",
                                Estado = "Activo",
                                Rol = "Titular",
                                Venta = new VentaPlanDto
                                {
                                    FechaVenta = "2025-10-11",
                                    Certificado = "CERT-2024-001"
                                },
                                Cobertura = new CoberturaPlanDto
                                {
                                    Desde = "2025-10-11",
                                    Hasta = "2025-10-11"
                                },
                                Costos = new CostosPlanDto
                                {
                                    Tarifa = 20.00m,
                                    Moneda = "USD"
                                },
                                DependientesAsociados = 3
                            },
                            new PlanSponsorDto
                            {
                                NombrePlan = "Empresarial Comercial",
                                CodigoPoliza = "POL-2024-ECU-089",
                                Estado = "Activo",
                                Rol = "Titular",
                                Venta = new VentaPlanDto
                                {
                                    FechaVenta = "2025-10-11",
                                    Certificado = "CERT-2024-001"
                                },
                                Cobertura = new CoberturaPlanDto
                                {
                                    Desde = "2025-10-11",
                                    Hasta = "2025-10-11"
                                },
                                Costos = new CostosPlanDto
                                {
                                    Tarifa = 20.00m,
                                    Moneda = "USD"
                                }
                            }
                        }
                    },
                    new SponsorConPlanesDto
                    {
                        Nombre = "Hunter",
                        Resumen = new ResumenSponsorDto
                        {
                            Titulares = 2,
                            Contratantes = 1,
                            Total = 3
                        },
                        Planes = new List<PlanSponsorDto>
                        {
                            new PlanSponsorDto
                            {
                                NombrePlan = "Plan Oro Plus",
                                CodigoPoliza = "POL-2025-001",
                                Estado = "Activo",
                                Rol = "Contratante",
                                Venta = new VentaPlanDto
                                {
                                    FechaVenta = "2025-10-11",
                                    Certificado = "CERT-2024-001"
                                },
                                Cobertura = new CoberturaPlanDto
                                {
                                    Desde = "2025-10-11",
                                    Hasta = "2025-10-11"
                                },
                                Costos = new CostosPlanDto
                                {
                                    Tarifa = 20.00m,
                                    Moneda = "USD"
                                }
                            }
                        }
                    }
                },
                OpcionesSelects = incluirOpcionesSelects ? new OpcionesSelectsDto
                {
                    Provincias = new List<OpcionSelectDto>
                    {
                        new OpcionSelectDto { Value = "GUAY", Label = "Guayas" },
                        new OpcionSelectDto { Value = "PICH", Label = "Pichincha" },
                        new OpcionSelectDto { Value = "AZUA", Label = "Azuay" }
                    },
                    Ciudades = new List<OpcionSelectDto>
                    {
                        new OpcionSelectDto { Value = "GYE", Label = "Guayaquil" },
                        new OpcionSelectDto { Value = "UIO", Label = "Quito" },
                        new OpcionSelectDto { Value = "CUE", Label = "Cuenca" }
                    },
                    Parroquias = new List<OpcionSelectDto>
                    {
                        new OpcionSelectDto { Value = "CENT", Label = "Centro" },
                        new OpcionSelectDto { Value = "NORT", Label = "Norte" },
                        new OpcionSelectDto { Value = "SUR", Label = "Sur" }
                    },
                    Generos = new List<OpcionSelectDto>
                    {
                        new OpcionSelectDto { Value = "M", Label = "Masculino" },
                        new OpcionSelectDto { Value = "F", Label = "Femenino" }
                    },
                    EstadosCiviles = new List<OpcionSelectDto>
                    {
                        new OpcionSelectDto { Value = "SOL", Label = "Soltero" },
                        new OpcionSelectDto { Value = "CAS", Label = "Casado" },
                        new OpcionSelectDto { Value = "DIV", Label = "Divorciado" }
                    },
                    Paises = new List<OpcionSelectDto>
                    {
                        new OpcionSelectDto { Value = "ECU", Label = "Ecuador" },
                        new OpcionSelectDto { Value = "COL", Label = "Colombia" },
                        new OpcionSelectDto { Value = "PER", Label = "Perú" }
                    },
                    TiposContacto = new List<OpcionSelectDto>
                    {
                        new OpcionSelectDto { Value = "TIT", Label = "Titular" },
                        new OpcionSelectDto { Value = "CON", Label = "Cónyuge" },
                        new OpcionSelectDto { Value = "OTR", Label = "Otro" }
                    },
                    TiposTelefono = new List<OpcionSelectDto>
                    {
                        new OpcionSelectDto { Value = "CEL", Label = "Celular" },
                        new OpcionSelectDto { Value = "FIJ", Label = "Fijo" }
                    }
                } : null
            };
            */

            return this.Ok(respuesta, "Información del cliente obtenida exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener información del cliente",
                ex,
                new Dictionary<string, string>
                {
                    { "NumeroIdentificacion", numeroIdentificacion ?? "null" },
                    { "IdCliente", idCliente?.ToString() ?? "null" },
                    { "Mensaje", ex.Message }
                });

            return this.ErrorDesdeExcepcion(ex, "Error al obtener información del cliente");
        }
    }

    /// <summary>
    /// Construye la lista de sponsors con planes desde los productos del cliente
    /// </summary>
    private async Task<List<SponsorConPlanesDto>> ConstruirSponsorsDesdeProductosAsync(
        string? numeroIdentificacion,
        Guid? idCliente,
        CancellationToken cancellationToken)
    {
        try
        {
            // Obtener productos del cliente
            var productosRequest = new ConsultarProductosClienteRequest
            {
                NumeroIdentificacion = numeroIdentificacion,
                IdCliente = idCliente,
                SoloActivos = false // Obtener todos los productos para construir sponsors completos
            };

            var productosResponse = await _consultarProductosClienteCasoDeUso.EjecutarAsync(productosRequest, cancellationToken);

            // Obtener datos por sponsor para obtener los nombres de los sponsors
            var datosPorSponsorRequest = new ConsultarDatosClientePorSponsorRequest
            {
                NumeroIdentificacion = numeroIdentificacion,
                IdSponsor = null
            };

            var datosPorSponsorResponse = await _consultarDatosClientePorSponsorCasoDeUso.EjecutarAsync(datosPorSponsorRequest, cancellationToken);

            // Construir diccionario de sponsors por ID
            var sponsorsDict = datosPorSponsorResponse.ClientesPorSponsor
                .GroupBy(s => s.Id)
                .ToDictionary(
                    g => g.Key,
                    g => new SponsorConPlanesDto
                    {
                        Nombre = g.First().Nombre,
                        Resumen = new ResumenSponsorDto
                        {
                            Titulares = 0,
                            Contratantes = 0,
                            Total = 0
                        },
                        Planes = new List<PlanSponsorDto>()
                    }
                );

            // Agrupar productos por sponsor (usando el nombre del sponsor como clave temporal)
            // Nota: Como ProductoClienteDto no tiene información directa del sponsor,
            // agrupamos todos los productos bajo un sponsor único o distribuimos según lógica de negocio
            // Por ahora, agrupamos todos los productos bajo el primer sponsor encontrado
            if (sponsorsDict.Count > 0 && productosResponse.Productos.Count > 0)
            {
                var primerSponsor = sponsorsDict.Values.First();
                
                var planes = productosResponse.Productos.Select(p => new PlanSponsorDto
                {
                    NombrePlan = p.Nombre,
                    CodigoPoliza = p.IdPoliza,
                    Estado = p.Activo ? "Activo" : "Inactivo",
                    Rol = p.Rol,
                    Venta = new VentaPlanDto
                    {
                        FechaVenta = string.Empty, // No disponible en ProductoClienteDto
                        Certificado = p.Certificado
                    },
                    Cobertura = new CoberturaPlanDto
                    {
                        Desde = string.Empty, // No disponible en ProductoClienteDto
                        Hasta = p.FechaCoberturaHasta
                    },
                    Costos = new CostosPlanDto
                    {
                        Tarifa = ExtraerTarifaDecimal(p.Tarifa),
                        Moneda = "USD" // Asumir USD por defecto
                    },
                    DependientesAsociados = p.Dependientes.Count
                }).ToList();

                // Contar roles
                var titulares = productosResponse.Productos.Count(p => p.Rol.Equals("Titular", StringComparison.OrdinalIgnoreCase));
                var contratantes = productosResponse.Productos.Count(p => p.Rol.Equals("Contratante", StringComparison.OrdinalIgnoreCase));

                primerSponsor = primerSponsor with
                {
                    Resumen = new ResumenSponsorDto
                    {
                        Titulares = titulares,
                        Contratantes = contratantes,
                        Total = productosResponse.Productos.Count
                    },
                    Planes = planes
                };

                sponsorsDict[sponsorsDict.Keys.First()] = primerSponsor;
            }

            return sponsorsDict.Values.ToList();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al construir sponsors desde productos",
                new Dictionary<string, string>
                {
                    { "NumeroIdentificacion", numeroIdentificacion ?? "null" },
                    { "IdCliente", idCliente?.ToString() ?? "null" },
                    { "Mensaje", ex.Message }
                });
            // Retornar lista vacía en caso de error
            return new List<SponsorConPlanesDto>();
        }
    }

    /// <summary>
    /// Extrae el valor decimal de una tarifa formateada (ej: "$20.00" -> 20.00)
    /// </summary>
    private static decimal ExtraerTarifaDecimal(string tarifa)
    {
        if (string.IsNullOrWhiteSpace(tarifa))
            return 0m;

        // Remover símbolos de moneda y espacios
        var numeroLimpio = tarifa
            .Replace("$", "")
            .Replace("USD", "")
            .Replace(" ", "")
            .Trim();

        if (decimal.TryParse(numeroLimpio, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var resultado))
            return resultado;

        return 0m;
    }

    /// <summary>
    /// Obtiene la lista de clientes con información resumida
    /// </summary>
    /// <param name="pagina">Número de página (opcional, inicia en 1)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional)</param>
    /// <param name="idSponsor">ID del sponsor para filtrar (opcional)</param>
    /// <param name="busqueda">Texto de búsqueda (opcional, busca en nombre, identificación, ubicación)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista paginada de clientes</returns>
    [HttpGet("clientes")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ClienteListadoDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerClientes(
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        [FromQuery] Guid? idSponsor = null,
        [FromQuery] string? busqueda = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de clientes", new Dictionary<string, string>
            {
                { "Accion", "ObtenerClientes" },
                { "Pagina", pagina?.ToString() ?? "null" },
                { "TamanoPagina", tamanoPagina?.ToString() ?? "null" },
                { "IdSponsor", idSponsor?.ToString() ?? "null" },
                { "Busqueda", busqueda ?? "null" }
            });

            // ============================================
            // CÓDIGO NUEVO: Usa caso de uso normal
            // ============================================
            var request = new ConsultarClientesListadoRequest
            {
                Pagina = pagina,
                TamanoPagina = tamanoPagina,
                IdSponsor = idSponsor,
                Busqueda = busqueda
            };

            var respuesta = await _consultarClientesListadoCasoDeUso.EjecutarAsync(request, cancellationToken);

            // Retornar usando el helper de paginación
            var paginaActual = respuesta.Pagina ?? 1;
            var registrosPorPagina = respuesta.TamanoPagina ?? respuesta.Clientes.Count;

            return this.OkPaginado(
                respuesta.Clientes,
                respuesta.TotalRegistros,
                paginaActual,
                registrosPorPagina,
                "Clientes obtenidos exitosamente"
            );

            // ============================================
            // CÓDIGO ANTERIOR (COMENTADO): Datos hardcoded de prueba
            // ============================================
            /*
            // GUIDs de prueba para los IDs
            var guid1 = Guid.Parse("11111111-1111-1111-1111-111111111111");
            var guid2 = Guid.Parse("22222222-2222-2222-2222-222222222222");
            var guid3 = Guid.Parse("33333333-3333-3333-3333-333333333333");
            var guid4 = Guid.Parse("44444444-4444-4444-4444-444444444444");
            var guid5 = Guid.Parse("55555555-5555-5555-5555-555555555555");
            var guid6 = Guid.Parse("66666666-6666-6666-6666-666666666666");
            var guid7 = Guid.Parse("77777777-7777-7777-7777-777777777777");

            // GUIDs para sponsors
            var guidBancoInternacional = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
            var guidProdubanco = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
            var guidBancoPichincha = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
            var guidHunter = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
            var guidGEA = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");

            // Datos de prueba basados en el mock proporcionado
            var clientes = new List<ClienteListadoDto>
            {
                new ClienteListadoDto(
                    guid1.ToString(),
                    "María Fernanda González",
                    "1798765432",
                    "CI",
                    "Guayaquil",
                    "Titular",
                    "MFG",
                    guidBancoInternacional.ToString(),
                    "Banco Internacional",
                    true
                ),
                new ClienteListadoDto(
                    guid2.ToString(),
                    "ACME S.A.",
                    "0993370116001",
                    "RUC",
                    "Quito",
                    "Titular",
                    "AC",
                    guidProdubanco.ToString(),
                    "Produbanco",
                    true
                ),
                new ClienteListadoDto(
                    guid3.ToString(),
                    "Roberto Martínez",
                    "1712345678",
                    "CI",
                    "Cuenca",
                    "Titular",
                    "RM",
                    guidBancoPichincha.ToString(),
                    "Banco Pichincha",
                    true
                ),
                new ClienteListadoDto(
                    guid4.ToString(),
                    "Julio César González",
                    "1754321098",
                    "CI",
                    "Quito",
                    "Titular",
                    "JCG",
                    guidHunter.ToString(),
                    "Hunter",
                    true
                ),
                new ClienteListadoDto(
                    guid5.ToString(),
                    "Carlos González",
                    "1711111111",
                    "CI",
                    "Guayaquil",
                    "Contratante",
                    "CG",
                    guidGEA.ToString(),
                    "GEA",
                    true
                ),
                new ClienteListadoDto(
                    guid6.ToString(),
                    "Ana Lucía Pérez",
                    "1723456789",
                    "CI",
                    "Quito",
                    "Titular",
                    "ALP",
                    guidBancoInternacional.ToString(),
                    "Banco Internacional",
                    true
                ),
                new ClienteListadoDto(
                    guid7.ToString(),
                    "Tech Solutions Cía. Ltda.",
                    "0991234567001",
                    "RUC",
                    "Guayaquil",
                    "Contratante",
                    "TS",
                    guidProdubanco.ToString(),
                    "Produbanco",
                    true
                )
            };

            var totalRegistros = clientes.Count;
            var paginaActual = 1;
            var registrosPorPagina = 50;

            // Retornar usando el helper de paginación
            return this.OkPaginado(
                clientes,
                totalRegistros,
                paginaActual,
                registrosPorPagina,
                "Clientes obtenidos exitosamente"
            );
            */
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener clientes",
                ex,
                new Dictionary<string, string>
                {
                    { "Pagina", pagina?.ToString() ?? "null" },
                    { "TamanoPagina", tamanoPagina?.ToString() ?? "null" },
                    { "IdSponsor", idSponsor?.ToString() ?? "null" },
                    { "Busqueda", busqueda ?? "null" },
                    { "Mensaje", ex.Message }
                });

            return this.ErrorDesdeExcepcion(ex, "Error al obtener clientes");
        }
    }
}
