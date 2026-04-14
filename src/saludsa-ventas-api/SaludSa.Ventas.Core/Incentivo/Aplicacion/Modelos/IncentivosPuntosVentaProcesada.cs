using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Modelos;

/// <summary>
/// Venta con rubros de puntos calculados y bandera de digitalización para un mes de informe.
/// </summary>
public sealed record IncentivosPuntosVentaProcesada(
    Venta Venta,
    VentaRealizadaPuntosDto Dto,
    bool Digitalizada,
    DateTime PrimerDiaMes);
