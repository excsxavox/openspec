using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para generar certificados
/// </summary>
public interface IGenerarCertificadoCasoDeUso : ICasoDeUso<GenerarCertificadoRequest, Resultado<GenerarCertificadoResponse>>
{
}

