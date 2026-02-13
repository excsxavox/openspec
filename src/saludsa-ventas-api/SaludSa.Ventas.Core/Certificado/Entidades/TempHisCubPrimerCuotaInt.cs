using System;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    /// <summary>
    /// Entidad que representa la tabla TEMP_HIS_CUB_PRIMER_CUOTA_INT del esquema Ventas
    /// </summary>
    public class TempHisCubPrimerCuotaInt
    {
        /// <summary>
        /// Identificador del cliente plan producto
        /// </summary>
        public int IdClientePlanProducto { get; set; }

        /// <summary>
        /// Fecha en que fue pagada la cuota
        /// </summary>
        public DateTime CmpFechaPagada { get; set; }

        /// <summary>
        /// Monto de la cuota
        /// </summary>
        public decimal CmpMonto { get; set; }

        /// <summary>
        /// Indica si tiene pago de primera cuota
        /// </summary>
        public byte TienePagoPrimeraCuota { get; set; }
    }
}
