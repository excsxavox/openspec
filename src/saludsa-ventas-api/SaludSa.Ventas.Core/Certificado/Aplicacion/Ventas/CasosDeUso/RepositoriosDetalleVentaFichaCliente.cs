using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Repositorios agrupados para <see cref="ObtenerDetalleVentaFichaClienteCasoDeUso"/> (reduce el número de parámetros del constructor).
/// </summary>
/// <param name="VentaRepositorio">Repositorio de ventas del certificado.</param>
/// <param name="InmuebleRepositorio">Repositorio de inmuebles.</param>
/// <param name="ClienteRepositorio">Repositorio de clientes.</param>
/// <param name="IntervinienteRepositorio">Repositorio de intervinientes.</param>
/// <param name="ContactoRepositorio">Repositorio de contactos.</param>
public sealed record RepositoriosDetalleVentaFichaCliente(
    IVentaRepositorio VentaRepositorio,
    IInmuebleRepositorio InmuebleRepositorio,
    IClienteRepositorio ClienteRepositorio,
    IIntervinienteRepositorio IntervinienteRepositorio,
    IContactoRepositorio ContactoRepositorio);
