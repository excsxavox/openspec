using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using DatosClienteInfraestructura = SaludSa.Ventas.Infraestructura.Servicios.Datos.DatosCliente;

namespace SaludSa.Ventas.Infraestructura.Servicios.Helpers;

/// <summary>
/// Helper para mapear entre DatosClienteCore y DatosClienteInfraestructura
/// Elimina duplicación de código entre servicios
/// </summary>
internal static class DatosClienteMapperHelper
{
    /// <summary>
    /// Convierte DatosClienteCore a DatosClienteInfraestructura
    /// </summary>
    public static DatosClienteInfraestructura MapearAClienteInfraestructura(DatosCliente datosClienteCore)
    {
        if (datosClienteCore == null)
        {
            throw new ArgumentNullException(nameof(datosClienteCore));
        }

        return new DatosClienteInfraestructura
        {
            Nombres = datosClienteCore.Nombres,
            Apellidos = datosClienteCore.Apellidos,
            NombresCompletos = datosClienteCore.NombresCompletos,
            NumeroIdentificacion = datosClienteCore.NumeroIdentificacion,
            TipoIdentificacion = datosClienteCore.TipoIdentificacion,
            TipoIdentificacion2 = datosClienteCore.TipoIdentificacion2,
            FechaNacimiento = datosClienteCore.FechaNacimiento
        };
    }

    /// <summary>
    /// Convierte DatosClienteInfraestructura a DatosClienteCore
    /// </summary>
    public static DatosCliente MapearAClienteCore(DatosClienteInfraestructura datosClienteInfraestructura)
    {
        if (datosClienteInfraestructura == null)
        {
            throw new ArgumentNullException(nameof(datosClienteInfraestructura));
        }

        return new DatosCliente
        {
            Nombres = datosClienteInfraestructura.Nombres,
            Apellidos = datosClienteInfraestructura.Apellidos,
            NombresCompletos = datosClienteInfraestructura.NombresCompletos,
            NumeroIdentificacion = datosClienteInfraestructura.NumeroIdentificacion,
            TipoIdentificacion = datosClienteInfraestructura.TipoIdentificacion,
            TipoIdentificacion2 = datosClienteInfraestructura.TipoIdentificacion2,
            FechaNacimiento = datosClienteInfraestructura.FechaNacimiento
        };
    }
}
