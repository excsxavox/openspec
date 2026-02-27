using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Cliente.Aplicacion.Intervinientes;

/// <summary>
/// Pruebas unitarias para <see cref="ActualizarIntervinienteCompletaRequest"/> y tipos anidados
/// (ActualizarClienteRequest, ActualizarContactoRequest, ActualizarMetodoPagoClienteIntervinienteRequest).
/// </summary>
public class ActualizarIntervinienteCompletaRequestPruebasUnitarias
{
    #region ActualizarIntervinienteCompletaRequest

    [Fact]
    public void ActualizarIntervinienteCompletaRequest_ConValoresPorDefecto_DeberiaTenerPropiedadesOpcionalesNulas()
    {
        var request = new ActualizarIntervinienteCompletaRequest();

        Assert.Equal(Guid.Empty, request.IdIntervinientes);
        Assert.Equal(Guid.Empty, request.IdCompania);
        Assert.Null(request.IdCatTipoIdentificacion);
        Assert.Null(request.NumeroIdentificacion);
        Assert.Null(request.Nombres);
        Assert.Null(request.Apellidos);
        Assert.Null(request.RazonSocial);
        Assert.Null(request.NombreComercial);
        Assert.Null(request.GiroNegocio);
        Assert.Null(request.IdCatProvincia);
        Assert.Null(request.IdCatCiudad);
        Assert.Null(request.Direccion);
        Assert.Null(request.Telefono);
        Assert.Null(request.Celular);
        Assert.Null(request.CorreoElectronico);
        Assert.Null(request.Cliente);
    }

    [Fact]
    public void ActualizarIntervinienteCompletaRequest_AsignandoPropiedades_DeberiaReflejarValores()
    {
        var idIntervinientes = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var request = new ActualizarIntervinienteCompletaRequest
        {
            IdIntervinientes = idIntervinientes,
            IdCompania = idCompania,
            IdCatTipoIdentificacion = "CEDULA",
            NumeroIdentificacion = "1234567890",
            Nombres = "Juan",
            Apellidos = "Pérez",
            Direccion = "Av. Principal 123",
            CorreoElectronico = "juan@test.com"
        };

        Assert.Equal(idIntervinientes, request.IdIntervinientes);
        Assert.Equal(idCompania, request.IdCompania);
        Assert.Equal("CEDULA", request.IdCatTipoIdentificacion);
        Assert.Equal("1234567890", request.NumeroIdentificacion);
        Assert.Equal("Juan", request.Nombres);
        Assert.Equal("Pérez", request.Apellidos);
        Assert.Equal("Av. Principal 123", request.Direccion);
        Assert.Equal("juan@test.com", request.CorreoElectronico);
    }

    [Fact]
    public void ActualizarIntervinienteCompletaRequest_ConClienteAnidado_DeberiaReflejarCliente()
    {
        var idClientes = Guid.NewGuid();
        var cliente = new ActualizarClienteRequest
        {
            IdClientes = idClientes,
            IdCatGenero = "M",
            FechaNacimiento = new DateTime(1990, 5, 15)
        };
        var request = new ActualizarIntervinienteCompletaRequest
        {
            IdCompania = Guid.NewGuid(),
            Cliente = cliente
        };

        Assert.NotNull(request.Cliente);
        Assert.Equal(idClientes, request.Cliente.IdClientes);
        Assert.Equal("M", request.Cliente.IdCatGenero);
        Assert.Equal(new DateTime(1990, 5, 15), request.Cliente.FechaNacimiento);
    }

    #endregion

    #region ActualizarClienteRequest

    [Fact]
    public void ActualizarClienteRequest_ConValoresPorDefecto_DeberiaTenerPropiedadesOpcionalesNulas()
    {
        var request = new ActualizarClienteRequest();

        Assert.Null(request.IdClientes);
        Assert.Null(request.IdCatGenero);
        Assert.Null(request.IdCatEstadoCivil);
        Assert.Null(request.IdCatNacionalidad);
        Assert.Null(request.FechaNacimiento);
        Assert.Null(request.Contactos);
        Assert.Null(request.MetodosPago);
    }

    [Fact]
    public void ActualizarClienteRequest_AsignandoPropiedades_DeberiaReflejarValores()
    {
        var idClientes = Guid.NewGuid();
        var fechaNacimiento = new DateTime(1985, 3, 20);
        var request = new ActualizarClienteRequest
        {
            IdClientes = idClientes,
            IdCatGenero = "F",
            IdCatEstadoCivil = "CASADO",
            FechaNacimiento = fechaNacimiento,
            NombreEmpresaTrabajo = "Empresa Test"
        };

        Assert.Equal(idClientes, request.IdClientes);
        Assert.Equal("F", request.IdCatGenero);
        Assert.Equal("CASADO", request.IdCatEstadoCivil);
        Assert.Equal(fechaNacimiento, request.FechaNacimiento);
        Assert.Equal("Empresa Test", request.NombreEmpresaTrabajo);
    }

    [Fact]
    public void ActualizarClienteRequest_ConContactosYMetodosPago_DeberiaReflejarListas()
    {
        var contacto = new ActualizarContactoRequest
        {
            IdCatTipoContacto = "CELULAR",
            Nombres = "Contacto"
        };
        var metodoPago = new ActualizarMetodoPagoClienteIntervinienteRequest
        {
            IdCatTipoMetodoPago = "TARJETA"
        };
        var request = new ActualizarClienteRequest
        {
            Contactos = new List<ActualizarContactoRequest> { contacto },
            MetodosPago = new List<ActualizarMetodoPagoClienteIntervinienteRequest> { metodoPago }
        };

        Assert.NotNull(request.Contactos);
        Assert.Single(request.Contactos);
        Assert.Equal("CELULAR", request.Contactos[0].IdCatTipoContacto);
        Assert.Equal("Contacto", request.Contactos[0].Nombres);

        Assert.NotNull(request.MetodosPago);
        Assert.Single(request.MetodosPago);
        Assert.Equal("TARJETA", request.MetodosPago[0].IdCatTipoMetodoPago);
    }

    #endregion

    #region ActualizarContactoRequest

    [Fact]
    public void ActualizarContactoRequest_ConValoresPorDefecto_DeberiaTenerPropiedadesNulas()
    {
        var request = new ActualizarContactoRequest();

        Assert.Null(request.IdContactos);
        Assert.Null(request.IdCatTipoContacto);
        Assert.Null(request.Identificacion);
        Assert.Null(request.Nombres);
        Assert.Null(request.Apellidos);
        Assert.Null(request.Correo);
        Assert.Null(request.Telefonos);
    }

    [Fact]
    public void ActualizarContactoRequest_AsignandoPropiedades_DeberiaReflejarValores()
    {
        var idContactos = Guid.NewGuid();
        var request = new ActualizarContactoRequest
        {
            IdContactos = idContactos,
            IdCatTipoContacto = "EMAIL",
            Nombres = "María",
            Apellidos = "García",
            Correo = "maria@test.com"
        };

        Assert.Equal(idContactos, request.IdContactos);
        Assert.Equal("EMAIL", request.IdCatTipoContacto);
        Assert.Equal("María", request.Nombres);
        Assert.Equal("García", request.Apellidos);
        Assert.Equal("maria@test.com", request.Correo);
    }

    #endregion

    #region ActualizarMetodoPagoClienteIntervinienteRequest

    [Fact]
    public void ActualizarMetodoPagoClienteIntervinienteRequest_ConValoresPorDefecto_DeberiaTenerPropiedadesNulas()
    {
        var request = new ActualizarMetodoPagoClienteIntervinienteRequest();

        Assert.Null(request.IdMetodosPago);
        Assert.Null(request.IdCatTipoMetodoPago);
        Assert.Null(request.Observaciones);
        Assert.Null(request.TarjetaCredito);
        Assert.Null(request.TransferenciaBancaria);
    }

    [Fact]
    public void ActualizarMetodoPagoClienteIntervinienteRequest_AsignandoPropiedades_DeberiaReflejarValores()
    {
        var idMetodosPago = Guid.NewGuid();
        var request = new ActualizarMetodoPagoClienteIntervinienteRequest
        {
            IdMetodosPago = idMetodosPago,
            IdCatTipoMetodoPago = "TARJETA_CREDITO",
            Observaciones = "Tarjeta principal"
        };

        Assert.Equal(idMetodosPago, request.IdMetodosPago);
        Assert.Equal("TARJETA_CREDITO", request.IdCatTipoMetodoPago);
        Assert.Equal("Tarjeta principal", request.Observaciones);
    }

    [Fact]
    public void ActualizarMetodoPagoClienteIntervinienteRequest_ConTarjetaCredito_DeberiaReflejarTarjeta()
    {
        var tarjeta = new TarjetaCreditoRequest
        {
            NumeroTarjeta = "****1234",
            TitularTarjeta = "Juan Pérez",
            FechaExpiracion = "12/28",
            TipoTarjeta = "VISA",
            Ultimos4Digitos = "1234"
        };
        var request = new ActualizarMetodoPagoClienteIntervinienteRequest
        {
            TarjetaCredito = tarjeta
        };

        Assert.NotNull(request.TarjetaCredito);
        Assert.Equal("****1234", request.TarjetaCredito.NumeroTarjeta);
        Assert.Equal("Juan Pérez", request.TarjetaCredito.TitularTarjeta);
        Assert.Equal("VISA", request.TarjetaCredito.TipoTarjeta);
        Assert.Equal("1234", request.TarjetaCredito.Ultimos4Digitos);
    }

    [Fact]
    public void ActualizarMetodoPagoClienteIntervinienteRequest_ConTransferenciaBancaria_DeberiaReflejarTransferencia()
    {
        var transferencia = new TransferenciaBancariaRequest
        {
            NombreBanco = "Banco Test",
            NumeroCuenta = "****5678",
            TipoCuenta = "AHORROS",
            Ultimos4Digitos = "5678"
        };
        var request = new ActualizarMetodoPagoClienteIntervinienteRequest
        {
            TransferenciaBancaria = transferencia
        };

        Assert.NotNull(request.TransferenciaBancaria);
        Assert.Equal("Banco Test", request.TransferenciaBancaria.NombreBanco);
        Assert.Equal("****5678", request.TransferenciaBancaria.NumeroCuenta);
        Assert.Equal("AHORROS", request.TransferenciaBancaria.TipoCuenta);
        Assert.Equal("5678", request.TransferenciaBancaria.Ultimos4Digitos);
    }

    #endregion
}
