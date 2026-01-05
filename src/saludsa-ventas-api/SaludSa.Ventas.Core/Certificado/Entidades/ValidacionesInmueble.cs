using System;
using System.Collections.Generic;
using System.Text;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class ValidacionesInmueble
    {
        public int Id { get; set; }
        public int DatosInmuebleId { get; set; }

        public int AniosConstruccion { get; set; }
        public int NumeroPisos { get; set; }
        public decimal DistanciaMarMetros { get; set; }

        public bool EsRegionInsular { get; set; }
        public bool EsZonaUrbana { get; set; }
        public bool CumpleValidaciones { get; set; }

        public DatosInmueble DatosInmueble { get; set; }
    }

}
