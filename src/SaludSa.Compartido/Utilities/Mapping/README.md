# AutoMapper - Guía de Uso

Esta carpeta contiene utilidades para facilitar el uso de AutoMapper en el proyecto.

## Componentes

### 1. `DateTimeToStringConverter.cs`
Converter que convierte `DateTime?` a `string?` usando `Formato.DateTimeToString`.

### 2. `MappingExtensions.cs`
Extensiones que simplifican la configuración común de AutoMapper.

### 3. `ReporteVentasMappingProfile.cs` (en el proyecto de Reportes)
Ejemplo de cómo configurar un perfil de mapeo.

## Guía de Uso

### Configuración Básica

1. **Agregar AutoMapper al proyecto** (ya está en `SaludSa.Compartido`):
   ```xml
   <PackageReference Include="AutoMapper" Version="12.0.1" />
   <PackageReference Include="AutoMapper.Extensions.Microsoft.DependencyInjection" Version="12.0.1" />
   ```

2. **Registrar AutoMapper en el DI**:
   ```csharp
   services.AddAutoMapper(typeof(TuPerfilMappingProfile));
   ```

3. **Crear un perfil de mapeo**:
   ```csharp
   public class TuPerfilMappingProfile : Profile
   {
       public TuPerfilMappingProfile()
       {
           CreateMap<EntidadOrigen, DtoDestino>()
               .AutoMapDateTimeToString()
               .IgnoreNonMatchingProperties();
       }
   }
   ```

4. **Usar en el código**:
   ```csharp
   public class TuRepositorio
   {
       private readonly IMapper _mapper;
       
       public TuRepositorio(IMapper mapper)
       {
           _mapper = mapper;
       }
       
       public List<DtoDestino> ObtenerDatos()
       {
           var entidades = // ... obtener de BD
           return _mapper.Map<List<DtoDestino>>(entidades);
       }
   }
   ```

## Ejemplos de Mapeos

### 1. Mapeo Automático (mismo nombre)
Si las propiedades tienen el mismo nombre, se mapean automáticamente:
```csharp
// Origen
public class Entidad { public string Nombre { get; set; } }

// Destino
public class Dto { public string Nombre { get; set; } }

// Se mapea automáticamente: Entidad.Nombre → Dto.Nombre
```

### 2. Mapear a Otro Nombre de Campo
```csharp
CreateMap<DetalleVenta, ReporteVentasItemDto>()
    .ForMember(dest => dest.IdVendedor, opt => opt.MapFrom(src => src.IdentificacionVendedor))
    // Mapea: DetalleVenta.IdentificacionVendedor → ReporteVentasItemDto.IdVendedor
```

### 3. Conversión de Tipo de Dato

#### DateTime? → string?
```csharp
// Opción 1: Usar la extensión automática (recomendado)
.AutoMapDateTimeToString()  // Detecta y convierte automáticamente

// Opción 2: Manual para un campo específico
.ForMember(dest => dest.FechaTexto, opt => opt.MapFrom(src => 
    Formato.DateTimeToString(src.Fecha)))
```

#### int? → string?
```csharp
.ForMember(dest => dest.IdTexto, opt => opt.MapFrom(src => 
    src.Id.HasValue ? src.Id.Value.ToString() : null))
```

#### decimal? → string? (formateado)
```csharp
.ForMember(dest => dest.MontoFormateado, opt => opt.MapFrom(src => 
    src.MontoPago.HasValue ? $"${src.MontoPago:N2}" : null))
```

### 4. Concatenar Campos
```csharp
.ForMember(dest => dest.NombreCompleto, opt => opt.MapFrom(src => 
    $"{src.Nombre} {src.Apellido}"))
```

### 5. Mapeo Condicional
```csharp
.ForMember(dest => dest.EstadoTexto, opt => opt.MapFrom(src => 
    src.EsActivo ? "Activo" : "Inactivo"))

.ForMember(dest => dest.Categoria, opt => opt.MapFrom(src => 
    src.Edad >= 18 ? "Adulto" : "Menor"))
```

### 6. Ignorar un Campo Específico
```csharp
.ForMember(dest => dest.CampoSecreto, opt => opt.Ignore())
```

### 7. Mapeo Completo con Varias Personalizaciones
```csharp
CreateMap<DetalleVenta, ReporteVentasItemDto>()
    // Extensiones automáticas
    .AutoMapDateTimeToString()
    .IgnoreNonMatchingProperties()
    
    // Mapeos personalizados
    .ForMember(dest => dest.IdVendedor, opt => opt.MapFrom(src => src.IdentificacionVendedor))
    .ForMember(dest => dest.MontoFormateado, opt => opt.MapFrom(src => 
        src.MontoPago.HasValue ? $"${src.MontoPago:N2}" : null))
    .ForMember(dest => dest.CampoInterno, opt => opt.Ignore());
```

## Extensiones Disponibles

### `.AutoMapDateTimeToString()`
- **Qué hace**: Detecta automáticamente propiedades `DateTime?` o `DateTime` en el origen que tengan correspondencia `string?` en el destino con el mismo nombre.
- **Cuándo usar**: Cuando tienes campos de fecha que necesitas convertir a string usando `Formato.DateTimeToString`.
- **Ejemplo**: `DetalleVenta.CmpFechaVenta (DateTime?)` → `ReporteVentasItemDto.CmpFechaVenta (string?)`

### `.IgnoreNonMatchingProperties()`
- **Qué hace**: Ignora automáticamente propiedades del destino que no existen en el origen.
- **Cuándo usar**: Cuando el DTO tiene campos adicionales que no vienen de la entidad.
- **Ejemplo**: Evita errores si `Dto` tiene `CampoExtra` pero `Entidad` no lo tiene.

## Buenas Prácticas

1. **Usa las extensiones automáticas primero**: `.AutoMapDateTimeToString()` e `.IgnoreNonMatchingProperties()` cubren la mayoría de casos.

2. **Configura mapeos personalizados después**: Los mapeos personalizados con `.ForMember()` tienen prioridad sobre los automáticos.

3. **Orden de configuración**:
   ```csharp
   CreateMap<Origen, Destino>()
       .AutoMapDateTimeToString()        // 1. Extensiones automáticas primero
       .IgnoreNonMatchingProperties()      // 2. Ignorar campos extra
       .ForMember(...)                    // 3. Mapeos personalizados después
       .ForMember(...);                   // 4. Más personalizaciones
   ```

4. **Documenta mapeos complejos**: Si un mapeo tiene lógica de negocio compleja, agrega comentarios explicativos.

5. **Usa nombres descriptivos**: Los nombres de los perfiles deben ser claros: `ReporteVentasMappingProfile`, `UsuarioMappingProfile`, etc.

## Solución de Problemas

### Error: "Unmapped members were found"
**Causa**: El destino tiene propiedades que no están mapeadas y no están siendo ignoradas.
**Solución**: Agrega `.IgnoreNonMatchingProperties()` o ignora manualmente con `.ForMember(dest => dest.Campo, opt => opt.Ignore())`

### Error: "Cannot convert DateTime? to string?"
**Causa**: Tienes un campo DateTime? que necesita convertirse a string? pero no está configurado.
**Solución**: Agrega `.AutoMapDateTimeToString()` o configura manualmente con `.ForMember()`

### El mapeo no funciona como espero
**Causa**: Puede haber un conflicto entre mapeo automático y personalizado.
**Solución**: Los mapeos personalizados tienen prioridad. Verifica el orden de configuración.

## Referencias

- [Documentación oficial de AutoMapper](https://docs.automapper.org/)
- Ver `ReporteVentasMappingProfile.cs` para un ejemplo completo de implementación.

