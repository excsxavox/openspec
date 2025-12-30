using SaludSa.Ventas.Core.Contratos.NuevaVenta;
using SaludSa.Ventas.Core.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de configuración para nueva venta
/// </summary>
public class ConfiguracionNuevaVentaServicio : IConfiguracionNuevaVentaServicio
{
    private readonly ILogger<ConfiguracionNuevaVentaServicio> _logger;

    public ConfiguracionNuevaVentaServicio(ILogger<ConfiguracionNuevaVentaServicio> logger)
    {
        _logger = logger;
    }

    public Task<ConsultarClienteConfigRespuesta> ObtenerConfigConsultarClienteAsync()
    {
        _logger.LogInformation("Obteniendo configuración de consultar cliente");

        var respuesta = new ConsultarClienteConfigRespuesta
        {
            Campos = new List<CampoFormulario>
            {
                new()
                {
                    Nombre = "numeroIdentificacion",
                    Etiqueta = "Número de Identificación",
                    Tipo = "text",
                    Requerido = true,
                    Placeholder = "Ingrese el número de identificación"
                },
                new()
                {
                    Nombre = "tipoIdentificacion",
                    Etiqueta = "Tipo de Identificación",
                    Tipo = "select",
                    Requerido = true,
                    Opciones = new List<OpcionSelect>
                    {
                        new() { Valor = "C", Etiqueta = "Cédula" },
                        new() { Valor = "P", Etiqueta = "Pasaporte" },
                        new() { Valor = "R", Etiqueta = "RUC" }
                    }
                }
            },
            Validaciones = new Dictionary<string, string>
            {
                { "numeroIdentificacion", "required|min:10|max:13" },
                { "tipoIdentificacion", "required" }
            }
        };

        return Task.FromResult(respuesta);
    }

    public Task<AgenciaCardConfigRespuesta> ObtenerConfigAgenciaCardAsync()
    {
        _logger.LogInformation("Obteniendo configuración del card de agencia");

        var respuesta = new AgenciaCardConfigRespuesta
        {
            Titulo = "Información de la Agencia",
            Campos = new List<CampoCard>
            {
                new() { Nombre = "nombre", Etiqueta = "Nombre", Tipo = "text" },
                new() { Nombre = "direccion", Etiqueta = "Dirección", Tipo = "text" },
                new() { Nombre = "telefono", Etiqueta = "Teléfono", Tipo = "text" }
            },
            MostrarImagen = true,
            UrlImagen = "/assets/images/agencia-default.png"
        };

        return Task.FromResult(respuesta);
    }

    public Task<GruposProductosConfigRespuesta> ObtenerGruposProductosAsync(string tipoCliente)
    {
        _logger.LogInformation("Obteniendo grupos de productos para tipo cliente: {TipoCliente}", tipoCliente);

        var grupos = tipoCliente.ToLowerInvariant() switch
        {
            "individual" => ObtenerGruposIndividual(),
            "vip" => ObtenerGruposVip(),
            "empresas" => ObtenerGruposEmpresas(),
            _ => ObtenerGruposIndividual()
        };

        var respuesta = new GruposProductosConfigRespuesta
        {
            TipoCliente = tipoCliente,
            Grupos = grupos
        };

        return Task.FromResult(respuesta);
    }

    public Task<FormularioDinamicoConfigRespuesta> ObtenerConfigFormularioAsync(string tipo)
    {
        _logger.LogInformation("Obteniendo configuración de formulario: {Tipo}", tipo);

        var respuesta = tipo.ToLowerInvariant() switch
        {
            "datoscontratante" => ObtenerFormularioDatosContratante(),
            "datosbien" => ObtenerFormularioDatosBien(),
            "datosfacturacion" => ObtenerFormularioDatosFacturacion(),
            _ => throw new ArgumentException($"Tipo de formulario '{tipo}' no es válido. Tipos válidos: datosContratante, datosBien, datosFacturacion", nameof(tipo))
        };

        return Task.FromResult(respuesta);
    }

    public Task<List<PlanDisponibleRespuesta>> ObtenerPlanesDisponiblesAsync(string tipoCliente)
    {
        _logger.LogInformation("Obteniendo planes disponibles para tipo cliente: {TipoCliente}", tipoCliente);

        var planes = tipoCliente.ToLowerInvariant() switch
        {
            "individual" => ObtenerPlanesIndividual(),
            "vip" => ObtenerPlanesVip(),
            "empresas" => ObtenerPlanesEmpresas(),
            _ => ObtenerPlanesIndividual()
        };

        return Task.FromResult(planes);
    }

    public Task<List<PlanHogarRespuesta>> ObtenerPlanesHogarAsync(string tipoCliente)
    {
        _logger.LogInformation("Obteniendo planes de hogar para tipo cliente: {TipoCliente}", tipoCliente);

        var planes = new List<PlanHogarRespuesta>
        {
            new()
            {
                IdPlan = Guid.NewGuid(),
                Nombre = "Plan Hogar Básico",
                Descripcion = "Cobertura básica para el hogar",
                Precio = 25.00m,
                NumeroPersonas = 4,
                EstaActivo = true,
                Coberturas = new List<string> { "Incendio", "Robo", "Daños por agua" }
            },
            new()
            {
                IdPlan = Guid.NewGuid(),
                Nombre = "Plan Hogar Premium",
                Descripcion = "Cobertura completa para el hogar",
                Precio = 45.00m,
                NumeroPersonas = 6,
                EstaActivo = true,
                Coberturas = new List<string> { "Incendio", "Robo", "Daños por agua", "Responsabilidad civil", "Gastos médicos" }
            }
        };

        return Task.FromResult(planes);
    }

    #region Métodos privados de ayuda

    private List<GrupoProducto> ObtenerGruposIndividual()
    {
        return new List<GrupoProducto>
        {
            new()
            {
                Id = "salud-individual",
                Nombre = "Salud Individual",
                Descripcion = "Planes de salud para personas individuales",
                Orden = 1,
                Productos = new List<ProductoGrupo>
                {
                    new() { IdProducto = Guid.NewGuid(), Nombre = "Plan Básico", Descripcion = "Cobertura básica", Precio = 50.00m, Disponible = true },
                    new() { IdProducto = Guid.NewGuid(), Nombre = "Plan Premium", Descripcion = "Cobertura completa", Precio = 100.00m, Disponible = true }
                }
            }
        };
    }

    private List<GrupoProducto> ObtenerGruposVip()
    {
        return new List<GrupoProducto>
        {
            new()
            {
                Id = "salud-vip",
                Nombre = "Salud VIP",
                Descripcion = "Planes de salud VIP con beneficios exclusivos",
                Orden = 1,
                Productos = new List<ProductoGrupo>
                {
                    new() { IdProducto = Guid.NewGuid(), Nombre = "Plan VIP Gold", Descripcion = "Cobertura VIP completa", Precio = 200.00m, Disponible = true },
                    new() { IdProducto = Guid.NewGuid(), Nombre = "Plan VIP Platinum", Descripcion = "Cobertura VIP premium", Precio = 300.00m, Disponible = true }
                }
            }
        };
    }

    private List<GrupoProducto> ObtenerGruposEmpresas()
    {
        return new List<GrupoProducto>
        {
            new()
            {
                Id = "salud-empresarial",
                Nombre = "Salud Empresarial",
                Descripcion = "Planes de salud para empresas",
                Orden = 1,
                Productos = new List<ProductoGrupo>
                {
                    new() { IdProducto = Guid.NewGuid(), Nombre = "Plan Empresarial Básico", Descripcion = "Para pequeñas empresas", Precio = 150.00m, Disponible = true },
                    new() { IdProducto = Guid.NewGuid(), Nombre = "Plan Empresarial Premium", Descripcion = "Para grandes empresas", Precio = 250.00m, Disponible = true }
                }
            }
        };
    }

    private FormularioDinamicoConfigRespuesta ObtenerFormularioDatosContratante()
    {
        return new FormularioDinamicoConfigRespuesta
        {
            Tipo = "datosContratante",
            Titulo = "Datos del Contratante",
            Campos = new List<CampoFormulario>
            {
                new() { Nombre = "nombres", Etiqueta = "Nombres", Tipo = "text", Requerido = true },
                new() { Nombre = "apellidos", Etiqueta = "Apellidos", Tipo = "text", Requerido = true },
                new() { Nombre = "fechaNacimiento", Etiqueta = "Fecha de Nacimiento", Tipo = "date", Requerido = true },
                new() { Nombre = "correo", Etiqueta = "Correo Electrónico", Tipo = "email", Requerido = true },
                new() { Nombre = "telefono", Etiqueta = "Teléfono", Tipo = "text", Requerido = true }
            },
            Validaciones = new Dictionary<string, string>
            {
                { "nombres", "required|min:2" },
                { "apellidos", "required|min:2" },
                { "correo", "required|email" },
                { "telefono", "required|min:10" }
            }
        };
    }

    private FormularioDinamicoConfigRespuesta ObtenerFormularioDatosBien()
    {
        return new FormularioDinamicoConfigRespuesta
        {
            Tipo = "datosBien",
            Titulo = "Datos del Bien a Asegurar",
            Campos = new List<CampoFormulario>
            {
                new() { Nombre = "tipoBien", Etiqueta = "Tipo de Bien", Tipo = "select", Requerido = true,
                    Opciones = new List<OpcionSelect>
                    {
                        new() { Valor = "vehiculo", Etiqueta = "Vehículo" },
                        new() { Valor = "inmueble", Etiqueta = "Inmueble" },
                        new() { Valor = "otro", Etiqueta = "Otro" }
                    }
                },
                new() { Nombre = "valorAsegurado", Etiqueta = "Valor Asegurado", Tipo = "number", Requerido = true },
                new() { Nombre = "descripcion", Etiqueta = "Descripción", Tipo = "textarea", Requerido = false }
            },
            Validaciones = new Dictionary<string, string>
            {
                { "tipoBien", "required" },
                { "valorAsegurado", "required|min:1" }
            }
        };
    }

    private FormularioDinamicoConfigRespuesta ObtenerFormularioDatosFacturacion()
    {
        return new FormularioDinamicoConfigRespuesta
        {
            Tipo = "datosFacturacion",
            Titulo = "Datos de Facturación",
            Campos = new List<CampoFormulario>
            {
                new() { Nombre = "metodoPago", Etiqueta = "Método de Pago", Tipo = "select", Requerido = true,
                    Opciones = new List<OpcionSelect>
                    {
                        new() { Valor = "tarjeta", Etiqueta = "Tarjeta de Crédito/Débito" },
                        new() { Valor = "transferencia", Etiqueta = "Transferencia Bancaria" },
                        new() { Valor = "efectivo", Etiqueta = "Efectivo" }
                    }
                },
                new() { Nombre = "direccionFacturacion", Etiqueta = "Dirección de Facturación", Tipo = "text", Requerido = true }
            },
            Validaciones = new Dictionary<string, string>
            {
                { "metodoPago", "required" },
                { "direccionFacturacion", "required|min:10" }
            }
        };
    }

    private List<PlanDisponibleRespuesta> ObtenerPlanesIndividual()
    {
        return new List<PlanDisponibleRespuesta>
        {
            new()
            {
                IdPlan = Guid.NewGuid(),
                Nombre = "Plan Individual Básico",
                Descripcion = "Cobertura básica de salud",
                Precio = 50.00m,
                TipoPlan = "individual",
                EstaActivo = true,
                Caracteristicas = new List<string> { "Consultas médicas", "Medicamentos básicos", "Emergencias" }
            },
            new()
            {
                IdPlan = Guid.NewGuid(),
                Nombre = "Plan Individual Premium",
                Descripcion = "Cobertura completa de salud",
                Precio = 100.00m,
                TipoPlan = "individual",
                EstaActivo = true,
                Caracteristicas = new List<string> { "Consultas médicas", "Medicamentos", "Emergencias", "Cirugías", "Hospitalización" }
            }
        };
    }

    private List<PlanDisponibleRespuesta> ObtenerPlanesVip()
    {
        return new List<PlanDisponibleRespuesta>
        {
            new()
            {
                IdPlan = Guid.NewGuid(),
                Nombre = "Plan VIP Gold",
                Descripcion = "Cobertura VIP completa",
                Precio = 200.00m,
                TipoPlan = "vip",
                EstaActivo = true,
                Caracteristicas = new List<string> { "Todas las coberturas básicas", "Medicina preventiva", "Chequeos anuales", "Atención prioritaria" }
            }
        };
    }

    private List<PlanDisponibleRespuesta> ObtenerPlanesEmpresas()
    {
        return new List<PlanDisponibleRespuesta>
        {
            new()
            {
                IdPlan = Guid.NewGuid(),
                Nombre = "Plan Empresarial Básico",
                Descripcion = "Para pequeñas empresas",
                Precio = 150.00m,
                TipoPlan = "empresarial",
                EstaActivo = true,
                Caracteristicas = new List<string> { "Hasta 10 empleados", "Cobertura básica", "Red de clínicas" }
            },
            new()
            {
                IdPlan = Guid.NewGuid(),
                Nombre = "Plan Empresarial Premium",
                Descripcion = "Para grandes empresas",
                Precio = 250.00m,
                TipoPlan = "empresarial",
                EstaActivo = true,
                Caracteristicas = new List<string> { "Empleados ilimitados", "Cobertura completa", "Red premium", "Atención 24/7" }
            }
        };
    }

    #endregion
}
