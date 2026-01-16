namespace Reportes.Dominio.Entidades;

public class Reporte
{
    public Guid Id { get; private set; }
    public string Titulo { get; private set; } = string.Empty;
    public string Descripcion { get; private set; } = string.Empty;
    public DateTime FechaCreacion { get; private set; }
    public DateTime? FechaGeneracion { get; private set; }
    public string Estado { get; private set; } = string.Empty;

    private Reporte() { }

    public Reporte(string titulo, string descripcion)
    {
        Id = Guid.NewGuid();
        Titulo = titulo ?? throw new ArgumentNullException(nameof(titulo));
        Descripcion = descripcion ?? throw new ArgumentNullException(nameof(descripcion));
        FechaCreacion = DateTime.UtcNow;
        Estado = "Pendiente";
    }

    public void MarcarComoGenerado()
    {
        FechaGeneracion = DateTime.UtcNow;
        Estado = "Generado";
    }
}
