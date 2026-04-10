namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Periodo de informe y compañía para el cálculo de puntos motor / presupuesto en comisión vendedor
/// (<see cref="IncentivosPuntosConsultaRepositorio"/>).
/// </summary>
internal sealed record ComisionMotorPeriodoCalculo(
    Guid IdCompania,
    DateTime InicioMes,
    DateTime FinExcl,
    DateOnly PrimerDia);
