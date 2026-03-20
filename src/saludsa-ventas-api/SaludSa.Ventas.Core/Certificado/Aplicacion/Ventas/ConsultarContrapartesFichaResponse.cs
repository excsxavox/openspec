namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Respuesta de consulta de contrapartes en ficha cliente.
/// Si el rol fue "titular", se llena <see cref="Contratante"/> (uno). Si fue "contratante", se llena <see cref="Titulares"/>.
/// Si se solicitaron ambos roles, pueden venir rellenados <see cref="Contratante"/> y <see cref="Titulares"/> a la vez.
/// </summary>
public record ConsultarContrapartesFichaResponse
{
    /// <summary>
    /// Información del contratante (cuando el cliente consultado es titular). Un solo elemento.
    /// </summary>
    public ContraparteContratanteItem? Contratante { get; init; }

    /// <summary>
    /// Lista de titulares (cuando el cliente consultado es contratante). Una entrada por titular distinto en las ventas.
    /// </summary>
    public List<ContraparteTitularItem> Titulares { get; init; } = new();
}

/// <summary>
/// Item con ID del cliente contratante y su información.
/// </summary>
/// <param name="IdCliente">ID del cliente (contratante).</param>
/// <param name="Info">Información del contratante.</param>
public record ContraparteContratanteItem(Guid IdCliente, IInformacionContratanteDto Info);

/// <summary>
/// Item con ID del cliente titular y su información.
/// </summary>
/// <param name="IdCliente">ID del cliente (titular).</param>
/// <param name="Info">Información del titular.</param>
public record ContraparteTitularItem(Guid IdCliente, IInformacionTitularDto Info);
