using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Entidades;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using ClienteEntidad = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="InfoClienteDominioHelper"/>.
/// </summary>
public class InfoClienteDominioHelperPruebasUnitarias
{
    #region ConstruirDireccionDominio

    [Fact]
    public void ConstruirDireccionDominio_Null_DeberiaRetornarNull()
    {
        var resultado = InfoClienteDominioHelper.ConstruirDireccionDominio(null);
        Assert.Null(resultado);
    }

    [Fact]
    public void ConstruirDireccionDominio_ConDireccion_DeberiaMapearCampos()
    {
        var direccion = CrearClienteDireccionCompleta(
            callePrincipal: "Av. Principal",
            calleSecundaria: "y Secundaria",
            numeroCasa: "123",
            sector: "Norte",
            referencia: "Frente al parque",
            parroquia: "La Magdalena");

        var resultado = InfoClienteDominioHelper.ConstruirDireccionDominio(direccion);

        Assert.NotNull(resultado);
        Assert.Equal("Av. Principal", resultado!.CallePrincipal);
        Assert.Equal("y Secundaria", resultado.CalleSecundaria);
        Assert.Equal("123", resultado.NumeroCasa);
        Assert.Equal("Norte", resultado.Sector);
        Assert.Equal("Frente al parque", resultado.Referencia);
        Assert.Equal("La Magdalena", resultado.Parroquia);
    }

    #endregion

    #region ObtenerDireccionPorTipo

    [Fact]
    public void ObtenerDireccionPorTipo_ConResidencia_DeberiaRetornarDireccionConTipoResidencia()
    {
        var domicilio = CrearClienteDireccion("RESIDENCIA", "Calle A", "1", "Sector A", null);
        var trabajo = CrearClienteDireccion("TRABAJO", "Calle B", "2", "Sector B", null);
        var direcciones = new List<ClienteDireccion> { trabajo, domicilio };

        var resultado = InfoClienteDominioHelper.ObtenerDireccionPorTipo(direcciones, "RESIDENCIA", "DOMICILIO");

        Assert.NotNull(resultado);
        Assert.True(resultado!.IdCatTipoDireccion.Contains("RESIDENCIA", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ObtenerDireccionPorTipo_ConTrabajo_DeberiaRetornarDireccionLaboral()
    {
        var trabajo = CrearClienteDireccion("TRABAJO", "Calle Laboral", "10", "Centro", null);
        var direcciones = new List<ClienteDireccion> { trabajo };

        var resultado = InfoClienteDominioHelper.ObtenerDireccionPorTipo(direcciones, "TRABAJO", "LABORAL");

        Assert.NotNull(resultado);
        Assert.True(resultado!.IdCatTipoDireccion.Contains("TRABAJO", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ObtenerDireccionPorTipo_ListaVacia_DeberiaRetornarNull()
    {
        var resultado = InfoClienteDominioHelper.ObtenerDireccionPorTipo(new List<ClienteDireccion>(), "RESIDENCIA");
        Assert.Null(resultado);
    }

    [Fact]
    public void ObtenerDireccionPorTipo_SinCoincidencia_DeberiaRetornarNull()
    {
        var otra = CrearClienteDireccion("FACTURACION", "Calle", "1", "Sector", null);
        var resultado = InfoClienteDominioHelper.ObtenerDireccionPorTipo(new List<ClienteDireccion> { otra }, "RESIDENCIA", "DOMICILIO");
        Assert.Null(resultado);
    }

    #endregion

    #region ConstruirContactosInfoDesdeIntervinienteYCliente

    [Fact]
    public void ConstruirContactosInfoDesdeIntervinienteYCliente_ConTelefonoYCelularYTrabajo_DeberiaRetornarTresContactos()
    {
        var interviniente = CrearInterviniente(telefono: "022345678", celular: "0987654321");
        var cliente = CrearCliente(interviniente.IdIntervinientes, telefonoTrabajo: "0229876543");

        var resultado = InfoClienteDominioHelper.ConstruirContactosInfoDesdeIntervinienteYCliente(interviniente, cliente);

        Assert.Equal(3, resultado.Count);
        Assert.Contains(resultado, c => c.Telefono == "022345678");
        Assert.Contains(resultado, c => c.Telefono == "0987654321");
        Assert.Contains(resultado, c => c.Telefono == "0229876543");
    }

    [Fact]
    public void ConstruirContactosInfoDesdeIntervinienteYCliente_SoloCelular_DeberiaRetornarUnContacto()
    {
        var interviniente = CrearInterviniente(telefono: null, celular: "0981111111");
        var cliente = CrearCliente(interviniente.IdIntervinientes, telefonoTrabajo: null);

        var resultado = InfoClienteDominioHelper.ConstruirContactosInfoDesdeIntervinienteYCliente(interviniente, cliente);

        Assert.Single(resultado);
        Assert.Equal("0981111111", resultado[0].Telefono);
        Assert.Equal("titular", resultado[0].IdCatTipoContacto);
    }

    [Fact]
    public void ConstruirContactosInfoDesdeIntervinienteYCliente_SinTelefonos_DeberiaRetornarListaVacia()
    {
        var interviniente = CrearInterviniente(telefono: null, celular: null);
        var cliente = CrearCliente(interviniente.IdIntervinientes, telefonoTrabajo: null);

        var resultado = InfoClienteDominioHelper.ConstruirContactosInfoDesdeIntervinienteYCliente(interviniente, cliente);

        Assert.Empty(resultado);
    }

    #endregion

    #region ConstruirContactosInfo

    [Fact]
    public void ConstruirContactosInfo_ConContactoConTelefonoSimple_DeberiaParsearYRetornarContactoInfo()
    {
        var cliente = CrearCliente(Guid.NewGuid(), null);
        var contacto = CrearContacto(cliente.IdClientes, "0987654321");

        var resultado = InfoClienteDominioHelper.ConstruirContactosInfo(new List<Contacto> { contacto });

        Assert.Single(resultado);
        Assert.Equal(contacto.IdContactos, resultado[0].IdContacto);
        Assert.Equal("0987654321", resultado[0].Telefono);
    }

    [Fact]
    public void ConstruirContactosInfo_ConTelefonosSeparadosPorPuntoYComa_DeberiaParsearTelefono2Y3()
    {
        var cliente = CrearCliente(Guid.NewGuid(), null);
        var contacto = CrearContacto(cliente.IdClientes, "0981111111; 0982222222; 0983333333");

        var resultado = InfoClienteDominioHelper.ConstruirContactosInfo(new List<Contacto> { contacto });

        Assert.Single(resultado);
        Assert.Equal("0981111111", resultado[0].Telefono);
        Assert.Equal("0982222222", resultado[0].Telefono2);
        Assert.Equal("0983333333", resultado[0].Telefono3);
    }

    [Fact]
    public void ConstruirContactosInfo_ListaVacia_DeberiaRetornarListaVacia()
    {
        var resultado = InfoClienteDominioHelper.ConstruirContactosInfo(new List<Contacto>());
        Assert.Empty(resultado);
    }

    #endregion

    #region ConstruirInfoClienteDominio

    [Fact]
    public void ConstruirInfoClienteDominio_ConContactosYDirecciones_DeberiaMapearTodosLosCampos()
    {
        var interviniente = CrearInterviniente("022345678", "0987654321");
        var cliente = CrearCliente(interviniente.IdIntervinientes, "0229876543");
        var contactosInfo = new List<ContactoInfoDominio>
        {
            new() { IdContacto = Guid.NewGuid(), Telefono = "0987654321", Telefono2 = null, Telefono3 = null }
        };
        var direccionDomicilio = CrearClienteDireccion("RESIDENCIA", "Calle Domicilio", "100", "Sector D", null);
        var direccionLaboral = CrearClienteDireccion("TRABAJO", "Calle Laboral", "200", "Centro", null);
        var direcciones = new List<ClienteDireccion> { direccionDomicilio, direccionLaboral };

        var resultado = InfoClienteDominioHelper.ConstruirInfoClienteDominio(
            interviniente, cliente, contactosInfo, direcciones);

        Assert.Equal(interviniente.IdIntervinientes, resultado.IdInterviniente);
        Assert.Equal(interviniente.Nombres, resultado.Nombres);
        Assert.Equal(interviniente.Apellidos, resultado.Apellidos);
        Assert.Equal(cliente.IdClientes, resultado.IdCliente);
        Assert.Single(resultado.Contactos);
        Assert.NotNull(resultado.DireccionDomicilio);
        Assert.NotNull(resultado.DireccionLaboral);
        Assert.Equal("Calle Domicilio", resultado.DireccionDomicilio!.CallePrincipal);
        Assert.Equal("Calle Laboral", resultado.DireccionLaboral!.CallePrincipal);
    }

    [Fact]
    public void ConstruirInfoClienteDominio_ConLaboralSinPalabraClavePeroSegundaFilaDistintaDomicilio_DeberiaUsarFallbackComoLaboral()
    {
        var interviniente = CrearInterviniente("022345678", "0987654321");
        var cliente = CrearCliente(interviniente.IdIntervinientes, null);
        var contactosInfo = new List<ContactoInfoDominio>
        {
            new() { IdContacto = Guid.NewGuid(), Telefono = "0987654321", Telefono2 = null, Telefono3 = null }
        };
        var domicilio = CrearClienteDireccion("RESIDENCIA", "Calle Casa", "1", "Sur", null);
        var laboralCodigoDesconocido = CrearClienteDireccion("TIPO_XYZ_SIN_TRABAJO", "Av. Oficina", "50", "Centro", "Junto al parque");
        var direcciones = new List<ClienteDireccion> { domicilio, laboralCodigoDesconocido };

        var resultado = InfoClienteDominioHelper.ConstruirInfoClienteDominio(
            interviniente, cliente, contactosInfo, direcciones);

        Assert.NotNull(resultado.DireccionDomicilio);
        Assert.NotNull(resultado.DireccionLaboral);
        Assert.Equal("Calle Casa", resultado.DireccionDomicilio!.CallePrincipal);
        Assert.Equal("Av. Oficina", resultado.DireccionLaboral!.CallePrincipal);
        Assert.Equal("Junto al parque", resultado.DireccionLaboral.Referencia);
    }

    [Fact]
    public void ConstruirInfoClienteDominio_ConIdCatTipoDireccionComoGuidYCatalogoTipoDireccion_DeberiaMapearDomicilioYLaboral()
    {
        var idDetalleDomicilio = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var idDetalleLaboral = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var catalogo = new CatalogoCompleto
        {
            Codigo = "TIPO_DIRECCION",
            Variables =
            [
                new CatalogoVariable
                {
                    IdCatalogoDetalles = idDetalleDomicilio,
                    CodigoVariable = "DOMICILIO",
                    Descripcion = "Domicilio",
                    EstaActiva = true
                },
                new CatalogoVariable
                {
                    IdCatalogoDetalles = idDetalleLaboral,
                    CodigoVariable = "LABORAL",
                    Descripcion = "Laboral",
                    EstaActiva = true
                }
            ]
        };

        var interviniente = CrearInterviniente("022345678", "0987654321");
        var cliente = CrearCliente(interviniente.IdIntervinientes, null);
        var contactosInfo = new List<ContactoInfoDominio>
        {
            new() { IdContacto = Guid.NewGuid(), Telefono = "0987654321", Telefono2 = null, Telefono3 = null }
        };
        var dirCasa = CrearClienteDireccion(idDetalleDomicilio.ToString(), "Av. Casa", "10", "Sur", "Ref casa");
        var dirTrabajo = CrearClienteDireccion(idDetalleLaboral.ToString(), "Av. Trabajo", "20", "Norte", null);
        var direcciones = new List<ClienteDireccion> { dirTrabajo, dirCasa };

        var resultado = InfoClienteDominioHelper.ConstruirInfoClienteDominio(
            interviniente,
            cliente,
            contactosInfo,
            direcciones,
            correoElectronico: null,
            catalogoTipoDireccion: catalogo);

        Assert.NotNull(resultado.DireccionDomicilio);
        Assert.NotNull(resultado.DireccionLaboral);
        Assert.Equal("Av. Casa", resultado.DireccionDomicilio!.CallePrincipal);
        Assert.Equal("Av. Trabajo", resultado.DireccionLaboral!.CallePrincipal);
        Assert.Equal("Ref casa", resultado.DireccionDomicilio.Referencia);
    }

    [Fact]
    public void ConstruirInfoClienteDominio_UnaSolaDireccionTipoGuidSinMatchEnTexto_DeberiaAsumirDomicilio()
    {
        var interviniente = CrearInterviniente("022345678", "0987654321");
        var cliente = CrearCliente(interviniente.IdIntervinientes, null);
        var contactosInfo = new List<ContactoInfoDominio>
        {
            new() { IdContacto = Guid.NewGuid(), Telefono = "0987654321", Telefono2 = null, Telefono3 = null }
        };
        var idTipo = "E07E138C-B579-4B46-B0BC-9603EE802653";
        var dir = CrearClienteDireccion(idTipo, "FEBRESCORDERO 1723", "SN", "Centro", null);
        var direcciones = new List<ClienteDireccion> { dir };

        var resultado = InfoClienteDominioHelper.ConstruirInfoClienteDominio(
            interviniente,
            cliente,
            contactosInfo,
            direcciones,
            correoElectronico: null,
            catalogoTipoDireccion: null);

        Assert.NotNull(resultado.DireccionDomicilio);
        Assert.Null(resultado.DireccionLaboral);
        Assert.Equal("FEBRESCORDERO 1723", resultado.DireccionDomicilio!.CallePrincipal);
    }

    [Fact]
    public void ConstruirInfoClienteDominio_CatalogoConCodigoTecnicoYDescripcionDomicilio_DeberiaClasificarPorDescripcion()
    {
        var idDetalle = Guid.Parse("E07E138C-B579-4B46-B0BC-9603EE802653");
        var catalogo = new CatalogoCompleto
        {
            Codigo = "TIPO_DIRECCION",
            Variables =
            [
                new CatalogoVariable
                {
                    IdCatalogoDetalles = idDetalle,
                    CodigoVariable = "MIGRACION",
                    Descripcion = "Domicilio",
                    EstaActiva = true
                }
            ]
        };

        var interviniente = CrearInterviniente("022345678", "0987654321");
        var cliente = CrearCliente(interviniente.IdIntervinientes, null);
        var contactosInfo = new List<ContactoInfoDominio>
        {
            new() { IdContacto = Guid.NewGuid(), Telefono = "0987654321", Telefono2 = null, Telefono3 = null }
        };
        var dir = CrearClienteDireccion(idDetalle.ToString(), "Calle X", "1", "Sur", null);
        var direcciones = new List<ClienteDireccion> { dir };

        var resultado = InfoClienteDominioHelper.ConstruirInfoClienteDominio(
            interviniente,
            cliente,
            contactosInfo,
            direcciones,
            correoElectronico: null,
            catalogoTipoDireccion: catalogo);

        Assert.NotNull(resultado.DireccionDomicilio);
        Assert.Equal("Calle X", resultado.DireccionDomicilio!.CallePrincipal);
    }

    [Fact]
    public void ConstruirInfoClienteDominio_ConListaContactosVacia_DeberiaUsarFallbackIntervinienteCliente()
    {
        var interviniente = CrearInterviniente("022345678", "0987654321");
        var cliente = CrearCliente(interviniente.IdIntervinientes, null);
        var direcciones = new List<ClienteDireccion>();

        var resultado = InfoClienteDominioHelper.ConstruirInfoClienteDominio(
            interviniente, cliente, new List<Contacto>(), direcciones);

        Assert.Equal(2, resultado.Contactos.Count);
        Assert.Null(resultado.DireccionDomicilio);
        Assert.Null(resultado.DireccionLaboral);
    }

    [Fact]
    public void ConstruirInfoClienteDominio_ConContactosDesdeTabla_DeberiaUsarConstruirContactosInfo()
    {
        var interviniente = CrearInterviniente("022345678", "0987654321");
        var cliente = CrearCliente(interviniente.IdIntervinientes, null);
        var contacto = CrearContacto(cliente.IdClientes, "0981111111");
        var direcciones = new List<ClienteDireccion>();

        var resultado = InfoClienteDominioHelper.ConstruirInfoClienteDominio(
            interviniente, cliente, new List<Contacto> { contacto }, direcciones);

        Assert.Single(resultado.Contactos);
        Assert.Equal("0981111111", resultado.Contactos[0].Telefono);
    }

    #endregion

    #region Helpers privados

    private static Interviniente CrearInterviniente(string? telefono, string? celular)
    {
        var datos = new DatosInterviniente(
            IdCompania: Guid.NewGuid(),
            IdCatTipoIdentificacion: "CEDULA",
            NumeroIdentificacion: "1234567890",
            Nombres: "Juan",
            Apellidos: "Perez",
            IdCatProvincia: "P",
            IdCatCiudad: "C",
            Direccion: "Calle 1",
            RazonSocial: null,
            NombreComercial: null,
            GiroNegocio: null,
            Telefono: telefono ?? string.Empty,
            CorreoElectronico: "a@b.com",
            Celular: celular);
        return new Interviniente(datos, "test");
    }

    private static ClienteEntidad CrearCliente(Guid idIntervinientes, string? telefonoTrabajo)
    {
        var config = new ClienteEntidad.ClienteConfiguracion
        {
            TelefonoTrabajo = telefonoTrabajo
        };
        return new ClienteEntidad(idIntervinientes, config, "test");
    }

    private static Contacto CrearContacto(Guid idClientes, string telefonos)
    {
        var config = new Contacto.ContactoConfiguracion
        {
            IdCatTipoContacto = "titular",
            Identificacion = "1234567890",
            Nombres = "Juan",
            Apellidos = "Perez",
            Correo = "test@test.com",
            Telefonos = telefonos
        };
        return new Contacto(idClientes, config, "test");
    }

    private static ClienteDireccion CrearClienteDireccion(
        string idCatTipoDireccion,
        string callePrincipal,
        string numeroCasa,
        string sector,
        string? referencia)
    {
        var config = new ClienteDireccion.ClienteDireccionConfiguracion
        {
            IdCatTipoDireccion = idCatTipoDireccion,
            CallePrincipal = callePrincipal,
            NumeroCasa = numeroCasa,
            Sector = sector,
            Referencia = referencia
        };
        return new ClienteDireccion(Guid.NewGuid(), config, "test");
    }

    private static ClienteDireccion CrearClienteDireccionCompleta(
        string callePrincipal,
        string? calleSecundaria,
        string numeroCasa,
        string sector,
        string? referencia,
        string? parroquia = null)
    {
        var config = new ClienteDireccion.ClienteDireccionConfiguracion
        {
            IdCatTipoDireccion = "RESIDENCIA",
            CallePrincipal = callePrincipal,
            CalleSecundaria = calleSecundaria,
            NumeroCasa = numeroCasa,
            Sector = sector,
            Referencia = referencia,
            Parroquia = parroquia
        };
        return new ClienteDireccion(Guid.NewGuid(), config, "test");
    }

    #endregion
}
