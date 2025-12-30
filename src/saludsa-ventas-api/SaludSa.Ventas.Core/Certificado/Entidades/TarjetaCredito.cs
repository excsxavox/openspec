using System;
using System.Collections.Generic;
using System.Text;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class TarjetaCredito
    {
        public int Id { get; set; }
        public int MetodoPagoId { get; set; }

        public string Ultimos4 { get; set; }
        public string Marca { get; set; }

        public MetodoPago MetodoPago { get; set; }
    }

}
