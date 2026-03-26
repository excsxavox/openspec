namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Respuesta del endpoint ficha/pagos/{idVenta}: pagos e instalmentos más dependientes del contrato (API dependents).
/// </summary>
/// <param name="Pagos">Datos de pagos e instalmentos; null si no hay datos o hay error.</param>
/// <param name="Dependientes">Lista de dependientes del contrato (GET api/dependents/{idContratoAffinity}); vacía si no hay datos o hay error.</param>
public record FichaPagosPorVentaResponse(
    PagosInstalmentosDto? Pagos,
    List<DependienteDto> Dependientes);
