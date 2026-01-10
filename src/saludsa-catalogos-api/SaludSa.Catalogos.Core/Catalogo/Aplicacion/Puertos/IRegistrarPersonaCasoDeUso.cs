using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Abstracciones;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para registrar una persona/venta en Affinity
/// </summary>
public interface IRegistrarPersonaCasoDeUso : ICasoDeUso<RegistrarPersonaRequest, RegistrarPersonaResultado>
{
}

