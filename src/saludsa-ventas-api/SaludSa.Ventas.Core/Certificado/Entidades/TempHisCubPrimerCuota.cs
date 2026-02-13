using System;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    /// <summary>
    /// Entidad que representa la tabla TEMP_HIS_CUB_PRIMER_CUOTA del esquema Ventas
    /// </summary>
    public class TempHisCubPrimerCuota
    {
        /// <summary>
        /// Identificador del cliente plan producto
        /// </summary>
        public int IdClientePlanProducto { get; set; }

        /// <summary>
        /// Fecha en que fue pagada la cuota
        /// </summary>
        public DateTime? CmpFechaPagada { get; set; }

        /// <summary>
        /// Identificador del estado de pago
        /// </summary>
        public int? IdEstadoDePago { get; set; }
    }
}
