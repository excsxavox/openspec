using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ConstruccionRequestServicio"/>
/// </summary>
public class ConstruccionRequestServicioPruebasUnitarias
{
    private readonly ConstruccionRequestServicio _servicio;

    public ConstruccionRequestServicioPruebasUnitarias()
    {
        _servicio = new ConstruccionRequestServicio();
    }

    #region ConstruirRequestDesdeVenta

    [Fact]
    public void ConstruirRequestDesdeVenta_ConContratanteIgualTitular_DeberiaUsarDatosTitular()
    {
        var idVentas = Guid.NewGuid();
        var datosTitular = CrearDatosCliente("Juan", "Pérez", "1234567890");
        var datos = CrearDatosRequestEnriquecidoDesdeVenta(
            idVentas: idVentas,
            idTipoCliente: ValoresAdicionales.IdTipoClienteMismoContratanteTitular,
            datosTitular: datosTitular,
            datosContratante: null);

        var resultado = _servicio.ConstruirRequestDesdeVenta(datos);

        Assert.Equal("Juan Pérez", resultado.NombresCompletos);
        Assert.Equal("Juan", resultado.SoloNombres);
        Assert.Equal("Pérez", resultado.SoloApellidos);
        Assert.Equal("1234567890", resultado.NumeroIdentificacion);
        Assert.Equal(idVentas, resultado.IdVentas);
    }

    [Fact]
    public void ConstruirRequestDesdeVenta_ConContratanteDiferenteTitular_DeberiaUsarDatosContratante()
    {
        var datosContratante = CrearDatosCliente("Carlos", "López", "9999999999");
        var datosTitular = CrearDatosCliente("Ana", "Martínez", "8888888888");

        var datos = CrearDatosRequestEnriquecidoDesdeVenta(
            idTipoCliente: ValoresAdicionales.IdTipoClienteContratanteTitularDiferentes,
            datosTitular: datosTitular,
            datosContratante: datosContratante);

        var resultado = _servicio.ConstruirRequestDesdeVenta(datos);

        Assert.Equal("Carlos López", resultado.NombresCompletos);
        Assert.Equal("Carlos", resultado.SoloNombres);
        Assert.Equal("López", resultado.SoloApellidos);
        Assert.Equal("9999999999", resultado.NumeroIdentificacion);
        Assert.Equal("8888888888", resultado.NumeroIdentificacion2);
    }

    [Fact]
    public void ConstruirRequestDesdeVenta_ConIntervinienteFacturacion_DeberiaUsarNumeroIdentificacion2()
    {
        var datosTitular = CrearDatosCliente("Juan", "Pérez", "1234567890");
        var intervinienteFacturacion = CrearInterviniente("5555555555");

        var datos = CrearDatosRequestEnriquecidoDesdeVenta(
            idTipoCliente: ValoresAdicionales.IdTipoClienteMismoContratanteTitular,
            datosTitular: datosTitular,
            datosContratante: null,
            intervinienteFacturacion: intervinienteFacturacion);

        var resultado = _servicio.ConstruirRequestDesdeVenta(datos);

        Assert.Equal("5555555555", resultado.NumeroIdentificacion2);
    }

    [Fact]
    public void ConstruirRequestDesdeVenta_DeberiaMapearTodosLosCampos()
    {
        var datosTitular = CrearDatosCliente("María", "García", "1111111111");
        var datos = CrearDatosRequestEnriquecidoDesdeVenta(
            idTipoCliente: 1,
            datosTitular: datosTitular,
            datosContratante: null,
            nombrePlan: "Plan Premium",
            tipoCuenta: "AHORROS",
            numeroCuenta: "9876543210",
            idTipoPago: 2,
            idEmpresa: 5);

        var resultado = _servicio.ConstruirRequestDesdeVenta(datos);

        Assert.Equal(5, resultado.idEmpresa);
        Assert.Equal(2, resultado.idTipoPago);
        Assert.Equal("Plan Premium", resultado.NombrePlan);
        Assert.Equal("AHORROS", resultado.TipoCuenta);
        Assert.Equal("9876543210", resultado.NumeroCuenta);
    }

    [Fact]
    public void ConstruirRequestDesdeVenta_ConDatosAsegurado_DeberiaMapearCorrectamente()
    {
        var datosTitular = CrearDatosCliente("Juan", "Pérez", "1234567890");
        var datos = CrearDatosRequestEnriquecidoDesdeVenta(
            idTipoCliente: 1,
            datosTitular: datosTitular,
            datosContratante: null,
            aseguradoNombresCompletos: "Pedro Gómez",
            aseguradoEmail: "pedro@email.com",
            aseguradoTelefono: "0999999999",
            aseguradoCiudad: "Quito");

        var resultado = _servicio.ConstruirRequestDesdeVenta(datos);

        Assert.Equal("Pedro Gómez", resultado.AseguradoNombresCompletos);
        Assert.Equal("pedro@email.com", resultado.AseguradoEmail);
        Assert.Equal("0999999999", resultado.AseguradoTelefono);
        Assert.Equal("Quito", resultado.AseguradoCiudad);
    }

    [Fact]
    public void ConstruirRequestDesdeVenta_ConBienes_DeberiaUsarAseguradoIdentificacionComoNumeroIdentificacion2()
    {
        var datosContratante = CrearDatosCliente("Empresa S.A.", ".", "1793000001001");
        var datosTitular = CrearDatosCliente("Rep. Legal", "Apellido", "0201234567");

        var datos = CrearDatosRequestEnriquecidoDesdeVenta(
            idTipoCliente: 1,
            datosTitular: datosTitular,
            datosContratante: datosContratante,
            aseguradoIdentificacion: "0201234567");

        var resultado = _servicio.ConstruirRequestDesdeVenta(datos);

        Assert.Equal("0201234567", resultado.NumeroIdentificacion2);
    }

    #endregion

    #region ConstruirRequestConRegistro

    [Fact]
    public void ConstruirRequestConRegistro_ConDatosBasicos_DeberiaMapearCorrectamente()
    {
        var idVentas = Guid.NewGuid();
        var datosTitular = CrearDatosCliente("Juan", "Pérez", "1234567890");
        var datosRegistro = CrearDatosRegistroAffinity(datosTitular, idTipoPago: 3);

        var datos = new DatosRequestEnriquecidoConRegistro(
            Request: new GenerarCertificadoDesdeVentaRequest(idVentas),
            Venta: CrearVenta(idVentas),
            IdEmpresa: 10,
            DatosRegistro: datosRegistro,
            NumeroCertificado: "CERT-001",
            IdContratoAffinity: 12345L,
            PlanNombre: "Plan Básico",
            IdUsuario: Guid.NewGuid());

        var resultado = _servicio.ConstruirRequestConRegistro(datos);

        Assert.Equal(10, resultado.idEmpresa);
        Assert.Equal(3, resultado.idTipoPago);
        Assert.Equal("CERT-001", resultado.NumeroCertificado);
        Assert.Equal("Plan Básico", resultado.NombrePlan);
        Assert.Equal("12345", resultado.NumeroPoliza);
        Assert.Equal("Juan Pérez", resultado.NombresCompletos);
    }

    [Fact]
    public void ConstruirRequestConRegistro_ConContratanteIgualTitular_DeberiaPoblarDatosAsegurado()
    {
        var datosTitular = CrearDatosCliente("María", "López", "5555555555");
        var datosRegistro = CrearDatosRegistroAffinity(
            datosTitular,
            idTipoCliente: ValoresAdicionales.IdTipoClienteMismoContratanteTitular);

        var datos = new DatosRequestEnriquecidoConRegistro(
            Request: new GenerarCertificadoDesdeVentaRequest(Guid.NewGuid()),
            Venta: CrearVenta(),
            IdEmpresa: 1,
            DatosRegistro: datosRegistro,
            NumeroCertificado: null,
            IdContratoAffinity: null,
            PlanNombre: null,
            IdUsuario: null);

        var resultado = _servicio.ConstruirRequestConRegistro(datos);

        Assert.Equal("María López", resultado.AseguradoNombresCompletos);
    }

    [Fact]
    public void ConstruirRequestConRegistro_ConContratanteDiferenteTitular_DeberiaUsarDatosContratante()
    {
        var datosContratante = CrearDatosCliente("Empresa SA", ".", "1793000001001");
        var datosTitular = CrearDatosCliente("Juan", "Pérez", "0201234567");
        var datosRegistro = CrearDatosRegistroAffinity(
            datosTitular,
            idTipoCliente: ValoresAdicionales.IdTipoClienteContratanteTitularDiferentes);

        var datos = new DatosRequestEnriquecidoConRegistro(
            Request: new GenerarCertificadoDesdeVentaRequest(Guid.NewGuid()),
            Venta: CrearVenta(),
            IdEmpresa: 1,
            DatosRegistro: datosRegistro,
            NumeroCertificado: null,
            IdContratoAffinity: null,
            PlanNombre: null,
            IdUsuario: null,
            DatosContratante: datosContratante);

        var resultado = _servicio.ConstruirRequestConRegistro(datos);

        Assert.Equal("Empresa SA .", resultado.NombresCompletos);
    }

    [Fact]
    public void ConstruirRequestConRegistro_ConIdContratoAffinityNull_DeberiaRetornarNumeroPolizaNull()
    {
        var datosTitular = CrearDatosCliente("Juan", "Pérez", "1234567890");
        var datosRegistro = CrearDatosRegistroAffinity(datosTitular);

        var datos = new DatosRequestEnriquecidoConRegistro(
            Request: new GenerarCertificadoDesdeVentaRequest(Guid.NewGuid()),
            Venta: CrearVenta(),
            IdEmpresa: 1,
            DatosRegistro: datosRegistro,
            NumeroCertificado: null,
            IdContratoAffinity: null,
            PlanNombre: null,
            IdUsuario: null);

        var resultado = _servicio.ConstruirRequestConRegistro(datos);

        Assert.Null(resultado.NumeroPoliza);
    }

    #endregion

    #region ConstruirRequestRegistrarPersona

    [Fact]
    public void ConstruirRequestRegistrarPersona_ConDatosValidos_DeberiaRetornarObjeto()
    {
        var datos = CrearDatosRequestRegistrarPersona();

        var resultado = _servicio.ConstruirRequestRegistrarPersona(datos);

        Assert.NotNull(resultado);
    }

    [Fact]
    public void ConstruirRequestRegistrarPersona_SinNumeroIdentificacion_DeberiaLanzarExcepcion()
    {
        var datosTitular = CrearDatosCliente("Juan", "Pérez", null!);

        Assert.Throws<InvalidOperationException>(() =>
            _servicio.ConstruirRequestRegistrarPersona(
                CrearDatosRequestRegistrarPersona(datosTitular: datosTitular)));
    }

    [Fact]
    public void ConstruirRequestRegistrarPersona_SinNombre_DeberiaLanzarExcepcion()
    {
        var datosTitular = CrearDatosCliente(null!, "Pérez", "1234567890");

        Assert.Throws<InvalidOperationException>(() =>
            _servicio.ConstruirRequestRegistrarPersona(
                CrearDatosRequestRegistrarPersona(datosTitular: datosTitular)));
    }

    [Fact]
    public void ConstruirRequestRegistrarPersona_ConNombreSinApellido_DeberiaUsarPlaceholderEnApellido()
    {
        var datosTitular = CrearDatosCliente("Juan", null!, "1234567890");

        var resultado = _servicio.ConstruirRequestRegistrarPersona(
            CrearDatosRequestRegistrarPersona(datosTitular: datosTitular));

        var tipo = resultado.GetType();
        Assert.Equal("Juan", tipo.GetProperty("nombre")!.GetValue(resultado));
        Assert.Equal(ValoresAdicionales.ApellidoPlaceholderTitularEmpresaAffinity, tipo.GetProperty("apellido")!.GetValue(resultado));
    }

    [Fact]
    public void ConstruirRequestRegistrarPersona_ConRazonSocialEmpresa_DeberiaUsarRazonComoNombre()
    {
        var datosTitular = new DatosCliente
        {
            Nombres = null,
            Apellidos = null,
            RazonSocial = "EMPRESA DEMO S.A.",
            NumeroIdentificacion = "1790016919001",
            TipoIdentificacion = "RUC",
            FechaNacimiento = new DateTime(2000, 1, 1)
        };

        var resultado = _servicio.ConstruirRequestRegistrarPersona(
            CrearDatosRequestRegistrarPersona(datosTitular: datosTitular));

        var tipo = resultado.GetType();
        Assert.Equal("EMPRESA DEMO S.A.", tipo.GetProperty("nombre")!.GetValue(resultado));
        Assert.Equal(ValoresAdicionales.ApellidoPlaceholderTitularEmpresaAffinity, tipo.GetProperty("apellido")!.GetValue(resultado));
    }

    [Fact]
    public void ConstruirRequestRegistrarPersona_SinNumeroCuenta_DeberiaLanzarExcepcion()
    {
        var datosMetodoPago = new DatosMetodoPagoAffinity(1, null!);

        Assert.Throws<InvalidOperationException>(() =>
            _servicio.ConstruirRequestRegistrarPersona(
                CrearDatosRequestRegistrarPersona(datosMetodoPago: datosMetodoPago)));
    }

    [Fact]
    public void ConstruirRequestRegistrarPersona_SinTipoIdentificacion_DeberiaLanzarExcepcion()
    {
        var datosTitular = new DatosCliente
        {
            Nombres = "Juan",
            Apellidos = "Pérez",
            NumeroIdentificacion = "1234567890",
            TipoIdentificacion = null
        };

        Assert.Throws<InvalidOperationException>(() =>
            _servicio.ConstruirRequestRegistrarPersona(
                CrearDatosRequestRegistrarPersona(datosTitular: datosTitular)));
    }

    #endregion

    #region ConstruirRequestRegistrarPropiedad

    [Fact]
    public void ConstruirRequestRegistrarPropiedad_ConDatosValidos_DeberiaRetornarObjeto()
    {
        var datos = CrearDatosRequestRegistrarPropiedad();

        var resultado = _servicio.ConstruirRequestRegistrarPropiedad(datos);

        Assert.NotNull(resultado);
    }

    [Fact]
    public void ConstruirRequestRegistrarPropiedad_SinNumeroCuenta_DeberiaLanzarExcepcion()
    {
        Assert.Throws<InvalidOperationException>(() =>
            _servicio.ConstruirRequestRegistrarPropiedad(
                CrearDatosRequestRegistrarPropiedad(numeroCuenta: null)));
    }

    [Fact]
    public void ConstruirRequestRegistrarPropiedad_ConFacturacion_DeberiaIncluirDatosFacturacion()
    {
        var datosFacturacion = new DatosFacturacionAffinity(
            CodigoIdentificacion: "CED",
            Identificacion: "1234567890",
            Nombre: "Juan",
            Apellido: "Pérez",
            CiudadIdAffinity: 1,
            Direccion: "Av Principal",
            Email: "juan@email.com",
            ProvinciaTelefonoIdAffinity: 1,
            Telefono: "0999999999");

        var datos = CrearDatosRequestRegistrarPropiedad(datosFacturacion: datosFacturacion);
        var resultado = _servicio.ConstruirRequestRegistrarPropiedad(datos);

        Assert.NotNull(resultado);
    }

    #endregion

    #region Helpers

    private static DatosCliente CrearDatosCliente(
        string? nombres,
        string? apellidos,
        string? numeroIdentificacion)
    {
        return new DatosCliente
        {
            Nombres = nombres,
            Apellidos = apellidos,
            NombresCompletos = $"{nombres} {apellidos}".Trim(),
            NumeroIdentificacion = numeroIdentificacion,
            TipoIdentificacion = "CED",
            FechaNacimiento = new DateTime(1990, 1, 1)
        };
    }

    private static Venta CrearVenta(Guid? idVentas = null)
    {
        return new Venta
        {
            IdVentas = idVentas ?? Guid.NewGuid(),
            IdCompania = Guid.NewGuid(),
            IdClienteTipoContratante = Guid.NewGuid(),
            IdClienteTipoTitular = Guid.NewGuid(),
            IdGrupoProducto = 1,
            IdProducto = 1,
            IdPlan = 100,
            Monto = 50m,
            IdCatEstado = "PREVENTA"
        };
    }

    private static Interviniente CrearInterviniente(string? numeroIdentificacion = null)
    {
        return new Interviniente(new DatosInterviniente(
            IdCompania: Guid.NewGuid(),
            IdCatTipoIdentificacion: "CED",
            NumeroIdentificacion: numeroIdentificacion ?? "9999999999",
            Nombres: "Facturacion",
            Apellidos: "Test",
            IdCatProvincia: null,
            IdCatCiudad: null,
            Direccion: "Dirección Test",
            Telefono: "0999999999",
            CorreoElectronico: "test@email.com"), "test-usuario");
    }

    private static DatosRegistroAffinity CrearDatosRegistroAffinity(
        DatosCliente? datosTitular = null,
        long idTipoPago = 1,
        int idTipoCliente = 1)
    {
        return new DatosRegistroAffinity
        {
            DatosTitular = datosTitular ?? CrearDatosCliente("Juan", "Pérez", "1234567890"),
            IntervinienteFacturacion = null,
            MetodoPagoActivo = null,
            IdTipoPago = idTipoPago,
            TipoCuentaValor = "AHORROS",
            NumeroCuentaValor = "9876543210",
            IdTipoCliente = idTipoCliente
        };
    }

    private static DatosRequestEnriquecidoDesdeVenta CrearDatosRequestEnriquecidoDesdeVenta(
        Guid? idVentas = null,
        long idTipoCliente = 1,
        DatosCliente? datosTitular = null,
        DatosCliente? datosContratante = null,
        Interviniente? intervinienteFacturacion = null,
        string? nombrePlan = null,
        string? tipoCuenta = null,
        string? numeroCuenta = null,
        long idTipoPago = 1,
        int? idEmpresa = null,
        string? aseguradoNombresCompletos = null,
        string? aseguradoEmail = null,
        string? aseguradoTelefono = null,
        string? aseguradoCiudad = null,
        string? aseguradoIdentificacion = null,
        string? solicitanteDireccion = null,
        string? solicitanteEmail = null,
        string? direccionAsegurada = null)
    {
        var id = idVentas ?? Guid.NewGuid();
        return new DatosRequestEnriquecidoDesdeVenta(
            Request: new GenerarCertificadoDesdeVentaRequest(id),
            Venta: CrearVenta(id),
            IdEmpresa: idEmpresa,
            IdTipoCliente: idTipoCliente,
            DatosTitular: datosTitular ?? CrearDatosCliente("Juan", "Pérez", "1234567890"),
            DatosContratante: datosContratante,
            IntervinienteFacturacion: intervinienteFacturacion,
            IdTipoPago: idTipoPago,
            TipoCuenta: tipoCuenta,
            NumeroCuenta: numeroCuenta,
            NombrePlan: nombrePlan,
            NumeroPoliza: null,
            NumeroCertificado: null,
            IdGeneradoPorUsuario: null,
            AseguradoNombresCompletos: aseguradoNombresCompletos,
            AseguradoEmail: aseguradoEmail,
            AseguradoTelefono: aseguradoTelefono,
            AseguradoCiudad: aseguradoCiudad,
            AseguradoIdentificacion: aseguradoIdentificacion,
            SolicitanteDireccion: solicitanteDireccion,
            SolicitanteEmail: solicitanteEmail,
            DireccionAsegurada: direccionAsegurada);
    }

    private static DatosRequestRegistrarPersona CrearDatosRequestRegistrarPersona(
        DatosCliente? datosTitular = null,
        DatosMetodoPagoAffinity? datosMetodoPago = null)
    {
        var titular = datosTitular ?? CrearDatosCliente("Juan", "Pérez", "1234567890");
        var interviniente = CrearInterviniente();

        return new DatosRequestRegistrarPersona(
            DatosTitular: titular,
            GeneroId: 1,
            DatosUbicacion: new DatosUbicacionAffinity(1, 1),
            DatosVendedorZona: new DatosVendedorZonaAffinity(227, null),
            IntervinienteTitular: interviniente,
            DatosContacto: new DatosContactoAffinity("0999999999", "CEL", "test@email.com"),
            IdPlan: 100,
            DatosMetodoPago: datosMetodoPago ?? new DatosMetodoPagoAffinity(1, "9876543210"),
            DetailPlanIdAffinity: 50,
            IdTipoPago: 1,
            IdTipoCliente: 1,
            CodigoIdentificacionTitular: "CED");
    }

    private static DatosRequestRegistrarPropiedad CrearDatosRequestRegistrarPropiedad(
        string? numeroCuenta = "9876543210",
        DatosFacturacionAffinity? datosFacturacion = null)
    {
        var inmueble = new Inmueble
        {
            IdInmuebles = Guid.NewGuid(),
            IdVentas = Guid.NewGuid(),
            CallePrincipal = "Av Principal",
            CalleSecundaria = "Calle Secundaria",
            Sector = "Centro",
            NumeroCasa = "123"
        };

        return new DatosRequestRegistrarPropiedad(
            DatosTitular: CrearDatosCliente("Juan", "Pérez", "1234567890"),
            Venta: CrearVenta(),
            ProvinciaIdAffinity: 1,
            CiudadIdAffinity: 1,
            VendedorIdAffinity: 227,
            TipoCuentaIdAffinity: 1,
            TieneCoberturaContenido: true,
            TieneCoberturaEstructura: true,
            EstructuraIdValor: 1,
            NombreNegocioValor: "Negocio Test",
            Direccion: "Av Principal 123",
            Email: "test@email.com",
            Telefono: "0999999999",
            TipoTelefonoId: 1,
            Inmueble: inmueble,
            CodigoIdentificacion: "CED",
            DetailPlanIdAffinity: 50,
            DatosFacturacion: datosFacturacion,
            NumeroCuenta: numeroCuenta);
    }

    #endregion
}
