using System;
using System.Collections.Generic;
using System.Text;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class Certificacion
    {
        public int Id { get; set; }
        public int VentaId { get; set; }

        public DateTime FechaEmision { get; set; }

        public Venta Venta { get; set; }
        public Digitalizacion Digitalizacion { get; set; }
    }

}
