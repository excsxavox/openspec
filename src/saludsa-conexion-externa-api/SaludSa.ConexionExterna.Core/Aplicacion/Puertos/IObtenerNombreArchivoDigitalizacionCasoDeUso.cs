using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener el nombre de archivo de digitalización desde el servicio externo.
/// </summary>
public interface IObtenerNombreArchivoDigitalizacionCasoDeUso
    : SaludSa.Compartido.Aplicacion.Abstracciones.ICasoDeUso<int, ResultadoObtenerNombreArchivoDigitalizacion>
{
}
