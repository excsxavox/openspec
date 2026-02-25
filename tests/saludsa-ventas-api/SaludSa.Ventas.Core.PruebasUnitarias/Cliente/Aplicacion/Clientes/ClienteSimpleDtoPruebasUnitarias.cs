using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Cliente.Aplicacion.Clientes;

/// <summary>
/// Pruebas unitarias para ClienteSimpleDto.
/// </summary>
public class ClienteSimpleDtoPruebasUnitarias
{
    [Fact]
    public void Constructor_ConValoresValidos_DeberiaCrearDtoCorrectamente()
    {
        var idClientes = Guid.NewGuid();
        var nombreCompleto = "Juan Perez";
        var numeroIdentificacion = "1234567890";

        var dto = new ClienteSimpleDto(
            IdClientes: idClientes,
            NombreCompleto: nombreCompleto,
            NumeroIdentificacion: numeroIdentificacion);

        Assert.Equal(idClientes, dto.IdClientes);
        Assert.Equal(nombreCompleto, dto.NombreCompleto);
        Assert.Equal(numeroIdentificacion, dto.NumeroIdentificacion);
    }

    [Fact]
    public void Constructor_ConNumeroIdentificacionNull_DeberiaPermitir()
    {
        var idClientes = Guid.NewGuid();
        var nombreCompleto = "Empresa Test S.A.";

        var dto = new ClienteSimpleDto(
            IdClientes: idClientes,
            NombreCompleto: nombreCompleto,
            NumeroIdentificacion: null);

        Assert.Equal(idClientes, dto.IdClientes);
        Assert.Equal(nombreCompleto, dto.NombreCompleto);
        Assert.Null(dto.NumeroIdentificacion);
    }

    [Fact]
    public void Igualdad_ConMismosValores_DeberiaSerIgual()
    {
        var idClientes = Guid.NewGuid();
        var nombreCompleto = "Juan Perez";
        var numeroIdentificacion = "1234567890";

        var dto1 = new ClienteSimpleDto(idClientes, nombreCompleto, numeroIdentificacion);
        var dto2 = new ClienteSimpleDto(idClientes, nombreCompleto, numeroIdentificacion);

        Assert.Equal(dto1, dto2);
        Assert.True(dto1 == dto2);
        Assert.False(dto1 != dto2);
    }
}
