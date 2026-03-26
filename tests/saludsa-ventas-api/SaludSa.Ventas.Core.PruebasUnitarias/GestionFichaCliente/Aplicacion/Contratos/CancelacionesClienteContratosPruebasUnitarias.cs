using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.PruebasUnitarias.GestionFichaCliente.Aplicacion.Contratos;

/// <summary>
/// Pruebas unitarias para los contratos (DTOs) de cancelaciones de cliente.
/// </summary>
public class CancelacionesClienteContratosPruebasUnitarias
{
    [Fact]
    public void ConsultarCancelacionesClienteRequest_DeberiaInicializarIdCliente()
    {
        var id = Guid.NewGuid();
        var request = new ConsultarCancelacionesClienteRequest(id);
        Assert.Equal(id, request.IdCliente);
    }

    [Fact]
    public void ConsultarCancelacionesClienteResponse_DeberiaInicializarListaDeCancelaciones()
    {
        var response = new ConsultarCancelacionesClienteResponse([]);
        Assert.NotNull(response.Cancelaciones);
        Assert.Empty(response.Cancelaciones);
    }

    [Fact]
    public void CancelacionClienteDto_DeberiaInicializarTodasLasPropiedades()
    {
        var id = Guid.NewGuid();
        var idCliente = Guid.NewGuid();
        var fecha = DateTime.UtcNow;
        var dto = new CancelacionClienteDto(id, idCliente, "POL-001", "Motivo", fecha);

        Assert.Equal(id, dto.Id);
        Assert.Equal(idCliente, dto.IdCliente);
        Assert.Equal("POL-001", dto.NumeroPoliza);
        Assert.Equal("Motivo", dto.Motivo);
        Assert.Equal(fecha, dto.FechaCancelacion);
    }

    [Fact]
    public void CancelacionClienteDto_ConPropiedadesOpcionalesNull_DeberiaPermitirValoresNull()
    {
        var id = Guid.NewGuid();
        var dto = new CancelacionClienteDto(id, id, null, null, null);
        Assert.Null(dto.NumeroPoliza);
        Assert.Null(dto.Motivo);
        Assert.Null(dto.FechaCancelacion);
    }
}
