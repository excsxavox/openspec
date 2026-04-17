using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.Servicios.Incentivos;

/// <summary>
/// Resultado de la orquestación de consulta incentivos mis ventas: DTO de respuesta y salida cruda por agencia (para adjuntar detalle opcional).
/// </summary>
/// <param name="Respuesta">Cuerpo alineado a la API.</param>
/// <param name="SalidaIncentivosPorAgencia">Salida del caso de uso por agencia antes del mapeo a mis ventas.</param>
public sealed record ConsultaIncentivoMisVentasResultadoOrquestacion(
    IncentivosMisVentasConsultarRespuestaDto Respuesta,
    ConsultarIncentivosPorAgenciaConsultaSalidaDto SalidaIncentivosPorAgencia);
