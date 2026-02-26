using SaludSa.Requerimientos.Core.Aplicacion.Contratos;

namespace SaludSa.Requerimientos.Core.PruebasUnitarias.Aplicacion.Contratos;

/// <summary>
/// Pruebas unitarias para los DTOs y records de <see cref="SolicitudDtos"/> (SolicitudDtos.cs).
/// Verifica que los contratos se puedan instanciar y que las propiedades conserven los valores asignados.
/// </summary>
public class SolicitudDtosPruebasUnitarias
{
    [Fact]
    public void TelefonoContactoDto_InstanciarConPropiedades_DeberiaConservarValores()
    {
        var dto = new TelefonoContactoDto(
            IdCatTipoContacto: "1",
            IdCatCodigoPais: "593",
            NumeroTelefono: "0999999999",
            EsPrincipal: true);

        Assert.Equal("1", dto.IdCatTipoContacto);
        Assert.Equal("593", dto.IdCatCodigoPais);
        Assert.Equal("0999999999", dto.NumeroTelefono);
        Assert.True(dto.EsPrincipal);
    }

    [Fact]
    public void CrearRequerimientoSolicitud_InstanciarConPropiedades_DeberiaConservarValores()
    {
        var telefonos = new List<TelefonoContactoDto>
        {
            new("1", "593", "0999999999", true)
        };
        var solicitud = new CrearRequerimientoSolicitud(
            IdCliente: 123,
            Identificacion: "1306753698",
            IdCatTipoSolicitud: 1,
            IdCatTipoSolicitante: 2,
            ContractId: 456,
            NombreSolicitante: "Juan Pérez",
            RelacionConTitular: "Titular",
            Observacion: "Observación opcional",
            TelefonosContacto: telefonos);

        Assert.Equal(123, solicitud.IdCliente);
        Assert.Equal("1306753698", solicitud.Identificacion);
        Assert.Equal(1, solicitud.IdCatTipoSolicitud);
        Assert.Equal(2, solicitud.IdCatTipoSolicitante);
        Assert.Equal(456, solicitud.ContractId);
        Assert.Equal("Juan Pérez", solicitud.NombreSolicitante);
        Assert.Equal("Titular", solicitud.RelacionConTitular);
        Assert.Equal("Observación opcional", solicitud.Observacion);
        Assert.NotNull(solicitud.TelefonosContacto);
        Assert.Single(solicitud.TelefonosContacto);
        Assert.Equal("0999999999", solicitud.TelefonosContacto[0].NumeroTelefono);
    }

    [Fact]
    public void CrearRequerimientoSolicitud_ConObservacionNull_DeberiaConservarNull()
    {
        var telefonos = new List<TelefonoContactoDto> { new("1", "593", "0999999999", true) };
        var solicitud = new CrearRequerimientoSolicitud(
            1, "1234567890", 1, 2, 100, "Nombre", "Titular", null, telefonos);

        Assert.Null(solicitud.Observacion);
    }

    [Fact]
    public void RequerimientoGeneradoDto_InstanciarConId_DeberiaConservarValor()
    {
        var dto = new RequerimientoGeneradoDto(RequirementFlowEventId: 789);

        Assert.Equal(789, dto.RequirementFlowEventId);
    }

    [Fact]
    public void ObtenerProductosRequerimientoSolicitud_InstanciarConPropiedades_DeberiaConservarValores()
    {
        var idTenant = Guid.NewGuid();
        var solicitud = new ObtenerProductosRequerimientoSolicitud("1306753698", idTenant);

        Assert.Equal("1306753698", solicitud.Identificacion);
        Assert.Equal(idTenant, solicitud.IdTenant);
    }

    [Fact]
    public void ProductoRequerimientoItemDto_InstanciarConPropiedades_DeberiaConservarValores()
    {
        var dto = new ProductoRequerimientoItemDto(
            ProductId: 1,
            ProductName: "Plan Básico",
            ProductGroupId: 10,
            ProductGroupName: "Grupo A",
            PlanId: 5,
            PlanName: "Plan Básico",
            ClientId: 123,
            StartDate: "2024-01-01",
            EndDate: "2025-01-01",
            ContractId: 456,
            CertificateNumber: "CERT-001",
            StateContractName: "Activo");

        Assert.Equal(1, dto.ProductId);
        Assert.Equal("Plan Básico", dto.ProductName);
        Assert.Equal(10, dto.ProductGroupId);
        Assert.Equal("Grupo A", dto.ProductGroupName);
        Assert.Equal(5, dto.PlanId);
        Assert.Equal("Plan Básico", dto.PlanName);
        Assert.Equal(123, dto.ClientId);
        Assert.Equal("2024-01-01", dto.StartDate);
        Assert.Equal("2025-01-01", dto.EndDate);
        Assert.Equal(456, dto.ContractId);
        Assert.Equal("CERT-001", dto.CertificateNumber);
        Assert.Equal("Activo", dto.StateContractName);
    }
}
