using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

/// <summary>
/// Dependencias agrupadas de casos de uso para el controlador de ficha de cliente (reduce parámetros del constructor).
/// </summary>
public class DependenciasFichaClienteCasosDeUso : IDependenciasFichaClienteCasosDeUso
{
    /// <inheritdoc />
    public IConsultarActividadRecienteCasoDeUso ConsultarActividadReciente { get; }

    /// <inheritdoc />
    public IConsultarDatosClientePorSponsorCasoDeUso ConsultarDatosClientePorSponsor { get; }

    /// <inheritdoc />
    public IConsultarProductosClienteCasoDeUso ConsultarProductosCliente { get; }

    /// <inheritdoc />
    public IConsultarInfoClienteCasoDeUso ConsultarInfoCliente { get; }

    /// <inheritdoc />
    public IConsultarClientesListadoCasoDeUso ConsultarClientesListado { get; }

    /// <inheritdoc />
    public IConsultarPagosInstalmentosCasoDeUso ConsultarPagosInstalmentos { get; }

    /// <inheritdoc />
    public IConsultarSponsorsPorClienteCasoDeUso ConsultarSponsorsPorCliente { get; }

    /// <inheritdoc />
    public IObtenerFichaVentaClienteCasoDeUso ObtenerFichaVentaCliente { get; }

    /// <inheritdoc />
    public IObtenerDetalleVentaFichaClienteCasoDeUso ObtenerDetalleVentaFichaCliente { get; }

    /// <inheritdoc />
    public IConsultarContrapartesFichaCasoDeUso ConsultarContrapartesFicha { get; }

    /// <summary>
    /// Inicializa una nueva instancia con los casos de uso de ficha de cliente.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "S107:Methods should not have too many parameters", Justification = "Contenedor de casos de uso del controlador ficha cliente; agrupar en subcontenedores requeriría refactor de la interfaz y consumidores.")]
    public DependenciasFichaClienteCasosDeUso(
        IConsultarActividadRecienteCasoDeUso consultarActividadReciente,
        IConsultarDatosClientePorSponsorCasoDeUso consultarDatosClientePorSponsor,
        IConsultarProductosClienteCasoDeUso consultarProductosCliente,
        IConsultarInfoClienteCasoDeUso consultarInfoCliente,
        IConsultarClientesListadoCasoDeUso consultarClientesListado,
        IConsultarPagosInstalmentosCasoDeUso consultarPagosInstalmentos,
        IConsultarSponsorsPorClienteCasoDeUso consultarSponsorsPorCliente,
        IObtenerFichaVentaClienteCasoDeUso obtenerFichaVentaCliente,
        IObtenerDetalleVentaFichaClienteCasoDeUso obtenerDetalleVentaFichaCliente,
        IConsultarContrapartesFichaCasoDeUso consultarContrapartesFicha)
    {
        ConsultarActividadReciente = consultarActividadReciente ?? throw new ArgumentNullException(nameof(consultarActividadReciente));
        ConsultarDatosClientePorSponsor = consultarDatosClientePorSponsor ?? throw new ArgumentNullException(nameof(consultarDatosClientePorSponsor));
        ConsultarProductosCliente = consultarProductosCliente ?? throw new ArgumentNullException(nameof(consultarProductosCliente));
        ConsultarInfoCliente = consultarInfoCliente ?? throw new ArgumentNullException(nameof(consultarInfoCliente));
        ConsultarClientesListado = consultarClientesListado ?? throw new ArgumentNullException(nameof(consultarClientesListado));
        ConsultarPagosInstalmentos = consultarPagosInstalmentos ?? throw new ArgumentNullException(nameof(consultarPagosInstalmentos));
        ConsultarSponsorsPorCliente = consultarSponsorsPorCliente ?? throw new ArgumentNullException(nameof(consultarSponsorsPorCliente));
        ObtenerFichaVentaCliente = obtenerFichaVentaCliente ?? throw new ArgumentNullException(nameof(obtenerFichaVentaCliente));
        ObtenerDetalleVentaFichaCliente = obtenerDetalleVentaFichaCliente ?? throw new ArgumentNullException(nameof(obtenerDetalleVentaFichaCliente));
        ConsultarContrapartesFicha = consultarContrapartesFicha ?? throw new ArgumentNullException(nameof(consultarContrapartesFicha));
    }
}
