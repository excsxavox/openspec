using System;
using System.Collections.Generic;
using System.Text;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class TransferenciaBancaria
    {
        public int Id { get; set; }
        public int MetodoPagoId { get; set; }

        public string Banco { get; set; }
        public string Referencia { get; set; }

        public MetodoPago MetodoPago { get; set; }
    }

}
