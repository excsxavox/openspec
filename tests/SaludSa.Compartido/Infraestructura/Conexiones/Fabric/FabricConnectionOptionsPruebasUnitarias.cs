using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;

namespace SaludSa.Compartido.PruebasUnitarias.Infraestructura.Conexiones.Fabric;

/// <summary>
/// Pruebas unitarias para <see cref="FabricConnectionOptions"/>.
/// </summary>
public class FabricConnectionOptionsPruebasUnitarias
{
    #region BuildConnectionString - Servidor y puerto

    [Fact]
    public void BuildConnectionString_ServerSinPuerto_DeberiaAgregarPuerto1433()
    {
        var opciones = new FabricConnectionOptions
        {
            Server = "servidor.database.windows.net",
            Database = "MiBase"
        };

        var cadena = opciones.BuildConnectionString();

        Assert.Contains("Server=servidor.database.windows.net,1433", cadena);
        Assert.Contains("Database=MiBase", cadena);
    }

    [Fact]
    public void BuildConnectionString_ServerConPuerto_DeberiaNoDuplicarPuerto()
    {
        var opciones = new FabricConnectionOptions
        {
            Server = "servidor.database.windows.net,1433",
            Database = "MiBase"
        };

        var cadena = opciones.BuildConnectionString();

        Assert.Contains("Server=servidor.database.windows.net,1433", cadena);
        Assert.DoesNotContain(",1433,1433", cadena);
    }

    [Fact]
    public void BuildConnectionString_ServerConDosPuntos_DeberiaNoAgregarPuerto()
    {
        var opciones = new FabricConnectionOptions
        {
            Server = "servidor:1433",
            Database = "MiBase"
        };

        var cadena = opciones.BuildConnectionString();

        Assert.Contains("Server=servidor:1433", cadena);
        Assert.DoesNotContain(",1433;", cadena);
    }

    #endregion

    #region BuildConnectionString - Encrypt y TrustServerCertificate

    [Fact]
    public void BuildConnectionString_EncryptTrue_DeberiaIncluirEncryptTrue()
    {
        var opciones = new FabricConnectionOptions
        {
            Server = "srv",
            Database = "db",
            Encrypt = true
        };

        var cadena = opciones.BuildConnectionString();

        Assert.Contains("Encrypt=True", cadena);
    }

    [Fact]
    public void BuildConnectionString_EncryptFalse_DeberiaNoIncluirEncrypt()
    {
        var opciones = new FabricConnectionOptions
        {
            Server = "srv",
            Database = "db",
            Encrypt = false
        };

        var cadena = opciones.BuildConnectionString();

        Assert.DoesNotContain("Encrypt=", cadena);
    }

    [Fact]
    public void BuildConnectionString_TrustServerCertificateTrue_DeberiaIncluirTrustServerCertificate()
    {
        var opciones = new FabricConnectionOptions
        {
            Server = "srv",
            Database = "db",
            TrustServerCertificate = true
        };

        var cadena = opciones.BuildConnectionString();

        Assert.Contains("TrustServerCertificate=True", cadena);
    }

    [Fact]
    public void BuildConnectionString_TrustServerCertificateFalse_DeberiaNoIncluirTrustServerCertificate()
    {
        var opciones = new FabricConnectionOptions
        {
            Server = "srv",
            Database = "db",
            TrustServerCertificate = false
        };

        var cadena = opciones.BuildConnectionString();

        Assert.DoesNotContain("TrustServerCertificate=", cadena);
    }

    #endregion

    #region BuildConnectionString - CommandTimeout

    [Fact]
    public void BuildConnectionString_CommandTimeoutPorDefecto_DeberiaIncluir30()
    {
        var opciones = new FabricConnectionOptions
        {
            Server = "srv",
            Database = "db"
        };

        var cadena = opciones.BuildConnectionString();

        Assert.Contains("Connection Timeout=30", cadena);
    }

    [Fact]
    public void BuildConnectionString_CommandTimeoutPersonalizado_DeberiaIncluirValor()
    {
        var opciones = new FabricConnectionOptions
        {
            Server = "srv",
            Database = "db",
            CommandTimeout = 60
        };

        var cadena = opciones.BuildConnectionString();

        Assert.Contains("Connection Timeout=60", cadena);
    }

    #endregion

    #region Propiedades por defecto

    [Fact]
    public void FabricConnectionOptions_ValoresPorDefecto_DeberiaTenerEncryptTrueYTrustServerCertificateFalse()
    {
        var opciones = new FabricConnectionOptions();

        Assert.True(opciones.Encrypt);
        Assert.False(opciones.TrustServerCertificate);
        Assert.Equal(30, opciones.CommandTimeout);
        Assert.False(opciones.UseManagedIdentity);
        Assert.Equal(string.Empty, opciones.Server);
        Assert.Equal(string.Empty, opciones.Database);
        Assert.Equal(string.Empty, opciones.TenantId);
    }

    #endregion
}
