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
        ArgumentNullException.ThrowIfNull(datosClienteCore);

        return new DatosClienteInfraestructura
        {
            Nombres = datosClienteCore.Nombres,
            Apellidos = datosClienteCore.Apellidos,
            NombresCompletos = datosClienteCore.NombresCompletos,
            NumeroIdentificacion = datosClienteCore.NumeroIdentificacion,
            TipoIdentificacion = datosClienteCore.TipoIdentificacion,
            TipoIdentificacion2 = datosClienteCore.TipoIdentificacion2,
            FechaNacimiento = datosClienteCore.FechaNacimiento,
            Genero = datosClienteCore.Genero,
            Provincia = datosClienteCore.Provincia
        };
    }

    /// <summary>
    /// Convierte DatosClienteInfraestructura a DatosClienteCore
    /// </summary>
    public static DatosCliente MapearAClienteCore(DatosClienteInfraestructura datosClienteInfraestructura)
    {
        ArgumentNullException.ThrowIfNull(datosClienteInfraestructura);

        return new DatosCliente
        {
            Nombres = datosClienteInfraestructura.Nombres,
            Apellidos = datosClienteInfraestructura.Apellidos,
            NombresCompletos = datosClienteInfraestructura.NombresCompletos,
            NumeroIdentificacion = datosClienteInfraestructura.NumeroIdentificacion,
            TipoIdentificacion = datosClienteInfraestructura.TipoIdentificacion,
            TipoIdentificacion2 = datosClienteInfraestructura.TipoIdentificacion2,
            FechaNacimiento = datosClienteInfraestructura.FechaNacimiento,
            Genero = datosClienteInfraestructura.Genero,
            Provincia = datosClienteInfraestructura.Provincia
        };
    }
}
