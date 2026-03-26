using System;
using System.Collections.Generic;
using System.Text;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class ContactoContratante
    {
        public int Id { get; set; }
        public int ContratanteId { get; set; }
        public required string Tipo { get; set; }
        public required string Valor { get; set; }

        public Contratante? Contratante { get; set; }
    }

}
