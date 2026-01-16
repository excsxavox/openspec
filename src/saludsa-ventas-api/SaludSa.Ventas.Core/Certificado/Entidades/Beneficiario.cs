using System;
using System.Collections.Generic;
using System.Text;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class Beneficiario
    {
        public int Id { get; set; }
        public int VentaId { get; set; }
        public required string Nombre { get; set; }
        public decimal Porcentaje { get; set; }

        public Venta? Venta { get; set; }
    }

}
