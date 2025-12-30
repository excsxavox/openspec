using System;
using System.Collections.Generic;
using System.Text;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class TipoEstructura
    {
        public int Id { get; set; }
        public string Nombre { get; set; }

        public ICollection<DatosInmueble> Inmuebles { get; set; }
    }

}
