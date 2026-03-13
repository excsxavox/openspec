using System;
using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    /// <summary>
    /// Entidad que representa un documento según el esquema Ventas_Documentos
    /// Reemplaza a Certificacion y Digitalizacion
    /// </summary>
    public class Documento : EntidadAuditable
    {
        public Guid IdDocumentos { get; set; }
        public Guid IdVentas { get; set; } // FK a Ventas_Ventas
        public string IdCatTipoDocumento { get; set; } = string.Empty; // Catálogo: TipoDocumento
        public string? NumeroCertificado { get; set; } // Sin UK, se discrimina por Empresa, Plan y Producto (nullable)
        public string Repositorio { get; set; } = string.Empty;
        public string NombreArchivo { get; set; } = string.Empty;
        public string Extension { get; set; } = string.Empty;
        public int Tamanio { get; set; }
        public string IdCatEstadoDocumento { get; set; } = string.Empty; // Catálogo: EstadoDocumento
        public Guid IdGeneradoPorUsuario { get; set; }
        public DateTime? FechaGeneracion { get; set; }
        public string? ReferenciaExterna { get; set; }
        public int? IdContratoAffinity { get; set; }
        /// <summary>
        /// Identificador en el sistema Affinity (nullable).
        /// </summary>
        public int? IdAffinity { get; set; }
        public string? CodigoDigitalizacion { get; set; } // Código de digitalización

        // Navegación
        public Venta Venta { get; set; } = null!;
    }
}
