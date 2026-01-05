using System;
using System.Collections.Generic;
using System.Text;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class Digitalizacion
    {
        public int Id { get; set; }
        public int CertificacionId { get; set; }

        public string UrlArchivo { get; set; }

        public Certificacion Certificacion { get; set; }
    }

}
