using System.Linq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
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
    /// <summary>
    /// Valor enviado a Affinity cuando no hay teléfono (celular, casa ni oficina). Affinity rechaza cadena vacía con error Internal.
    /// </summary>
    private const string TelefonoVacioAffinity = "0";

    /// <summary>
    /// Devuelve el teléfono a enviar a Affinity: el valor real o "0" si está vacío (Affinity no acepta cadena vacía).
    /// </summary>
    private static string NormalizarTelefonoParaAffinity(string? telefono) =>
        string.IsNullOrWhiteSpace(telefono) ? TelefonoVacioAffinity : telefono.Trim();

    /// <summary>
    /// Construye el request para generar certificado a partir de los datos enriquecidos de una venta (sin registro previo en Affinity)
    /// </summary>
    /// <param name="datos">Datos de la venta, titular, contratante, intervinientes y ubicación</param>
    /// <returns>Request listo para el generador de certificado</returns>
    public GenerarCertificadoRequest ConstruirRequestDesdeVenta(DatosRequestEnriquecidoDesdeVenta datos)
    {
        // Determinar qué datos usar para el solicitante (contratante)
        // Si contratante != titular, usar datos del contratante; si no, usar datos del titular
        bool contratanteDiferenteTitular = datos.IdTipoCliente == ValoresAdicionales.IdTipoClienteContratanteTitularDiferentes;
        var datosSolicitante = datos.DatosContratante ?? datos.DatosTitular;
        
        // Determinar si es bienes (cuando DatosContratante está presente y es diferente del titular)
        // Para bienes: solicitante = contratante, asegurado = representante legal
        bool esBienes = datos.DatosContratante != null && datos.DatosContratante != datos.DatosTitular;
        
        // Usar datos adicionales del asegurado y solicitante tal como vienen desde el caso de uso
        // No usar fallbacks - los datos deben obtenerse correctamente desde intervinientes
        // Si asegurado/solicitante están vacíos pero hay razón social en el interviniente, se usa como fallback
        string? aseguradoNombresCompletos = datos.AseguradoNombresCompletos
            ?? (datos.DatosTitular?.RazonSocial);
        string? aseguradoEmail = datos.AseguradoEmail;
        string? aseguradoTelefono = datos.AseguradoTelefono;
        string? aseguradoCiudad = datos.AseguradoCiudad;
        string? solicitanteDireccion = datos.SolicitanteDireccion;
        string? solicitanteEmail = datos.SolicitanteEmail;
        
        // Para bienes: usar la identificación del asegurado (representante legal) en NumeroIdentificacion2
        // Para personas: usar la lógica existente (titular cuando contratante != titular, o interviniente facturación)
        string? numeroIdentificacion2EnPersonas = contratanteDiferenteTitular
            ? datos.DatosTitular?.NumeroIdentificacion
            : datos.IntervinienteFacturacion?.NumeroIdentificacion;

        string? numeroIdentificacion2 = esBienes && !string.IsNullOrWhiteSpace(datos.AseguradoIdentificacion)
            ? datos.AseguradoIdentificacion
            : numeroIdentificacion2EnPersonas;

        var nombreSolicitante = datosSolicitante.NombresCompletos ?? datosSolicitante.RazonSocial;

        return new GenerarCertificadoRequest(
            idEmpresa: datos.IdEmpresa.HasValue ? (long?)datos.IdEmpresa.Value : null,
            idTipoCliente: datos.IdTipoCliente,
            idPlan: datos.Venta.IdPlan,
            idTipoPago: datos.IdTipoPago,
            IdGrupoProducto: datos.Venta.IdGrupoProducto,
            NombresCompletos: nombreSolicitante,
            SoloNombres: datosSolicitante.Nombres,
            SoloApellidos: datosSolicitante.Apellidos,
            NumeroIdentificacion: datosSolicitante.NumeroIdentificacion,
            TipoIdentificacion: datosSolicitante.TipoIdentificacion,
            TipoIdentificacion2: datosSolicitante.TipoIdentificacion2,
            NumeroIdentificacion2: numeroIdentificacion2,
            FechaNacimiento: datos.DatosTitular?.FechaNacimiento,
            AseguradoNombresCompletos: aseguradoNombresCompletos,
            AseguradoEmail: aseguradoEmail,
            AseguradoTelefono: aseguradoTelefono,
            AseguradoCiudad: aseguradoCiudad,
            SolicitanteDireccion: solicitanteDireccion,
            SolicitanteEmail: solicitanteEmail,
            DireccionAsegurada: datos.DireccionAsegurada,
            DireccionCallePrincipal: datos.DireccionCallePrincipal,
            DireccionCalleSecundaria: datos.DireccionCalleSecundaria,
            DireccionSector: datos.DireccionSector,
            DireccionNombreConjunto: datos.DireccionNombreConjunto,
            DireccionNumeroManzana: datos.DireccionNumeroManzana,
            DireccionNumeroCasa: datos.DireccionNumeroCasa,
            DireccionNumeracion: datos.DireccionNumeracion,
            NombrePlan: datos.NombrePlan,
            IsContentCovered: datos.IsContentCovered,
            IsStructureCovered: datos.IsStructureCovered,
            NumeroPoliza: datos.NumeroPoliza,
            PrecioMensual: datos.Venta.Monto,
            HtmlCoberturas: datos.HtmlCoberturas,
            TipoCuenta: datos.TipoCuenta,
            NumeroCuenta: datos.NumeroCuenta,
            DirectorioBase: null,
            CiudadAgencia: datos.CiudadAgencia,
            NombreAsesor: datos.NombreAsesor,
            TipoEstructura: datos.TipoEstructura,
            Genero: datos.Genero,
            Provincia: datos.Provincia,
            FechaFinVigencia: datos.FechaFinVigencia,
            EsReimpresion: false,
            NumeroCertificado: datos.NumeroCertificado,
            IdVentas: datos.Request.IdVentas,
            IdGeneradoPorUsuario: datos.IdGeneradoPorUsuario,
            RazonSocial: datosSolicitante.RazonSocial,
            GiroNegocio: datosSolicitante.GiroNegocio);
    }

    /// <summary>
    /// Construye el request para generar certificado cuando ya existe registro en Affinity (con contrato y número de póliza)
    /// </summary>
    /// <param name="datos">Datos del registro, venta, titular, contratante y plan</param>
    /// <returns>Request listo para el generador de certificado</returns>
    public GenerarCertificadoRequest ConstruirRequestConRegistro(DatosRequestEnriquecidoConRegistro datos)
    {
        var numeroPoliza = datos.IdContratoAffinity?.ToString();

        // Para bienes: usar datos del contratante si están disponibles (solicitante = contratante, asegurado = representante legal)
        // Para personas: usar datos del titular (comportamiento original)
        var datosSolicitante = datos.DatosContratante ?? datos.DatosRegistro.DatosTitular;
        
        // Determinar si es bienes (cuando DatosContratante está presente y es diferente del titular)
        bool esBienes = datos.DatosContratante != null && datos.DatosContratante != datos.DatosRegistro.DatosTitular;
        
        // Si contratante == titular (idTipoCliente != 2), usar los mismos datos para el asegurado
        bool contratanteDiferenteTitular = datos.DatosRegistro.IdTipoCliente == ValoresAdicionales.IdTipoClienteContratanteTitularDiferentes;
        string? aseguradoNombresCompletos = datos.AseguradoNombresCompletos;
        string? aseguradoEmail = datos.AseguradoEmail;
        string? aseguradoTelefono = datos.AseguradoTelefono;
        string? aseguradoCiudad = datos.AseguradoCiudad;
        
        // Cuando contratante == titular, poblar datos del asegurado con los mismos datos del titular si están vacíos
        if (!contratanteDiferenteTitular)
        {
            if (string.IsNullOrWhiteSpace(aseguradoNombresCompletos))
                aseguradoNombresCompletos = datosSolicitante.NombresCompletos ?? datosSolicitante.RazonSocial;

            if (string.IsNullOrWhiteSpace(aseguradoEmail))
                aseguradoEmail = datos.SolicitanteEmail;

            // Teléfono y ciudad se pueden obtener del interviniente si está disponible
        }
        else if (string.IsNullOrWhiteSpace(aseguradoNombresCompletos))
        {
            aseguradoNombresCompletos = datos.DatosRegistro.DatosTitular?.RazonSocial;
        }

        // Para bienes: usar la identificación del asegurado (representante legal) en NumeroIdentificacion2
        // Para personas: usar la lógica existente (interviniente facturación)
        string? numeroIdentificacion2 = esBienes && !string.IsNullOrWhiteSpace(datos.AseguradoIdentificacion)
            ? datos.AseguradoIdentificacion
            : datos.DatosRegistro.IntervinienteFacturacion?.NumeroIdentificacion;

        var nombreSolicitanteConReg = datosSolicitante.NombresCompletos ?? datosSolicitante.RazonSocial;
        return new GenerarCertificadoRequest(
            idEmpresa: datos.IdEmpresa,
            idTipoCliente: datos.DatosRegistro.IdTipoCliente,
            idPlan: datos.Venta.IdPlan,
            idTipoPago: datos.DatosRegistro.IdTipoPago,
            IdGrupoProducto: datos.Venta.IdGrupoProducto,
            NombresCompletos: nombreSolicitanteConReg,
            SoloNombres: datosSolicitante.Nombres,
            SoloApellidos: datosSolicitante.Apellidos,
            NumeroIdentificacion: datosSolicitante.NumeroIdentificacion,
            TipoIdentificacion: datosSolicitante.TipoIdentificacion,
            TipoIdentificacion2: datosSolicitante.TipoIdentificacion2,
            NumeroIdentificacion2: numeroIdentificacion2,
            FechaNacimiento: datos.DatosRegistro.DatosTitular?.FechaNacimiento,
            AseguradoNombresCompletos: aseguradoNombresCompletos,
            AseguradoEmail: aseguradoEmail,
            AseguradoTelefono: aseguradoTelefono,
            AseguradoCiudad: aseguradoCiudad,
            SolicitanteDireccion: datos.SolicitanteDireccion,
            SolicitanteEmail: datos.SolicitanteEmail,
            DireccionAsegurada: datos.DireccionAsegurada,
            DireccionCallePrincipal: datos.DireccionCallePrincipal,
            DireccionCalleSecundaria: datos.DireccionCalleSecundaria,
            DireccionSector: datos.DireccionSector,
            DireccionNombreConjunto: datos.DireccionNombreConjunto,
            DireccionNumeroManzana: datos.DireccionNumeroManzana,
            DireccionNumeroCasa: datos.DireccionNumeroCasa,
            DireccionNumeracion: datos.DireccionNumeracion,
            NombrePlan: datos.PlanNombre,
            IsContentCovered: datos.IsContentCovered,
            IsStructureCovered: datos.IsStructureCovered,
            NumeroPoliza: numeroPoliza,
            PrecioMensual: datos.Venta.Monto,
            HtmlCoberturas: datos.HtmlCoberturas,
            TipoCuenta: datos.DatosRegistro.TipoCuentaValor,
            NumeroCuenta: datos.DatosRegistro.NumeroCuentaValor,
            DirectorioBase: null,
            CiudadAgencia: datos.CiudadAgencia,
            NombreAsesor: datos.NombreAsesor,
            TipoEstructura: datos.TipoEstructura,
            Genero: datos.Genero,
            Provincia: datos.Provincia,
            FechaFinVigencia: datos.FechaFinVigencia,
            EsReimpresion: false,
            NumeroCertificado: datos.NumeroCertificado,
            IdVentas: datos.Request.IdVentas,
            IdGeneradoPorUsuario: datos.IdUsuario,
            IdContratoAffinity: datos.IdContratoAffinity.HasValue && datos.IdContratoAffinity.Value <= int.MaxValue && datos.IdContratoAffinity.Value >= int.MinValue 
                ? (int?)datos.IdContratoAffinity.Value 
                : null,
            RazonSocial: datosSolicitante.RazonSocial,
            GiroNegocio: datosSolicitante.GiroNegocio);
    }

    /// <summary>
    /// Construye el objeto anónimo (camelCase) para enviar a Catalogos/Affinity al registrar una persona (venta persona)
    /// </summary>
    /// <param name="datos">Datos del titular, ubicación, contacto, método de pago y opcionalmente titular cuando idTipoCliente = 2</param>
    /// <returns>Objeto serializable para POST registrar persona</returns>
    public object ConstruirRequestRegistrarPersona(DatosRequestRegistrarPersona datos)
    {
        // Validar campos requeridos antes de construir el request
        ValidarDatosTitular(datos.DatosTitular);
        ValidarDatosMetodoPago(datos.DatosMetodoPago);

        var direccion = string.IsNullOrWhiteSpace(datos.IntervinienteTitular.Direccion)
            ? ValoresAdicionales.DireccionSinEspecificar
            : datos.IntervinienteTitular.Direccion!;

        // Construir objeto holder si idTipoCliente = 2 (titular diferente del contratante)
        var titular = ConstruirTitularSiEsNecesario(datos);

        // Usar el código de identificación convertido si está disponible, sino usar el GUID como fallback
        var codigoIdentificacionFinal = !string.IsNullOrWhiteSpace(datos.CodigoIdentificacionTitular)
            ? datos.CodigoIdentificacionTitular
            : datos.DatosTitular.TipoIdentificacion ?? "CED";

        // Limpiar número de identificación (eliminar guiones, espacios, etc.)
        var numeroIdentificacionLimpio = LimpiarNumeroIdentificacion(datos.DatosTitular.NumeroIdentificacion);
        var (nombreTitularAffinity, apellidoTitularAffinity) = ResolverNombreApellidoParaAffinity(datos.DatosTitular);

        // Construir request en formato camelCase que espera Catalogos
        return new
        {
            codigoIdentificacion = codigoIdentificacionFinal,
            identificacion = numeroIdentificacionLimpio,
            nombre = nombreTitularAffinity,
            apellido = apellidoTitularAffinity,
            generoId = datos.GeneroId,
            fechaNacimiento = datos.DatosTitular.FechaNacimiento!.Value.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            provinciaId = datos.DatosUbicacion.ProvinciaId,
            vendedorId = datos.DatosVendedorZona.VendedorId,
            zonificacionId = datos.DatosVendedorZona.ZonificacionId,
            ciudadId = datos.DatosUbicacion.CiudadId,
            direccion = direccion,
            // Affinity requiere telefono no vacío; si no hay celular/casa/oficina se envía "0"
            telefono = NormalizarTelefonoParaAffinity(datos.DatosContacto.Telefono),
            tipoTelefonoAcronimo = datos.DatosContacto.TipoTelefonoAcronimo ?? "CEL",
            email = datos.DatosContacto.Email ?? string.Empty,
            detallePlanId = datos.DetailPlanIdAffinity,
            tipoCuentaId = datos.DatosMetodoPago.TipoCuentaId,
            numeroCuenta = datos.DatosMetodoPago.NumeroCuenta,
            aceptacionDigital = datos.AceptacionDigital,
            titular = titular
        };
    }

    /// <summary>
    /// Construye el objeto anónimo (camelCase) para enviar a Catalogos/Affinity al registrar una propiedad (venta propiedad)
    /// Incluye facturacion, legalRepresentative y sucursales
    /// </summary>
    /// <param name="datos">Datos del titular, inmueble, facturación, ubicación y coberturas</param>
    /// <returns>Objeto serializable para POST registrar propiedad</returns>
    public object ConstruirRequestRegistrarPropiedad(DatosRequestRegistrarPropiedad datos)
    {
        if (string.IsNullOrWhiteSpace(datos.NumeroCuenta))
            throw new InvalidOperationException("El número de cuenta es requerido");

        var numeracionInmueble = ObtenerNumeracionONumeroCasa(datos.Inmueble);

        var direccionPropiedad = string.IsNullOrWhiteSpace(datos.Direccion)
            ? ValoresAdicionales.DireccionSinEspecificar
            : datos.Direccion;
        var sucursal = new
        {
            ciudadId = datos.CiudadIdAffinity,
            direccion = direccionPropiedad,
            porcentajeContenido = datos.TieneCoberturaContenido ? (decimal?)100 : null,
            porcentajeEstructura = datos.TieneCoberturaEstructura ? (decimal?)100 : null,
            callePrincipal = !string.IsNullOrWhiteSpace(datos.Inmueble.CallePrincipal) ? datos.Inmueble.CallePrincipal : null,
            calleSecundaria = !string.IsNullOrWhiteSpace(datos.Inmueble.CalleSecundaria) ? datos.Inmueble.CalleSecundaria : null,
            sector = !string.IsNullOrWhiteSpace(datos.Inmueble.Sector) ? datos.Inmueble.Sector : null,
            numeracion = numeracionInmueble,
            informacionAdicional = ConstruirInformacionAdicionalInmueble(datos.Inmueble),
            // Materiales de estructura hardcodeados por ahora
            materialesEstructura = MaterialesEstructuraAffinity.MaterialesPorDefecto
        };

        // Limpiar número de identificación
        var numeroIdentificacionLimpio = LimpiarNumeroIdentificacion(datos.DatosTitular.NumeroIdentificacion ?? string.Empty);

        // facturacion siempre se envía: si hay DatosFacturacion se usa; si no, los mismos datos del contratista
        var direccionTitular = string.IsNullOrWhiteSpace(datos.Direccion)
            ? ValoresAdicionales.DireccionSinEspecificar
            : datos.Direccion;
        string? direccionFacturacion = null;
        if (datos.DatosFacturacion != null)
        {
            direccionFacturacion = string.IsNullOrWhiteSpace(datos.DatosFacturacion.Direccion)
                ? ValoresAdicionales.DireccionSinEspecificar
                : datos.DatosFacturacion.Direccion;
        }
        var facturacion = datos.DatosFacturacion != null
            ? new
            {
                codigoIdentificacion = datos.DatosFacturacion.CodigoIdentificacion,
                identificacion = LimpiarNumeroIdentificacion(datos.DatosFacturacion.Identificacion),
                nombre = datos.DatosFacturacion.Nombre,
                apellido = datos.DatosFacturacion.Apellido,
                ciudadId = datos.DatosFacturacion.CiudadIdAffinity,
                direccion = direccionFacturacion!,
                email = datos.DatosFacturacion.Email,
                provinciaTelefonoId = datos.DatosFacturacion.ProvinciaTelefonoIdAffinity,
                telefono = NormalizarTelefonoParaAffinity(datos.DatosFacturacion.Telefono)
            }
            : new
            {
                codigoIdentificacion = datos.CodigoIdentificacion,
                identificacion = numeroIdentificacionLimpio,
                nombre = datos.DatosTitular.Nombres ?? string.Empty,
                apellido = datos.DatosTitular.Apellidos ?? string.Empty,
                ciudadId = datos.CiudadIdAffinity,
                direccion = direccionTitular,
                email = datos.Email,
                provinciaTelefonoId = (int?)null,
                telefono = NormalizarTelefonoParaAffinity(datos.Telefono)
            };

        return new
        {
            codigoIdentificacion = datos.CodigoIdentificacion,
            identificacion = numeroIdentificacionLimpio,
            nombre = datos.DatosTitular.Nombres ?? string.Empty,
            apellido = datos.DatosTitular.Apellidos ?? string.Empty,
            fechaNacimiento = datos.DatosTitular.FechaNacimiento?.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            vendedorId = datos.VendedorIdAffinity,
            detallePlanId = datos.DetailPlanIdAffinity,
            provinciaId = datos.ProvinciaIdAffinity,
            ciudadId = datos.CiudadIdAffinity,
            tipoCuentaId = string.IsNullOrWhiteSpace(datos.NumeroCuenta) ? null : (int?)datos.TipoCuentaIdAffinity,
            numeroCuenta = datos.NumeroCuenta,
            tieneCoberturaContenido = datos.TieneCoberturaContenido,
            tieneCoberturaEstructura = datos.TieneCoberturaEstructura,
            estructuraId = datos.EstructuraIdValor,
            nombreNegocio = datos.NombreNegocioValor ?? string.Empty, // Asegurar que business_name siempre esté presente
            direccion = direccionPropiedad, // Dirección completa construida desde inmueble; "N/A" si no hay
            email = datos.Email,
            cuentaOnlineId = (int?)1, // account_online_id: Siempre usar 1 por ahora
            anoConstruccion = datos.Inmueble.AnioConstruccion?.ToString(),
            numeroPisos = datos.Inmueble.NumeroPisos,
            // Affinity requiere telefono no vacío; si no hay celular/casa/oficina se envía "0"
            telefono = NormalizarTelefonoParaAffinity(datos.Telefono),
            // Affinity/Catalogos rechaza tipoTelefonoId=2 (TEL) en propiedad; enviar siempre 1 (CEL) para que acepte el número
            tipoTelefonoId = 1,
            callesPrincipales = !string.IsNullOrWhiteSpace(datos.Inmueble.CallePrincipal) ? datos.Inmueble.CallePrincipal : null,
            numeracion = numeracionInmueble,
            facturacion,
            // legal_representative siempre con los mismos datos del contratista
            legalRepresentative = new
            {
                identificacion = numeroIdentificacionLimpio,
                nombre = datos.DatosTitular.Nombres ?? string.Empty,
                apellido = datos.DatosTitular.Apellidos ?? string.Empty,
                email = datos.Email
            },
            sucursales = new[] { sucursal }
        };
    }

    /// <summary>
    /// Obtiene la numeración del inmueble: prioriza Numeracion y, si está vacía, usa NumeroCasa; null si ambas están vacías.
    /// </summary>
    private static string? ObtenerNumeracionONumeroCasa(Inmueble inmueble)
    {
        if (!string.IsNullOrWhiteSpace(inmueble.Numeracion))
        {
            return inmueble.Numeracion;
        }

        return !string.IsNullOrWhiteSpace(inmueble.NumeroCasa) ? inmueble.NumeroCasa : null;
    }

    /// <summary>
    /// Construye el texto de información adicional del inmueble (conjunto, manzana, distancia al mar, etc.)
    /// </summary>
    /// <param name="inmueble">Datos del inmueble</param>
    /// <returns>Cadena con las partes unidas por "; " o null si no hay datos</returns>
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
            // DetalleEstructura viene como JSON string, convertirlo a texto legible
            var detalleEstructuraTexto = FormatearDetalleEstructuraComoTexto(inmueble.DetalleEstructura);
            if (!string.IsNullOrWhiteSpace(detalleEstructuraTexto))
            {
                partes.Add($"Detalle Estructura: {detalleEstructuraTexto}");
            }
        }

        return partes.Count > 0 ? string.Join("; ", partes) : null;
    }

    /// <summary>
    /// Limpia el número de identificación eliminando guiones, espacios y otros caracteres no numéricos
    /// </summary>
    private static string LimpiarNumeroIdentificacion(string? numeroIdentificacion)
    {
        if (string.IsNullOrWhiteSpace(numeroIdentificacion))
        {
            return string.Empty;
        }

        // Normalizar el string para eliminar caracteres Unicode ocultos
        var normalizado = numeroIdentificacion.Normalize(System.Text.NormalizationForm.FormD);

        // Eliminar guiones, espacios, caracteres de control y otros caracteres no alfanuméricos
        // Mantener solo números y letras (para casos como pasaportes)
        var limpio = new string(normalizado
            .Where(c => char.IsLetterOrDigit(c) && !char.IsControl(c))
            .ToArray());

        var resultado = limpio.Trim();
        return resultado;
    }

    /// <summary>
    /// Convierte el JSON de detalle de estructura a texto legible (parte: materiales; ...)
    /// </summary>
    /// <param name="detalleEstructuraJson">JSON del detalle de estructura del inmueble</param>
    /// <returns>Texto formateado o null si la deserialización devuelve vacío</returns>
    /// <exception cref="InvalidOperationException">Cuando falla la deserialización del JSON de detalle de estructura</exception>
    private static string? FormatearDetalleEstructuraComoTexto(string detalleEstructuraJson)
    {
        try
        {
            var detalleEstructura = DetalleEstructuraHelper.Deserializar(detalleEstructuraJson);

            if (detalleEstructura == null || detalleEstructura.Count == 0)
            {
                return null;
            }

            var partesDetalle = new List<string>();
            foreach (var item in detalleEstructura)
            {
                var materialesTexto = ObtenerMaterialesTexto(item);
                partesDetalle.Add($"{item.Parte}: {materialesTexto}");
            }

            return string.Join("; ", partesDetalle);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "Error al formatear el detalle de estructura del inmueble. Verifique que el JSON sea válido.",
                ex);
        }
    }

    private static string ObtenerMaterialesTexto(DetalleEstructuraItemDto item)
    {
        var materiales = new List<string>();
        if (item.Hormigon) materiales.Add("Hormigón");
        if (item.Metalica) materiales.Add("Metálica");
        if (item.Madera) materiales.Add("Madera");
        if (item.LadrilloBloque) materiales.Add("Ladrillo/Bloque");
        if (item.Eternit) materiales.Add("Eternit");

        return materiales.Count > 0 ? string.Join(", ", materiales) : "Ninguno";
    }

    private static object? ConstruirTitularSiEsNecesario(DatosRequestRegistrarPersona datos)
    {
        // Solo construir titular si idTipoCliente = 2 (titular diferente del contratante)
        if (datos.IdTipoCliente != ValoresAdicionales.IdTipoClienteContratanteTitularDiferentes)
        {
            return null;
        }

        // Validar que existan datos del contratante
        if (datos.DatosContratante == null || datos.IntervinienteContratante == null)
        {
            return null;
        }

        // Validar campos requeridos del contratante
        ValidarDatosContratante(datos.DatosContratante);

        return ConstruirObjetoTitular(datos);
    }

    /// <summary>
    /// Persona natural: nombres + apellidos. Empresa / mismo criterio que certificado: razón social como nombre.
    /// </summary>
    private static (string Nombre, string Apellido) ResolverNombreApellidoParaAffinity(DatosCliente datosCliente)
    {
        var nombres = datosCliente.Nombres?.Trim();
        var apellidos = datosCliente.Apellidos?.Trim();
        var razon = datosCliente.RazonSocial?.Trim();

        if (!string.IsNullOrWhiteSpace(nombres) && !string.IsNullOrWhiteSpace(apellidos))
        {
            return (nombres!, apellidos!);
        }

        if (!string.IsNullOrWhiteSpace(razon)
            && (string.IsNullOrWhiteSpace(nombres) || string.IsNullOrWhiteSpace(apellidos)))
        {
            return (razon!, ValoresAdicionales.ApellidoPlaceholderTitularEmpresaAffinity);
        }

        if (!string.IsNullOrWhiteSpace(nombres))
        {
            return (nombres!, ValoresAdicionales.ApellidoPlaceholderTitularEmpresaAffinity);
        }

        return (string.Empty, string.Empty);
    }

    private static void ValidarDatosTitular(DatosCliente datosTitular)
    {
        if (string.IsNullOrWhiteSpace(datosTitular.NumeroIdentificacion))
        {
            throw new InvalidOperationException("El número de identificación del titular es requerido");
        }

        var (nombreResuelto, _) = ResolverNombreApellidoParaAffinity(datosTitular);
        if (string.IsNullOrWhiteSpace(nombreResuelto))
        {
            throw new InvalidOperationException(
                "El nombre del titular es requerido: indique nombres y apellidos, o razón social si el titular es empresa.");
        }

        if (string.IsNullOrWhiteSpace(datosTitular.TipoIdentificacion))
        {
            throw new InvalidOperationException("El tipo de identificación del titular es requerido");
        }
    }

    private static void ValidarDatosMetodoPago(DatosMetodoPagoAffinity datosMetodoPago)
    {
        if (string.IsNullOrWhiteSpace(datosMetodoPago.NumeroCuenta))
        {
            throw new InvalidOperationException("El número de cuenta es requerido");
        }
    }

    private static void ValidarDatosContratante(DatosCliente datosContratante)
    {
        if (string.IsNullOrWhiteSpace(datosContratante.NumeroIdentificacion))
        {
            throw new InvalidOperationException("El número de identificación del contratante es requerido cuando idTipoCliente = 2");
        }

        var (nombreContr, _) = ResolverNombreApellidoParaAffinity(datosContratante);
        if (string.IsNullOrWhiteSpace(nombreContr))
        {
            throw new InvalidOperationException(
                "El nombre del contratante es requerido cuando idTipoCliente = 2 (nombres y apellidos o razón social de empresa).");
        }

        if (string.IsNullOrWhiteSpace(datosContratante.TipoIdentificacion))
        {
            throw new InvalidOperationException("El tipo de identificación del contratante es requerido cuando idTipoCliente = 2");
        }
    }

    private static object ConstruirObjetoTitular(DatosRequestRegistrarPersona datos)
    {
        var codigoIdentificacionContratante = !string.IsNullOrWhiteSpace(datos.CodigoIdentificacionContratante)
            ? datos.CodigoIdentificacionContratante
            : datos.DatosContratante!.TipoIdentificacion ?? "CED";

        var numeroIdentificacionLimpio = LimpiarNumeroIdentificacion(datos.DatosContratante!.NumeroIdentificacion);
        var direccionContratante = string.IsNullOrWhiteSpace(datos.IntervinienteContratante!.Direccion)
            ? ValoresAdicionales.DireccionSinEspecificar
            : datos.IntervinienteContratante.Direccion;
        var (nombreContratanteAffinity, apellidoContratanteAffinity) = ResolverNombreApellidoParaAffinity(datos.DatosContratante);

        return new
        {
            codigoIdentificacion = codigoIdentificacionContratante,
            identificacion = numeroIdentificacionLimpio,
            nombre = nombreContratanteAffinity,
            apellido = apellidoContratanteAffinity,
            generoId = datos.GeneroIdContratante!.Value,
            fechaNacimiento = datos.DatosContratante.FechaNacimiento?.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            provinciaId = datos.DatosUbicacionContratante!.ProvinciaId,
            ciudadId = datos.DatosUbicacionContratante.CiudadId,
            direccion = direccionContratante,
            telefono = NormalizarTelefonoParaAffinity(datos.DatosContactoContratante!.Telefono),
            tipoTelefonoAcronimo = datos.DatosContactoContratante.TipoTelefonoAcronimo ?? "CEL",
            email = datos.DatosContactoContratante.Email ?? string.Empty
        };
    }
}
