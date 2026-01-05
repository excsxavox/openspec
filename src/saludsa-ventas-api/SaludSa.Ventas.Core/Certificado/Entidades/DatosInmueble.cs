using System;
using System.Collections.Generic;
using System.Text;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class DatosInmueble
    {
        public int Id { get; set; }
        public int UbicacionId { get; set; }
        public int TipoEstructuraId { get; set; }

        public decimal Area { get; set; }

        public Ubicacion Ubicacion { get; set; }
        public TipoEstructura TipoEstructura { get; set; }
        public ValidacionesInmueble Validaciones { get; set; }
    }

}
