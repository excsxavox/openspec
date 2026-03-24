using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="InfoClienteCatalogosHelper"/>.
/// </summary>
public class InfoClienteCatalogosHelperPruebasUnitarias
{
    #region ConstruirMapaDesdeCatalogo

    [Fact]
    public void ConstruirMapaDesdeCatalogo_Null_DeberiaRetornarDiccionarioVacio()
    {
        var resultado = InfoClienteCatalogosHelper.ConstruirMapaDesdeCatalogo(null);
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public void ConstruirMapaDesdeCatalogo_VariablesNull_DeberiaRetornarDiccionarioVacio()
    {
        var catalogo = new CatalogoCompleto { Codigo = "TEST", Variables = null! };
        var resultado = InfoClienteCatalogosHelper.ConstruirMapaDesdeCatalogo(catalogo);
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public void ConstruirMapaDesdeCatalogo_VariablesVacia_DeberiaRetornarDiccionarioVacio()
    {
        var catalogo = new CatalogoCompleto { Codigo = "TEST", Variables = new List<CatalogoVariable>() };
        var resultado = InfoClienteCatalogosHelper.ConstruirMapaDesdeCatalogo(catalogo);
        Assert.Empty(resultado);
    }

    [Fact]
    public void ConstruirMapaDesdeCatalogo_ConVariablesActivas_DeberiaIncluirPorGuidYCodigo()
    {
        var idGuid = Guid.NewGuid();
        var catalogo = new CatalogoCompleto
        {
            Codigo = "GEN",
            Variables = new List<CatalogoVariable>
            {
                new()
                {
                    IdCatalogoDetalles = idGuid,
                    CodigoVariable = "@prmMASCULINO",
                    Descripcion = "Masculino",
                    Orden = 1,
                    EstaActiva = true
                }
            }
        };

        var resultado = InfoClienteCatalogosHelper.ConstruirMapaDesdeCatalogo(catalogo);

        Assert.True(resultado.Count >= 1);
        Assert.True(resultado.TryGetValue(idGuid.ToString(), out var porGuid) && porGuid == "Masculino");
        // Código se normaliza: ToUpperInvariant + quitar @; "prm" solo en minúsculas → clave "PRMMASCULINO"
        Assert.Contains("Masculino", resultado.Values);
        Assert.True(resultado.ContainsKey("PRMMASCULINO"));
    }

    [Fact]
    public void ConstruirMapaDesdeCatalogo_VariableInactiva_NoDeberiaIncluirla()
    {
        var catalogo = new CatalogoCompleto
        {
            Variables = new List<CatalogoVariable>
            {
                new()
                {
                    IdCatalogoDetalles = Guid.NewGuid(),
                    CodigoVariable = "INACT",
                    Descripcion = "Inactivo",
                    Orden = 0,
                    EstaActiva = false
                }
            }
        };

        var resultado = InfoClienteCatalogosHelper.ConstruirMapaDesdeCatalogo(catalogo);

        Assert.Empty(resultado);
    }

    [Fact]
    public void ConstruirMapaDesdeCatalogo_DescripcionVacia_NoDeberiaIncluirla()
    {
        var catalogo = new CatalogoCompleto
        {
            Variables = new List<CatalogoVariable>
            {
                new()
                {
                    IdCatalogoDetalles = Guid.NewGuid(),
                    CodigoVariable = "VACIO",
                    Descripcion = "",
                    Orden = 0,
                    EstaActiva = true
                }
            }
        };

        var resultado = InfoClienteCatalogosHelper.ConstruirMapaDesdeCatalogo(catalogo);

        Assert.Empty(resultado);
    }

    #endregion

    #region ResolverNombreDesdeMapa

    [Fact]
    public void ResolverNombreDesdeMapa_CodigoNull_DeberiaRetornarNull()
    {
        var mapa = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["P1"] = "Provincia 1" };
        var resultado = InfoClienteCatalogosHelper.ResolverNombreDesdeMapa(null, mapa);
        Assert.Null(resultado);
    }

    [Fact]
    public void ResolverNombreDesdeMapa_MapaVacio_DeberiaRetornarNull()
    {
        var resultado = InfoClienteCatalogosHelper.ResolverNombreDesdeMapa("P1", new Dictionary<string, string>());
        Assert.Null(resultado);
    }

    [Fact]
    public void ResolverNombreDesdeMapa_CodigoExiste_DeberiaRetornarDescripcion()
    {
        var mapa = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["P1"] = "Pichincha" };
        var resultado = InfoClienteCatalogosHelper.ResolverNombreDesdeMapa("P1", mapa);
        Assert.Equal("Pichincha", resultado);
    }

    [Fact]
    public void ResolverNombreDesdeMapa_CodigoConNormalizacionAffinity_DeberiaEncontrarPorCodigoNorm()
    {
        // Normalización: Trim, ToUpperInvariant, quitar @ y "prm" → "@prmMASCULINO" → "PRMMASCULINO"
        var mapa = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["prmmasculino"] = "Masculino" };
        var resultado = InfoClienteCatalogosHelper.ResolverNombreDesdeMapa("@prmMASCULINO", mapa);
        Assert.Equal("Masculino", resultado);
    }

    [Fact]
    public void ResolverNombreDesdeMapa_CodigoNoExiste_DeberiaRetornarNull()
    {
        var mapa = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["P1"] = "Pichincha" };
        var resultado = InfoClienteCatalogosHelper.ResolverNombreDesdeMapa("NOEXISTE", mapa);
        Assert.Null(resultado);
    }

    #endregion

    #region ResolverDescripcionDesdeCatalogo

    [Fact]
    public void ResolverDescripcionDesdeCatalogo_CodigoNull_DeberiaRetornarNull()
    {
        var catalogo = new CatalogoCompleto
        {
            Variables = new List<CatalogoVariable>
            {
                new() { IdCatalogoDetalles = Guid.NewGuid(), Descripcion = "D", EstaActiva = true }
            }
        };
        var resultado = InfoClienteCatalogosHelper.ResolverDescripcionDesdeCatalogo(catalogo, null);
        Assert.Null(resultado);
    }

    [Fact]
    public void ResolverDescripcionDesdeCatalogo_CatalogoNull_DeberiaRetornarNull()
    {
        var resultado = InfoClienteCatalogosHelper.ResolverDescripcionDesdeCatalogo(null, "alguncodigo");
        Assert.Null(resultado);
    }

    [Fact]
    public void ResolverDescripcionDesdeCatalogo_CodigoEsGuidYExiste_DeberiaRetornarDescripcion()
    {
        var id = Guid.NewGuid();
        var catalogo = new CatalogoCompleto
        {
            Variables = new List<CatalogoVariable>
            {
                new() { IdCatalogoDetalles = id, CodigoVariable = "C1", Descripcion = "Descripcion Uno", Orden = 0, EstaActiva = true }
            }
        };

        var resultado = InfoClienteCatalogosHelper.ResolverDescripcionDesdeCatalogo(catalogo, id.ToString());

        Assert.Equal("Descripcion Uno", resultado);
    }

    [Fact]
    public void ResolverDescripcionDesdeCatalogo_CodigoNoEsGuid_DeberiaResolverPorMapa()
    {
        var catalogo = new CatalogoCompleto
        {
            Variables = new List<CatalogoVariable>
            {
                new() { IdCatalogoDetalles = Guid.NewGuid(), CodigoVariable = "MASC", Descripcion = "Masculino", Orden = 0, EstaActiva = true }
            }
        };

        var resultado = InfoClienteCatalogosHelper.ResolverDescripcionDesdeCatalogo(catalogo, "MASC");

        Assert.Equal("Masculino", resultado);
    }

    #endregion

    #region MapearMapaAOpciones

    [Fact]
    public void MapearMapaAOpciones_ConEntradas_DeberiaRetornarOpcionesSinKeyIgualAValue()
    {
        var mapa = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["p1"] = "Pichincha",
            ["p2"] = "Guayas"
        };

        var resultado = InfoClienteCatalogosHelper.MapearMapaAOpciones(mapa);

        Assert.True(resultado.Count >= 2);
        Assert.Contains(resultado, o => o.Value == "p1" && o.Label == "Pichincha");
        Assert.Contains(resultado, o => o.Value == "p2" && o.Label == "Guayas");
    }

    [Fact]
    public void MapearMapaAOpciones_KeyIgualAValue_NoDeberiaIncluirla()
    {
        var mapa = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["igual"] = "igual"
        };

        var resultado = InfoClienteCatalogosHelper.MapearMapaAOpciones(mapa);

        Assert.Empty(resultado);
    }

    [Fact]
    public void MapearMapaAOpciones_MapaVacio_DeberiaRetornarListaVacia()
    {
        var resultado = InfoClienteCatalogosHelper.MapearMapaAOpciones(new Dictionary<string, string>());
        Assert.Empty(resultado);
    }

    #endregion

    #region MapearCatalogoAOpciones

    [Fact]
    public void MapearCatalogoAOpciones_CatalogoNull_DeberiaRetornarListaVacia()
    {
        var resultado = InfoClienteCatalogosHelper.MapearCatalogoAOpciones(null);
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public void MapearCatalogoAOpciones_VariablesNull_DeberiaRetornarListaVacia()
    {
        var catalogo = new CatalogoCompleto { Codigo = "T", Variables = null! };
        var resultado = InfoClienteCatalogosHelper.MapearCatalogoAOpciones(catalogo);
        Assert.Empty(resultado);
    }

    [Fact]
    public void MapearCatalogoAOpciones_ConVariablesActivas_DeberiaRetornarOpciones()
    {
        var catalogo = new CatalogoCompleto
        {
            Variables = new List<CatalogoVariable>
            {
                new() { CodigoVariable = "@prmM", Descripcion = "Masculino", Orden = 0, EstaActiva = true },
                new() { CodigoVariable = "@prmF", Descripcion = "Femenino", Orden = 1, EstaActiva = true }
            }
        };

        var resultado = InfoClienteCatalogosHelper.MapearCatalogoAOpciones(catalogo);

        Assert.Equal(2, resultado.Count);
        Assert.Contains(resultado, o => o.Label == "Masculino");
        Assert.Contains(resultado, o => o.Label == "Femenino");
    }

    [Fact]
    public void MapearCatalogoAOpciones_VariableInactiva_NoDeberiaIncluirla()
    {
        var catalogo = new CatalogoCompleto
        {
            Variables = new List<CatalogoVariable>
            {
                new() { CodigoVariable = "ACT", Descripcion = "Activo", Orden = 0, EstaActiva = true },
                new() { CodigoVariable = "INACT", Descripcion = "Inactivo", Orden = 1, EstaActiva = false }
            }
        };

        var resultado = InfoClienteCatalogosHelper.MapearCatalogoAOpciones(catalogo);

        Assert.Single(resultado);
        Assert.Equal("Activo", resultado[0].Label);
    }

    #endregion

    #region FiltrarSoloOpcionesConId

    [Fact]
    public void FiltrarSoloOpcionesConId_Null_DeberiaRetornarListaVacia()
    {
        var resultado = InfoClienteCatalogosHelper.FiltrarSoloOpcionesConId(null!);
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public void FiltrarSoloOpcionesConId_ListaVacia_DeberiaRetornarListaVacia()
    {
        var resultado = InfoClienteCatalogosHelper.FiltrarSoloOpcionesConId(new List<OpcionSelectDto>());
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public void FiltrarSoloOpcionesConId_OpcionesSinGuid_DeberiaRetornarListaVacia()
    {
        var opciones = new List<OpcionSelectDto>
        {
            new() { Value = "codigo1", Label = "Opción 1" },
            new() { Value = "no-guid", Label = "Opción 2" }
        };
        var resultado = InfoClienteCatalogosHelper.FiltrarSoloOpcionesConId(opciones);
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public void FiltrarSoloOpcionesConId_OpcionesConGuid_DeberiaRetornarSoloLasConGuid()
    {
        var id1 = Guid.NewGuid();
        var id2 = Guid.NewGuid();
        var opciones = new List<OpcionSelectDto>
        {
            new() { Value = id1.ToString(), Label = "Pichincha" },
            new() { Value = "no-guid", Label = "Otro" },
            new() { Value = id2.ToString(), Label = "Guayas" }
        };
        var resultado = InfoClienteCatalogosHelper.FiltrarSoloOpcionesConId(opciones);
        Assert.Equal(2, resultado.Count);
        Assert.Contains(resultado, o => o.Value == id1.ToString() && o.Label == "Pichincha");
        Assert.Contains(resultado, o => o.Value == id2.ToString() && o.Label == "Guayas");
    }

    [Fact]
    public void FiltrarSoloOpcionesConId_DuplicadosPorLabel_DeberiaRetornarUnaPorLabel()
    {
        var id1 = Guid.NewGuid();
        var id2 = Guid.NewGuid();
        var opciones = new List<OpcionSelectDto>
        {
            new() { Value = id1.ToString(), Label = "Pichincha" },
            new() { Value = id2.ToString(), Label = "pichincha" }
        };
        var resultado = InfoClienteCatalogosHelper.FiltrarSoloOpcionesConId(opciones);
        Assert.Single(resultado);
    }

    [Fact]
    public void FiltrarSoloOpcionesConId_LabelNull_DeberiaAgruparYRetornarUnElemento()
    {
        var id = Guid.NewGuid();
        var opciones = new List<OpcionSelectDto>
        {
            new() { Value = id.ToString(), Label = null! }
        };
        var resultado = InfoClienteCatalogosHelper.FiltrarSoloOpcionesConId(opciones);
        Assert.Single(resultado);
        Assert.Equal(id.ToString(), resultado[0].Value);
    }

    #endregion

    #region GenerarTiposTelefono

    [Fact]
    public void GenerarTiposTelefono_DeberiaRetornarCincoOpciones()
    {
        var resultado = InfoClienteCatalogosHelper.GenerarTiposTelefono();

        Assert.Equal(5, resultado.Count);
        Assert.Contains(resultado, o => o.Value == "09" && o.Label == "09 - Celular");
        Assert.Contains(resultado, o => o.Value == "02-pichincha" && o.Label == "02 - Pichincha");
        Assert.Contains(resultado, o => o.Value == "03-azuay" && o.Label == "03 - Azuay");
        Assert.Contains(resultado, o => o.Value == "04-guayas" && o.Label == "04 - Guayas");
        Assert.Contains(resultado, o => o.Value == "05-otros" && o.Label == "05 - Otros");
    }

    #endregion

    #region NormalizarCodigoTipoDireccion

    [Fact]
    public void NormalizarCodigoTipoDireccion_Null_DeberiaRetornarVacio()
    {
        Assert.Equal(string.Empty, InfoClienteCatalogosHelper.NormalizarCodigoTipoDireccion(null));
    }

    [Fact]
    public void NormalizarCodigoTipoDireccion_ConAffinity_DeberiaQuitarArrobaYGuiones()
    {
        // Tras ToUpperInvariant solo se elimina el literal "prm" en minúsculas; el prefijo queda "PRM".
        var resultado = InfoClienteCatalogosHelper.NormalizarCodigoTipoDireccion(" @prm_DOM_X ");
        Assert.Equal("PRMDOMX", resultado);
    }

    #endregion

    #region ResolverCodigosTipoDireccionNormalizados

    [Fact]
    public void ResolverCodigosTipoDireccionNormalizados_CatalogoNull_DeberiaRetornarVacio()
    {
        var r = InfoClienteCatalogosHelper.ResolverCodigosTipoDireccionNormalizados(null, Guid.NewGuid().ToString());
        Assert.NotNull(r);
        Assert.Empty(r);
    }

    [Fact]
    public void ResolverCodigosTipoDireccionNormalizados_IdVacio_DeberiaRetornarVacio()
    {
        var catalogo = new CatalogoCompleto
        {
            Variables = new List<CatalogoVariable>
            {
                new()
                {
                    IdCatalogoDetalles = Guid.NewGuid(),
                    CodigoVariable = "DOM",
                    Descripcion = "Domicilio",
                    Orden = 0,
                    EstaActiva = true
                }
            }
        };
        Assert.Empty(InfoClienteCatalogosHelper.ResolverCodigosTipoDireccionNormalizados(catalogo, "   "));
    }

    [Fact]
    public void ResolverCodigosTipoDireccionNormalizados_PorGuid_DeberiaIncluirCodigoYDescripcionDistintos()
    {
        var id = Guid.NewGuid();
        var catalogo = new CatalogoCompleto
        {
            Variables = new List<CatalogoVariable>
            {
                new()
                {
                    IdCatalogoDetalles = id,
                    CodigoVariable = "LAB",
                    Descripcion = "Domicilio",
                    Orden = 0,
                    EstaActiva = true
                }
            }
        };

        var codigos = InfoClienteCatalogosHelper.ResolverCodigosTipoDireccionNormalizados(catalogo, id.ToString());

        Assert.Equal(2, codigos.Count);
        Assert.Contains("LAB", codigos);
        Assert.Contains("DOMICILIO", codigos);
    }

    [Fact]
    public void ResolverCodigosTipoDireccionNormalizados_CodigoYDescripcionMismaNormalizacion_DeberiaDedup()
    {
        var id = Guid.NewGuid();
        var catalogo = new CatalogoCompleto
        {
            Variables = new List<CatalogoVariable>
            {
                new()
                {
                    IdCatalogoDetalles = id,
                    CodigoVariable = "MISMO",
                    Descripcion = "mismo",
                    Orden = 0,
                    EstaActiva = true
                }
            }
        };

        var codigos = InfoClienteCatalogosHelper.ResolverCodigosTipoDireccionNormalizados(catalogo, id.ToString());

        Assert.Single(codigos);
        Assert.Equal("MISMO", codigos[0]);
    }

    [Fact]
    public void ResolverCodigosTipoDireccionNormalizados_PorTextoNoGuid_DeberiaBuscarPorCodigoNormalizado()
    {
        var catalogo = new CatalogoCompleto
        {
            Variables = new List<CatalogoVariable>
            {
                new()
                {
                    IdCatalogoDetalles = Guid.NewGuid(),
                    CodigoVariable = "LABORAL",
                    Descripcion = "Laboral",
                    Orden = 0,
                    EstaActiva = true
                }
            }
        };

        var codigos = InfoClienteCatalogosHelper.ResolverCodigosTipoDireccionNormalizados(catalogo, "laboral");

        Assert.Contains("LABORAL", codigos);
    }

    #endregion

    #region ResolverCodigoTipoDireccionNormalizado

    [Fact]
    public void ResolverCodigoTipoDireccionNormalizado_SinCoincidencia_DeberiaRetornarNull()
    {
        var catalogo = new CatalogoCompleto { Variables = new List<CatalogoVariable>() };
        Assert.Null(InfoClienteCatalogosHelper.ResolverCodigoTipoDireccionNormalizado(catalogo, Guid.NewGuid().ToString()));
    }

    [Fact]
    public void ResolverCodigoTipoDireccionNormalizado_ConCodigos_DeberiaRetornarPrimero()
    {
        var id = Guid.NewGuid();
        var catalogo = new CatalogoCompleto
        {
            Variables = new List<CatalogoVariable>
            {
                new()
                {
                    IdCatalogoDetalles = id,
                    CodigoVariable = "A",
                    Descripcion = "B",
                    Orden = 0,
                    EstaActiva = true
                }
            }
        };

        var primero = InfoClienteCatalogosHelper.ResolverCodigoTipoDireccionNormalizado(catalogo, id.ToString());

        Assert.Equal("A", primero);
    }

    #endregion

    #region ConstruirMapaDesdeCatalogo claves duplicadas

    [Fact]
    public void ConstruirMapaDesdeCatalogo_ClavesDuplicadas_DeberiaQuedarUltimoValor()
    {
        var id = Guid.NewGuid();
        var catalogo = new CatalogoCompleto
        {
            Variables = new List<CatalogoVariable>
            {
                new()
                {
                    IdCatalogoDetalles = id,
                    CodigoVariable = "DUP",
                    Descripcion = "Primero",
                    Orden = 0,
                    EstaActiva = true
                },
                new()
                {
                    IdCatalogoDetalles = id,
                    CodigoVariable = "DUP",
                    Descripcion = "Segundo",
                    Orden = 1,
                    EstaActiva = true
                }
            }
        };

        var mapa = InfoClienteCatalogosHelper.ConstruirMapaDesdeCatalogo(catalogo);

        Assert.Equal("Segundo", mapa[id.ToString()]);
        Assert.Equal("Segundo", mapa["DUP"]);
    }

    #endregion

    #region ResolverDescripcionDesdeCatalogo ramas adicionales

    [Fact]
    public void ResolverDescripcionDesdeCatalogo_GuidInactivo_DeberiaRetornarNull()
    {
        var id = Guid.NewGuid();
        var catalogo = new CatalogoCompleto
        {
            Variables = new List<CatalogoVariable>
            {
                new()
                {
                    IdCatalogoDetalles = id,
                    CodigoVariable = "X",
                    Descripcion = "Inactivo",
                    Orden = 0,
                    EstaActiva = false
                }
            }
        };

        Assert.Null(InfoClienteCatalogosHelper.ResolverDescripcionDesdeCatalogo(catalogo, id.ToString()));
    }

    #endregion

    #region MapearCatalogoAOpciones ramas adicionales

    [Fact]
    public void MapearCatalogoAOpciones_CodigoReservadoGeneros_DeberiaUsarGuidComoValue()
    {
        var id = Guid.NewGuid();
        var catalogo = new CatalogoCompleto
        {
            Variables = new List<CatalogoVariable>
            {
                new()
                {
                    IdCatalogoDetalles = id,
                    CodigoVariable = "generos",
                    Descripcion = "Género catálogo",
                    Orden = 0,
                    EstaActiva = true
                }
            }
        };

        var opciones = InfoClienteCatalogosHelper.MapearCatalogoAOpciones(catalogo);

        Assert.Single(opciones);
        Assert.Equal(id.ToString("D").ToLowerInvariant(), opciones[0].Value);
        Assert.Equal("Género catálogo", opciones[0].Label);
    }

    [Fact]
    public void MapearCatalogoAOpciones_SinCodigoConId_DeberiaUsarGuidMinusculas()
    {
        var id = Guid.NewGuid();
        var catalogo = new CatalogoCompleto
        {
            Variables = new List<CatalogoVariable>
            {
                new()
                {
                    IdCatalogoDetalles = id,
                    CodigoVariable = "",
                    Descripcion = "Solo id",
                    Orden = 0,
                    EstaActiva = true
                }
            }
        };

        var opciones = InfoClienteCatalogosHelper.MapearCatalogoAOpciones(catalogo);

        Assert.Single(opciones);
        Assert.Equal(id.ToString("D").ToLowerInvariant(), opciones[0].Value);
    }

    [Fact]
    public void MapearCatalogoAOpciones_CodigoNoReservadoSinId_DeberiaUsarCodigoComoValue()
    {
        var catalogo = new CatalogoCompleto
        {
            Variables = new List<CatalogoVariable>
            {
                new()
                {
                    IdCatalogoDetalles = null,
                    CodigoVariable = "customcode",
                    Descripcion = "Custom",
                    Orden = 0,
                    EstaActiva = true
                }
            }
        };

        var opciones = InfoClienteCatalogosHelper.MapearCatalogoAOpciones(catalogo);

        Assert.Single(opciones);
        Assert.Equal("customcode", opciones[0].Value);
        Assert.Equal("Custom", opciones[0].Label);
    }

    #endregion

    #region MapearMapaAOpciones

    [Fact]
    public void MapearMapaAOpciones_ClaveVacia_NoDeberiaIncluirla()
    {
        var mapa = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [""] = "Sin clave",
            ["ok"] = "Valor"
        };

        var resultado = InfoClienteCatalogosHelper.MapearMapaAOpciones(mapa);

        Assert.DoesNotContain(resultado, o => o.Label == "Sin clave");
        Assert.Contains(resultado, o => o.Value == "ok" && o.Label == "Valor");
    }

    #endregion

    #region CatalogosParaInfo

    [Fact]
    public void CatalogosParaInfo_Record_DeberiaAlmacenarMapas()
    {
        var mapaProv = new Dictionary<string, string> { ["P1"] = "Pichincha" };
        var mapaCiud = new Dictionary<string, string> { ["C1"] = "Quito" };
        var catalogos = new InfoClienteCatalogosHelper.CatalogosParaInfo(
            mapaProv,
            mapaCiud,
            new Dictionary<string, string>(),
            new Dictionary<string, string>(),
            new Dictionary<string, string>(),
            new Dictionary<string, string>(),
            new Dictionary<string, string>());

        Assert.Same(mapaProv, catalogos.MapaProvincias);
        Assert.Same(mapaCiud, catalogos.MapaCiudades);
    }

    #endregion
}
