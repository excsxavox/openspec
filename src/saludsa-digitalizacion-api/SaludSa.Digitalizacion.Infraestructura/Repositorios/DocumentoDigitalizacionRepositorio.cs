using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Digitalizacion.Core.Dominio.Entidades;
using SaludSa.Digitalizacion.Core.Puertos.Salida;
using SaludSa.Digitalizacion.Infraestructura.Persistencia;

namespace SaludSa.Digitalizacion.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de documentos
/// </summary>
public class DocumentoDigitalizacionRepositorio : IDocumentoDigitalizacionRepositorio
{
    private readonly DigitalizacionContextoDb _contexto;
    private readonly ILogger<DocumentoDigitalizacionRepositorio> _logger;

    public DocumentoDigitalizacionRepositorio(
        DigitalizacionContextoDb contexto,
        ILogger<DocumentoDigitalizacionRepositorio> logger)
    {
        _contexto = contexto;
        _logger = logger;
    }

    public async Task<List<DocumentoDigitalizacion>> ObtenerPorRegistroAsync(
        Guid idRegistro,
        CancellationToken cancellationToken = default)
    {
        return await _contexto.DocumentosDigitalizacion
            .Where(d => d.IdRegistro == idRegistro)
            .OrderByDescending(d => d.FechaCarga)
            .ToListAsync(cancellationToken);
    }

    public async Task<DocumentoDigitalizacion?> ObtenerPorIdAsync(
        Guid idDocumento,
        CancellationToken cancellationToken = default)
    {
        return await _contexto.DocumentosDigitalizacion
            .Include(d => d.Registro)
            .FirstOrDefaultAsync(d => d.IdDocumento == idDocumento, cancellationToken);
    }

    public async Task<List<DocumentoDigitalizacion>> ObtenerPorIdsAsync(
        List<Guid> idsDocumentos,
        CancellationToken cancellationToken = default)
    {
        return await _contexto.DocumentosDigitalizacion
            .Where(d => idsDocumentos.Contains(d.IdDocumento))
            .Include(d => d.Registro)
            .ToListAsync(cancellationToken);
    }

    public async Task<DocumentoDigitalizacion> CrearAsync(
        DocumentoDigitalizacion documento,
        CancellationToken cancellationToken = default)
    {
        _contexto.DocumentosDigitalizacion.Add(documento);
        await _contexto.SaveChangesAsync(cancellationToken);
        return documento;
    }

    public async Task<List<DocumentoDigitalizacion>> CrearVariosAsync(
        List<DocumentoDigitalizacion> documentos,
        CancellationToken cancellationToken = default)
    {
        _contexto.DocumentosDigitalizacion.AddRange(documentos);
        await _contexto.SaveChangesAsync(cancellationToken);
        return documentos;
    }

    public async Task ActualizarAsync(
        DocumentoDigitalizacion documento,
        CancellationToken cancellationToken = default)
    {
        _contexto.DocumentosDigitalizacion.Update(documento);
        await _contexto.SaveChangesAsync(cancellationToken);
    }

    public async Task EliminarVariosAsync(
        List<DocumentoDigitalizacion> documentos,
        CancellationToken cancellationToken = default)
    {
        _contexto.DocumentosDigitalizacion.UpdateRange(documentos);
        await _contexto.SaveChangesAsync(cancellationToken);
    }
}
