using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Resuelve el <c>IdCompania</c> persistido en <c>Ventas</c> a partir de la solicitud de incentivos por agencia.
/// Los campos <c>IdCompania</c> y <c>CompaniaId</c> (GUID válido) se usan tal cual, alineados con la columna de base de datos.
/// Para <c>IdTenant</c> (GUID o IdAffinity) e <c>IdAffinity</c> numérico se usa gRPC Usuarios (<c>ObtenerIdAffinityPorCompania</c>, <c>ObtenerIdTenantPorIdAffinity</c>).
/// </summary>
public static class IncentivosPorAgenciaIdCompaniaConsultaResolutor
{
    private const string OrigenCampoIdTenant = "IdTenant";
    private const string OrigenCampoIdAffinity = "IdAffinity";
    private const string OrigenCampoIdCompania = "IdCompania";
    private const string OrigenCampoCompaniaId = "CompaniaId";

    /// <summary>
    /// Obtiene el identificador alineado con <c>Ventas.IdCompania</c>.
    /// Prioridad: <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.IdCompania"/> y <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.CompaniaId"/> (GUID directo),
    /// luego <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.IdTenant"/> (GUID o IdAffinity numérico en el mismo campo), y por último <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.IdAffinity"/> si viene informado.
    /// </summary>
    public static async Task<(bool TieneCompania, Guid IdCompania, DiagnosticoResolucionSponsorConsultaVentasDto? DiagnosticoResolucion)>
        ResolverIdCompaniaParaConsultaVentasAsync(
            ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
            IServicioUsuarios servicioUsuarios,
            CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        ArgumentNullException.ThrowIfNull(servicioUsuarios);

        if (IntentarGuidNoVacio(solicitud.IdCompania, out var idCompaniaDirecto))
        {
            return (true, idCompaniaDirecto, CrearDiagnosticoIdCompaniaDirecto(OrigenCampoIdCompania));
        }

        if (IntentarGuidNoVacio(solicitud.CompaniaId, out var companiaIdDirecto))
        {
            return (true, companiaIdDirecto, CrearDiagnosticoIdCompaniaDirecto(OrigenCampoCompaniaId));
        }

        if (!string.IsNullOrWhiteSpace(solicitud.IdTenant))
        {
            var idTenantTexto = solicitud.IdTenant.AsSpan().Trim();
            if (Guid.TryParse(idTenantTexto, out var guidTenant) && guidTenant != Guid.Empty)
            {
                var resultado = await ResolverGuidRecibidoHaciaIdTenantVentasAsync(
                        guidTenant,
                        OrigenCampoIdTenant,
                        servicioUsuarios,
                        cancellationToken)
                    .ConfigureAwait(false);
                return (resultado.TieneCompania, resultado.IdCompania, resultado.DiagnosticoResolucion);
            }

            if (int.TryParse(idTenantTexto, out var affinityTenant) && affinityTenant > 0)
            {
                return await ResolverPorIdAffinityNumericoAsync(
                        affinityTenant,
                        OrigenCampoIdTenant,
                        servicioUsuarios,
                        cancellationToken)
                    .ConfigureAwait(false);
            }
        }

        if (!string.IsNullOrWhiteSpace(solicitud.IdAffinity)
            && int.TryParse(solicitud.IdAffinity.AsSpan().Trim(), out var affinityCampo) && affinityCampo > 0)
        {
            return await ResolverPorIdAffinityNumericoAsync(
                    affinityCampo,
                    OrigenCampoIdAffinity,
                    servicioUsuarios,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        return (false, Guid.Empty, null);
    }

    private static DiagnosticoResolucionSponsorConsultaVentasDto CrearDiagnosticoIdCompaniaDirecto(string origenIdentificadorSponsor)
    {
        return new DiagnosticoResolucionSponsorConsultaVentasDto
        {
            OrigenIdentificadorSponsor = origenIdentificadorSponsor,
            GuidEnviadoUsuariosObtenerIdAffinityPorCompania = null,
            UsuariosEncontroNegocio = false,
            SeRechazoPorFaltaDeMapeoTenantUsuarios = false,
            EsIdCompaniaPersistidoVentasDirecto = true
        };
    }

    private static async Task<(bool TieneCompania, Guid IdCompania, DiagnosticoResolucionSponsorConsultaVentasDto? DiagnosticoResolucion)>
        ResolverPorIdAffinityNumericoAsync(
            int idAffinity,
            string origenIdentificadorSponsor,
            IServicioUsuarios servicioUsuarios,
            CancellationToken cancellationToken)
    {
        var (encontrado, idTenant) = await servicioUsuarios
            .ObtenerIdTenantPorIdAffinityAsync(idAffinity, cancellationToken)
            .ConfigureAwait(false);

        var diagnostico = new DiagnosticoResolucionSponsorConsultaVentasDto
        {
            OrigenIdentificadorSponsor = origenIdentificadorSponsor,
            GuidEnviadoUsuariosObtenerIdAffinityPorCompania = null,
            UsuariosEncontroNegocio = encontrado,
            SeRechazoPorFaltaDeMapeoTenantUsuarios = !encontrado || !idTenant.HasValue || idTenant.Value == Guid.Empty
        };

        if (encontrado && idTenant.HasValue && idTenant.Value != Guid.Empty)
        {
            return (true, idTenant.Value, diagnostico);
        }

        return (false, Guid.Empty, diagnostico);
    }

    private static async Task<(bool TieneCompania, Guid IdCompania, DiagnosticoResolucionSponsorConsultaVentasDto DiagnosticoResolucion)>
        ResolverGuidRecibidoHaciaIdTenantVentasAsync(
            Guid guidRecibido,
            string origenIdentificadorSponsor,
            IServicioUsuarios servicioUsuarios,
            CancellationToken cancellationToken)
    {
        var diagnostico = new DiagnosticoResolucionSponsorConsultaVentasDto
        {
            OrigenIdentificadorSponsor = origenIdentificadorSponsor,
            GuidEnviadoUsuariosObtenerIdAffinityPorCompania = guidRecibido
        };

        var (idAffinity, encontrado, idTenantDirecto) = await servicioUsuarios
            .ObtenerIdAffinityPorCompaniaAsync(guidRecibido, cancellationToken)
            .ConfigureAwait(false);

        diagnostico.UsuariosEncontroNegocio = encontrado;

        if (encontrado && idTenantDirecto.HasValue && idTenantDirecto.Value != Guid.Empty)
        {
            diagnostico.SeRechazoPorFaltaDeMapeoTenantUsuarios = false;
            return (true, idTenantDirecto.Value, diagnostico);
        }

        if (encontrado && idAffinity.HasValue && idAffinity.Value > 0)
        {
            var (okTenant, idTenant) = await servicioUsuarios
                .ObtenerIdTenantPorIdAffinityAsync(idAffinity.Value, cancellationToken)
                .ConfigureAwait(false);

            if (okTenant && idTenant.HasValue && idTenant.Value != Guid.Empty)
            {
                diagnostico.SeRechazoPorFaltaDeMapeoTenantUsuarios = false;
                return (true, idTenant.Value, diagnostico);
            }
        }

        diagnostico.SeRechazoPorFaltaDeMapeoTenantUsuarios = true;
        return (false, Guid.Empty, diagnostico);
    }

    private static bool IntentarGuidNoVacio(string? texto, out Guid guid)
    {
        guid = Guid.Empty;
        return !string.IsNullOrWhiteSpace(texto)
            && Guid.TryParse(texto.AsSpan().Trim(), out guid)
            && guid != Guid.Empty;
    }
}
