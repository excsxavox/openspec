using System.Globalization;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar pagos e instalmentos por IdContratoAffinity (API externa).
/// </summary>
public class ConsultarPagosInstalmentosCasoDeUso : IConsultarPagosInstalmentosCasoDeUso
{
    private const string FormatoFechaDdMmYyyy = "dd-MM-yyyy";
    private const string ClaveLogIdContrato = "IdContratoAffinity";
    private const string ClaveLogMensaje = "Mensaje";

    private readonly IServicioPagosInstalmentos _servicioPagosInstalmentos;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia del caso de uso.
    /// </summary>
    public ConsultarPagosInstalmentosCasoDeUso(
        IServicioPagosInstalmentos servicioPagosInstalmentos,
        ILoggerPort loggerEventGrid)
    {
        _servicioPagosInstalmentos = servicioPagosInstalmentos ?? throw new ArgumentNullException(nameof(servicioPagosInstalmentos));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<ConsultarPagosInstalmentosResponse> EjecutarAsync(
        ConsultarPagosInstalmentosRequest request,
        CancellationToken cancellationToken = default)
    {
        var idContrato = request.IdContratoAffinity.ToString();
        try
        {
            _loggerEventGrid.Info(
                "Consultando pagos e instalmentos en API externa",
                new Dictionary<string, string>
                {
                    { ClaveLogIdContrato, idContrato }
                });

            var pagosExternos = await _servicioPagosInstalmentos.ObtenerPagosInstalmentosAsync(
                idContrato,
                cancellationToken);

            if (pagosExternos == null)
            {
                _loggerEventGrid.Warning(
                    "API externa no devolvió datos de pagos",
                    new Dictionary<string, string>
                    {
                        { ClaveLogIdContrato, idContrato }
                    });
                return new ConsultarPagosInstalmentosResponse(Pagos: null);
            }

            var pagos = new PagosInstalmentosDto
            {
                Total = pagosExternos.Total,
                TotalPaid = pagosExternos.TotalPaid,
                TotalCreditNote = pagosExternos.TotalCreditNote,
                Installments = pagosExternos.Installments.Select(i => new InstalmentoDto
                {
                    PaymentInstallmentId = i.PaymentInstallmentId,
                    ContractId = i.ContractId,
                    PaymentInstallmentNumber = i.PaymentInstallmentNumber,
                    DateToPay = ParsearFecha(i.DateToPay),
                    CreatedDate = ParsearFecha(i.CreatedDate),
                    DatePaid = ParsearFecha(i.DatePaid),
                    InstallmentAmount = i.InstallmentAmount,
                    InstallmentStatusName = i.InstallmentStatusName ?? string.Empty
                }).ToList()
            };

            return new ConsultarPagosInstalmentosResponse(pagos);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener pagos e instalmentos desde API externa",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdContrato, idContrato },
                    { ClaveLogMensaje, ex.Message }
                });
            return new ConsultarPagosInstalmentosResponse(Pagos: null);
        }
    }

    /// <summary>
    /// Parsea una fecha en formato ISO 8601 o "dd-MM-yyyy" / "dd/MM/yyyy".
    /// </summary>
    private static DateTime? ParsearFecha(string? fechaString)
    {
        if (string.IsNullOrWhiteSpace(fechaString))
        {
            return null;
        }

        if (DateTime.TryParse(fechaString, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var isoDate))
        {
            return isoDate;
        }

        if (DateTime.TryParseExact(fechaString, FormatoFechaDdMmYyyy, CultureInfo.InvariantCulture, DateTimeStyles.None, out var formattedDate))
        {
            return formattedDate;
        }

        if (DateTime.TryParseExact(fechaString, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var formattedDate2))
        {
            return formattedDate2;
        }

        return null;
    }
}
