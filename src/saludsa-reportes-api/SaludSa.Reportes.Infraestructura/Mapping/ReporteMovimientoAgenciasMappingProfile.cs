using AutoMapper;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Helpers;
using System.Text.RegularExpressions;

namespace Reportes.Infraestructura.Mapping;

/// <summary>
/// Perfil de AutoMapper para Reporte de Movimiento de Agencias
/// Configura el mapeo automático de MovimientoAgencia a ReporteMovimientoAgenciasItemDto
/// </summary>
public partial class ReporteMovimientoAgenciasMappingProfile : Profile
{
    [GeneratedRegex(@"^\d+\s+")]
    private static partial Regex CodigosNumericosRegex();

    public ReporteMovimientoAgenciasMappingProfile()
    {
        CreateMap<MovimientoAgencia, ReporteMovimientoAgenciasItemDto>()
            .ForMember(dest => dest.CamposDinamicos, opt => opt.Ignore())
            .AfterMap((src, dest, context) =>
            {
                dest.Perfil = src.Perfil;
                dest.IdentificacionVendedor = src.IdentificacionVendedor;
                dest.NombreVendedor = src.NombreVendedor;
                var camposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(src.DescripcionJson, null);
                var zonificacion = DescripcionJsonHelper.ExtraerZonificacion(camposDinamicos);

                // Normalizar Agencia (ej: "650 AG.GRANADOS" -> "GRANADOS")
                string agenciaRaw = !string.IsNullOrWhiteSpace(zonificacion.Agencia) ? zonificacion.Agencia : src.NombreAgencia ?? "";
                string agenciaValue = NormalizarNombreAgencia(agenciaRaw);

                // Normalizar Zona (ej: "ZONA QUITO" -> "QUITO")
                string zonaRaw = zonificacion.Zona ?? "";
                string zonaValue = NormalizarNombreZona(zonaRaw);

                var sucursalValue = string.IsNullOrWhiteSpace(agenciaValue) && string.IsNullOrWhiteSpace(zonaValue)
                    ? ""
                    : $"AG {agenciaValue} {zonaValue}".Trim().Replace("  ", " ").ToUpper();

                dest.Sucursal = sucursalValue;
                dest.NombreAgencia = sucursalValue;

                var (prmFechaIni, prmFechaFin) = ObtenerParametrosConsulta(context);

                if (src.FechaEntrada.HasValue)
                {
                    MapearFechasYCalculos(src, dest, prmFechaIni, prmFechaFin);
                }
                else
                {
                    dest.DiasEnSucursal = null;
                    dest.FechasEnSucursal = null;
                }

                if (!string.IsNullOrWhiteSpace(src.DescripcionJson))
                {
                    dest.CamposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(src.DescripcionJson, null);
                }
            });
    }

    private static (DateTime? FechaIni, DateTime FechaFin) ObtenerParametrosConsulta(ResolutionContext context)
    {
        DateTime? prmFechaIni = null;
        DateTime prmFechaFin = DateTime.Now;

        if (context.TryGetItems(out var items))
        {
            if (items.TryGetValue("FechaDesde", out var fDesdeObj) && fDesdeObj is DateTime fDesde)
                prmFechaIni = fDesde;

            if (items.TryGetValue("FechaHasta", out var fHastaObj) && fHastaObj is DateTime fHasta)
                prmFechaFin = fHasta;
        }

        return (prmFechaIni, prmFechaFin);
    }

    private static void MapearFechasYCalculos(MovimientoAgencia src, ReporteMovimientoAgenciasItemDto dest, DateTime? prmFechaIni, DateTime prmFechaFin)
    {
        // El check src.FechaEntrada.HasValue se asume realizado antes de llamar a este método
        var fechaEntrada = src.FechaEntrada!.Value;
        
        var fechaEntradaEfectiva = (prmFechaIni.HasValue && fechaEntrada < prmFechaIni.Value)
            ? prmFechaIni.Value
            : fechaEntrada;

        var fechaNull = new DateTime(1900, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        bool esActualidad = !src.FechaSalida.HasValue || src.FechaSalida.Value <= fechaNull;

        DateTime fechaSalidaEfectiva;
        if (esActualidad)
        {
            fechaSalidaEfectiva = DateTime.Now.Date < prmFechaFin.Date ? DateTime.Now.Date : prmFechaFin.Date;
        }
        else
        {
            fechaSalidaEfectiva = src.FechaSalida!.Value > prmFechaFin ? prmFechaFin.Date : src.FechaSalida.Value;
        }

        var dias = (int)(fechaSalidaEfectiva.Date - fechaEntradaEfectiva.Date).TotalDays + 1;
        dest.DiasEnSucursal = (dias < 0) ? "0" : dias.ToString();

        dest.FechasEnSucursal = $"Del: {fechaEntradaEfectiva:dd/MM/yyyy} al: {fechaSalidaEfectiva:dd/MM/yyyy}";
    }

    private static string NormalizarNombreAgencia(string? agencia)
    {
        if (string.IsNullOrWhiteSpace(agencia)) return "";
        string val = agencia.ToUpper();

        // Quitar prefijos comunes
        if (val.Contains("AG.")) val = val.Substring(val.IndexOf("AG.") + 3);
        else if (val.Contains("AGENCIA ")) val = val.Substring(val.IndexOf("AGENCIA ") + 8);

        // Quitar códigos numéricos al inicio si existen
        return CodigosNumericosRegex().Replace(val, "").Trim();
    }

    private static string NormalizarNombreZona(string? zona)
    {
        if (string.IsNullOrWhiteSpace(zona)) return "";
        string val = zona.ToUpper();

        // Quitar prefijo "ZONA "
        if (val.StartsWith("ZONA ")) val = val.Substring(5);

        return val.Trim();
    }
}
