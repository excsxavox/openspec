using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Infraestructura.Constantes;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio para construir el request enriquecido
/// </summary>
public class ConstruccionRequestServicio : IConstruccionRequestServicio
{
    public GenerarCertificadoRequest ConstruirRequestDesdeVenta(DatosRequestEnriquecidoDesdeVenta datos)
    {
        return new GenerarCertificadoRequest(
            idEmpresa: datos.IdEmpresa.HasValue ? (long?)datos.IdEmpresa.Value : null,
            idTipoCliente: datos.IdTipoCliente,
            idPlan: datos.Venta.IdPlan,
            idTipoPago: datos.IdTipoPago,
            NombresCompletos: datos.DatosTitular.NombresCompletos,
            SoloNombres: datos.DatosTitular.Nombres,
            SoloApellidos: datos.DatosTitular.Apellidos,
            NumeroIdentificacion: datos.DatosTitular.NumeroIdentificacion,
            TipoIdentificacion: datos.DatosTitular.TipoIdentificacion,
            TipoIdentificacion2: datos.DatosTitular.TipoIdentificacion2,
            NumeroIdentificacion2: datos.IntervinienteFacturacion?.NumeroIdentificacion,
            FechaNacimiento: datos.DatosTitular.FechaNacimiento,
            NombrePlan: datos.NombrePlan,
            NumeroPoliza: datos.NumeroPoliza,
            PrecioMensual: datos.Venta.Monto,
            HtmlCoberturas: null,
            TipoCuenta: datos.TipoCuenta,
            NumeroCuenta: datos.NumeroCuenta,
            DirectorioBase: null,
            EstadoVentaCodigo: datos.Venta.IdCatEstado,
            NumeroCertificado: datos.NumeroCertificado,
            IdVentas: datos.Request.IdVentas,
            IdGeneradoPorUsuario: datos.IdGeneradoPorUsuario);
    }

    public GenerarCertificadoRequest ConstruirRequestConRegistro(DatosRequestEnriquecidoConRegistro datos)
    {
        var numeroPoliza = datos.IdContratoAffinity?.ToString();

        return new GenerarCertificadoRequest(
            idEmpresa: datos.IdEmpresa,
            idTipoCliente: datos.DatosRegistro.IdTipoCliente,
            idPlan: datos.Venta.IdPlan,
            idTipoPago: datos.DatosRegistro.IdTipoPago,
            NombresCompletos: datos.DatosRegistro.DatosTitular.NombresCompletos,
            SoloNombres: datos.DatosRegistro.DatosTitular.Nombres,
            SoloApellidos: datos.DatosRegistro.DatosTitular.Apellidos,
            NumeroIdentificacion: datos.DatosRegistro.DatosTitular.NumeroIdentificacion,
            TipoIdentificacion: datos.DatosRegistro.DatosTitular.TipoIdentificacion,
            TipoIdentificacion2: datos.DatosRegistro.DatosTitular.TipoIdentificacion2,
            NumeroIdentificacion2: datos.DatosRegistro.IntervinienteFacturacion?.NumeroIdentificacion,
            FechaNacimiento: datos.DatosRegistro.DatosTitular.FechaNacimiento,
            NombrePlan: datos.PlanNombre,
            NumeroPoliza: numeroPoliza,
            PrecioMensual: datos.Venta.Monto,
            HtmlCoberturas: null,
            TipoCuenta: datos.DatosRegistro.TipoCuentaValor,
            NumeroCuenta: datos.DatosRegistro.NumeroCuentaValor,
            DirectorioBase: null,
            EstadoVentaCodigo: datos.Venta.IdCatEstado,
            NumeroCertificado: datos.NumeroCertificado,
            IdVentas: datos.Request.IdVentas,
            IdGeneradoPorUsuario: datos.IdUsuario,
            IdContratoAffinity: datos.IdContratoAffinity.HasValue && datos.IdContratoAffinity.Value <= int.MaxValue && datos.IdContratoAffinity.Value >= int.MinValue 
                ? (int?)datos.IdContratoAffinity.Value 
                : null);
    }

    public object ConstruirRequestRegistrarPersona(DatosRequestRegistrarPersona datos)
    {
        var direccion = datos.IntervinienteTitular.Direccion ?? string.Empty;

        return new
        {
            codigoIdentificacion = datos.DatosTitular.TipoIdentificacion ?? "CED",
            identificacion = datos.DatosTitular.NumeroIdentificacion ?? string.Empty,
            nombre = datos.DatosTitular.Nombres ?? string.Empty,
            apellido = datos.DatosTitular.Apellidos ?? string.Empty,
            generoId = datos.GeneroId,
            fechaNacimiento = datos.DatosTitular.FechaNacimiento!.Value.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            provinciaId = datos.DatosUbicacion.ProvinciaId,
            vendedorId = datos.DatosVendedorZona.VendedorId,
            zonificacionId = datos.DatosVendedorZona.ZonificacionId,
            ciudadId = datos.DatosUbicacion.CiudadId,
            direccion = direccion,
            telefono = datos.DatosContacto.Telefono,
            tipoTelefonoAcronimo = datos.DatosContacto.TipoTelefonoAcronimo,
            email = datos.DatosContacto.Email,
            detallePlanId = datos.IdPlan,
            tipoCuentaId = datos.DatosMetodoPago.TipoCuentaId,
            numeroCuenta = datos.DatosMetodoPago.NumeroCuenta,
            aceptacionDigital = true,
            titular = (object?)null
        };
    }

    public object ConstruirRequestRegistrarPropiedad(DatosRequestRegistrarPropiedad datos)
    {
        var sucursal = new
        {
            ciudadId = datos.CiudadIdAffinity,
            direccion = datos.Direccion,
            porcentajeContenido = datos.TieneCoberturaContenido ? (decimal?)100 : null,
            porcentajeEstructura = datos.TieneCoberturaEstructura ? (decimal?)100 : null,
            callePrincipal = !string.IsNullOrWhiteSpace(datos.Inmueble.CallePrincipal) ? datos.Inmueble.CallePrincipal : null,
            calleSecundaria = !string.IsNullOrWhiteSpace(datos.Inmueble.CalleSecundaria) ? datos.Inmueble.CalleSecundaria : null,
            sector = !string.IsNullOrWhiteSpace(datos.Inmueble.Sector) ? datos.Inmueble.Sector : null,
            numeracion = !string.IsNullOrWhiteSpace(datos.Inmueble.NumeroCasa) ? datos.Inmueble.NumeroCasa : null,
            informacionAdicional = ConstruirInformacionAdicionalInmueble(datos.Inmueble),
            // Materiales de estructura hardcodeados por ahora
            materialesEstructura = MaterialesEstructuraAffinity.MaterialesPorDefecto
        };

        return new
        {
            codigoIdentificacion = datos.CodigoIdentificacion,
            identificacion = datos.DatosTitular.NumeroIdentificacion ?? string.Empty,
            nombre = datos.DatosTitular.Nombres ?? string.Empty,
            apellido = datos.DatosTitular.Apellidos ?? string.Empty,
            fechaNacimiento = datos.DatosTitular.FechaNacimiento?.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            vendedorId = datos.VendedorIdAffinity,
            detallePlanId = datos.Venta.IdPlan,
            provinciaId = datos.ProvinciaIdAffinity,
            ciudadId = datos.CiudadIdAffinity,
            tipoCuentaId = datos.TipoCuentaIdAffinity,
            numeroCuenta = datos.NumeroCuenta ?? ValoresAdicionales.NumeroCuentaFallback,
            tieneCoberturaContenido = datos.TieneCoberturaContenido,
            tieneCoberturaEstructura = datos.TieneCoberturaEstructura,
            estructuraId = datos.EstructuraIdValor,
            nombreNegocio = datos.NombreNegocioValor ?? string.Empty, // Asegurar que business_name siempre esté presente
            direccion = datos.Direccion, // Dirección completa construida desde inmueble
            email = datos.Email,
            cuentaOnlineId = (int?)1, // account_online_id: Siempre usar 1 por ahora
            anoConstruccion = datos.Inmueble.AnioConstruccion?.ToString(),
            numeroPisos = datos.Inmueble.NumeroPisos,
            telefono = datos.Telefono,
            tipoTelefonoId = datos.TipoTelefonoId,
            callesPrincipales = !string.IsNullOrWhiteSpace(datos.Inmueble.CallePrincipal) ? datos.Inmueble.CallePrincipal : null,
            numeracion = !string.IsNullOrWhiteSpace(datos.Inmueble.NumeroCasa) ? datos.Inmueble.NumeroCasa : null,
            facturacion = datos.DatosFacturacion != null ? new
            {
                codigoIdentificacion = datos.DatosFacturacion.CodigoIdentificacion,
                identificacion = datos.DatosFacturacion.Identificacion,
                nombre = datos.DatosFacturacion.Nombre,
                apellido = datos.DatosFacturacion.Apellido,
                ciudadId = datos.DatosFacturacion.CiudadIdAffinity,
                direccion = datos.DatosFacturacion.Direccion,
                email = datos.DatosFacturacion.Email,
                provinciaTelefonoId = datos.DatosFacturacion.ProvinciaTelefonoIdAffinity,
                telefono = datos.DatosFacturacion.Telefono
            } : (object?)null,
            sucursales = new[] { sucursal }
        };
    }

    private static string? ConstruirInformacionAdicionalInmueble(Inmueble inmueble)
    {
        var partes = new List<string>();

        if (!string.IsNullOrWhiteSpace(inmueble.NombreConjunto))
        {
            partes.Add($"Conjunto: {inmueble.NombreConjunto.Trim()}");
        }

        if (!string.IsNullOrWhiteSpace(inmueble.NumeroManzana))
        {
            partes.Add($"Manzana: {inmueble.NumeroManzana.Trim()}");
        }

        if (inmueble.DistanciaMarMetros.HasValue)
        {
            partes.Add($"Distancia al mar: {inmueble.DistanciaMarMetros.Value} metros");
        }

        if (inmueble.EsRegionInsular == true)
        {
            partes.Add("Región Insular");
        }

        if (inmueble.EsZonaUrbana.HasValue)
        {
            partes.Add(inmueble.EsZonaUrbana.Value ? "Zona Urbana" : "Zona Rural");
        }

        if (!string.IsNullOrWhiteSpace(inmueble.Observaciones))
        {
            partes.Add($"Observaciones: {inmueble.Observaciones.Trim()}");
        }

        if (!string.IsNullOrWhiteSpace(inmueble.DetalleEstructura))
        {
            partes.Add($"Detalle Estructura: {inmueble.DetalleEstructura.Trim()}");
        }

        return partes.Count > 0 ? string.Join("; ", partes) : null;
    }
}
