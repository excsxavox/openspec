using System;
using System.Collections.Generic;
using System.Text;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class MetodoPago
    {
        public int Id { get; set; }
        public int VentaId { get; set; }
        public string Tipo { get; set; }

        public Venta Venta { get; set; }
    }

}
