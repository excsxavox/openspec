#!/usr/bin/env python3
"""
Generador de Microservicios SaludSa - Versión Simplificada
Crea solo la estructura básica con un controlador de health check.
"""

import sys
import os
import argparse
import subprocess
from pathlib import Path


class MicroserviceGenerator:
    def __init__(self, nombre, con_compartido=False):
        self.nombre = nombre
        self.nombre_lower = nombre.lower()
        self.nombre_kebab = self._to_kebab_case(nombre)
        self.con_compartido = con_compartido
        
        # Paths
        self.root_path = Path(__file__).parent.parent
        self.modulo_path = self.root_path / "src" / f"saludsa-{self.nombre_kebab}-api"
        self.tests_path = self.root_path / "tests" / f"saludsa-{self.nombre_kebab}-api"
        
        print("\n" + "=" * 50)
        print("  Generador de Microservicios SaludSa")
        print("=" * 50 + "\n")
        print(f"Nombre: {self.nombre}")
        print(f"Carpeta: saludsa-{self.nombre_kebab}-api")
        print(f"Con Compartido: {con_compartido}\n")
        
        # Verificar que no existe
        if self.modulo_path.exists():
            print(f"❌ ERROR: El microservicio '{nombre}' ya existe en {self.modulo_path}")
            sys.exit(1)
    
    @staticmethod
    def _to_kebab_case(text):
        """Convierte PascalCase a kebab-case"""
        result = []
        for i, char in enumerate(text):
            if char.isupper() and i > 0:
                result.append('-')
            result.append(char.lower())
        return ''.join(result)
    
    def crear_estructura(self):
        """Crea la estructura de carpetas"""
        print("📁 Creando estructura de carpetas...\n")
        
        carpetas = [
            # API
            self.modulo_path / f"SaludSa.{self.nombre}.Api",
            self.modulo_path / f"SaludSa.{self.nombre}.Api" / "PuntosFinales" / self.nombre / "v1",
            self.modulo_path / f"SaludSa.{self.nombre}.Api" / "PuntosFinales" / "Salud" / "v1",
            self.modulo_path / f"SaludSa.{self.nombre}.Api" / "Properties",
            
            # Core
            self.modulo_path / f"SaludSa.{self.nombre}.Core",
            self.modulo_path / f"SaludSa.{self.nombre}.Core" / "Dominio",
            self.modulo_path / f"SaludSa.{self.nombre}.Core" / "Aplicacion",
            self.modulo_path / f"SaludSa.{self.nombre}.Core" / "Puertos",
            
            # Infraestructura
            self.modulo_path / f"SaludSa.{self.nombre}.Infraestructura",
            
            # Tests
            self.tests_path / f"SaludSa.{self.nombre}.Core.PruebasUnitarias",
        ]
        
        for carpeta in carpetas:
            carpeta.mkdir(parents=True, exist_ok=True)
            # Crear .keep para no perder carpetas vacías
            keep_file = carpeta / ".keep"
            keep_file.touch()
            print(f"  ✓ {carpeta.relative_to(self.root_path)}")
    
    def generar_archivos(self):
        """Genera los archivos necesarios"""
        print("\n📝 Generando archivos...\n")
        
        # API
        print("  [API]")
        self._crear_archivo_api_csproj()
        self._crear_program_cs()
        self._crear_appsettings()
        self._crear_dockerfile()
        self._crear_salud_controlador()
        
        # Core
        print("  [Core]")
        self._crear_core_csproj()
        
        # Infraestructura
        print("  [Infraestructura]")
        self._crear_infra_csproj()
        
        # Tests
        print("  [Tests]")
        self._crear_tests_csproj()
        
        # Solución
        print("  [Solución]")
        self._crear_sln()
    
    def _crear_archivo(self, path, contenido):
        """Crea un archivo con el contenido especificado"""
        path.parent.mkdir(parents=True, exist_ok=True)
        with open(path, 'w', encoding='utf-8') as f:
            f.write(contenido)
        print(f"    ✓ {path.name}")
    
    def _crear_archivo_api_csproj(self):
        contenido = f"""<Project Sdk="Microsoft.NET.Sdk.Web">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
    <NoWarn>$(NoWarn);1591</NoWarn>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Swashbuckle.AspNetCore" Version="6.7.3" />
    <PackageReference Include="Microsoft.OpenApi" Version="1.6.14" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\\SaludSa.{self.nombre}.Core\\SaludSa.{self.nombre}.Core.csproj" />
    <ProjectReference Include="..\\SaludSa.{self.nombre}.Infraestructura\\SaludSa.{self.nombre}.Infraestructura.csproj" />
  </ItemGroup>
"""
        if self.con_compartido:
            contenido += f"""
  <ItemGroup>
    <ProjectReference Include="..\\..\\saludsa-compartido\\SaludSa.Compartido\\SaludSa.Compartido.csproj" />
  </ItemGroup>
"""
        contenido += "\n</Project>\n"
        path = self.modulo_path / f"SaludSa.{self.nombre}.Api" / f"SaludSa.{self.nombre}.Api.csproj"
        self._crear_archivo(path, contenido)
    
    def _crear_program_cs(self):
        contenido = f"""using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{{
    options.SwaggerDoc("v1", new OpenApiInfo
    {{
        Title = "API {self.nombre} - SaludSa",
        Version = "v1",
        Description = "API de {self.nombre.lower()} para SaludSa"
    }});

    var xmlFile = $"{{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {{
        options.IncludeXmlComments(xmlPath);
    }}
}});

builder.Services.AddCors(options =>
{{
    options.AddPolicy("PermitirTodo", policy =>
    {{
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    }});
}});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {{
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "API {self.nombre} SaludSa v1");
        options.RoutePrefix = string.Empty;
    }});
}}

app.UseHttpsRedirection();
app.UseCors("PermitirTodo");
app.UseAuthorization();
app.MapControllers();

app.MapGet("/", () => Results.Ok(new
{{
    Mensaje = "API {self.nombre} SaludSa",
    Version = "1.0.0",
    Documentacion = "/swagger",
    Timestamp = DateTime.Now
}}))
.WithName("Root")
.WithTags("Info")
.ExcludeFromDescription();

app.Run();
"""
        path = self.modulo_path / f"SaludSa.{self.nombre}.Api" / "Program.cs"
        self._crear_archivo(path, contenido)
    
    def _crear_appsettings(self):
        json_content = """{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}
"""
        path = self.modulo_path / f"SaludSa.{self.nombre}.Api" / "appsettings.json"
        self._crear_archivo(path, json_content)
        
        path_dev = self.modulo_path / f"SaludSa.{self.nombre}.Api" / "appsettings.Development.json"
        self._crear_archivo(path_dev, json_content)
    
    def _crear_dockerfile(self):
        contenido = f"""FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["saludsa-{self.nombre_kebab}-api/SaludSa.{self.nombre}.Api/SaludSa.{self.nombre}.Api.csproj", "saludsa-{self.nombre_kebab}-api/SaludSa.{self.nombre}.Api/"]
RUN dotnet restore "saludsa-{self.nombre_kebab}-api/SaludSa.{self.nombre}.Api/SaludSa.{self.nombre}.Api.csproj"
COPY . .
WORKDIR "/src/saludsa-{self.nombre_kebab}-api/SaludSa.{self.nombre}.Api"
RUN dotnet build "SaludSa.{self.nombre}.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "SaludSa.{self.nombre}.Api.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "SaludSa.{self.nombre}.Api.dll"]
"""
        path = self.modulo_path / f"SaludSa.{self.nombre}.Api" / "Dockerfile"
        self._crear_archivo(path, contenido)
    
    def _crear_salud_controlador(self):
        contenido = f"""using Microsoft.AspNetCore.Mvc;

namespace SaludSa.{self.nombre}.Api.PuntosFinales.Salud.v1;

[ApiController]
[Route("api/{self.nombre_lower}/v1")]
public class SaludControlador : ControllerBase
{{
    private readonly ILogger<SaludControlador> _logger;

    public SaludControlador(ILogger<SaludControlador> logger)
    {{
        _logger = logger;
    }}

    [HttpGet("salud")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult VerificarSalud()
    {{
        return Ok(new
        {{
            mensaje = "API {self.nombre} SaludSa funcionando correctamente",
            timestamp = DateTime.UtcNow,
            version = "1.0.0",
            servicio = "SaludSa.{self.nombre}.Api"
        }});
    }}
}}
"""
        path = self.modulo_path / f"SaludSa.{self.nombre}.Api" / "PuntosFinales" / "Salud" / "v1" / "SaludControlador.cs"
        self._crear_archivo(path, contenido)
    
    def _crear_core_csproj(self):
        contenido = f"""<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <RootNamespace>SaludSa.{self.nombre}.Core</RootNamespace>
  </PropertyGroup>

</Project>
"""
        path = self.modulo_path / f"SaludSa.{self.nombre}.Core" / f"SaludSa.{self.nombre}.Core.csproj"
        self._crear_archivo(path, contenido)
    
    def _crear_infra_csproj(self):
        contenido = f"""<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <RootNamespace>SaludSa.{self.nombre}.Infraestructura</RootNamespace>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="..\\SaludSa.{self.nombre}.Core\\SaludSa.{self.nombre}.Core.csproj" />
  </ItemGroup>

</Project>
"""
        path = self.modulo_path / f"SaludSa.{self.nombre}.Infraestructura" / f"SaludSa.{self.nombre}.Infraestructura.csproj"
        self._crear_archivo(path, contenido)
    
    def _crear_tests_csproj(self):
        contenido = f"""<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <IsPackable>false</IsPackable>
    <RootNamespace>SaludSa.{self.nombre}.Core.PruebasUnitarias</RootNamespace>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.11.1" />
    <PackageReference Include="xunit" Version="2.9.2" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.8.2" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\\..\\..\\src\\saludsa-{self.nombre_kebab}-api\\SaludSa.{self.nombre}.Core\\SaludSa.{self.nombre}.Core.csproj" />
  </ItemGroup>

</Project>
"""
        path = self.tests_path / f"SaludSa.{self.nombre}.Core.PruebasUnitarias" / f"SaludSa.{self.nombre}.Core.PruebasUnitarias.csproj"
        self._crear_archivo(path, contenido)
    
    def _crear_sln(self):
        import uuid
        
        api_guid = str(uuid.uuid4()).upper()
        core_guid = str(uuid.uuid4()).upper()
        infra_guid = str(uuid.uuid4()).upper()
        sln_guid = "FAE04EC0-301F-11D3-BF4B-00C04F79EFBC"
        
        contenido = f"""Microsoft Visual Studio Solution File, Format Version 12.00
# Visual Studio Version 17
VisualStudioVersion = 17.0.31903.59
MinimumVisualStudioVersion = 10.0.40219.1
Project("{{{sln_guid}}}") = "SaludSa.{self.nombre}.Api", "SaludSa.{self.nombre}.Api\\SaludSa.{self.nombre}.Api.csproj", "{{{api_guid}}}"
EndProject
Project("{{{sln_guid}}}") = "SaludSa.{self.nombre}.Core", "SaludSa.{self.nombre}.Core\\SaludSa.{self.nombre}.Core.csproj", "{{{core_guid}}}"
EndProject
Project("{{{sln_guid}}}") = "SaludSa.{self.nombre}.Infraestructura", "SaludSa.{self.nombre}.Infraestructura\\SaludSa.{self.nombre}.Infraestructura.csproj", "{{{infra_guid}}}"
EndProject
Global
	GlobalSection(SolutionConfigurationPlatforms) = preSolution
		Debug|Any CPU = Debug|Any CPU
		Release|Any CPU = Release|Any CPU
	EndGlobalSection
	GlobalSection(ProjectConfigurationPlatforms) = postSolution
		{{{api_guid}}}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
		{{{api_guid}}}.Debug|Any CPU.Build.0 = Debug|Any CPU
		{{{api_guid}}}.Release|Any CPU.ActiveCfg = Release|Any CPU
		{{{api_guid}}}.Release|Any CPU.Build.0 = Release|Any CPU
		{{{core_guid}}}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
		{{{core_guid}}}.Debug|Any CPU.Build.0 = Debug|Any CPU
		{{{core_guid}}}.Release|Any CPU.ActiveCfg = Release|Any CPU
		{{{core_guid}}}.Release|Any CPU.Build.0 = Release|Any CPU
		{{{infra_guid}}}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
		{{{infra_guid}}}.Debug|Any CPU.Build.0 = Debug|Any CPU
		{{{infra_guid}}}.Release|Any CPU.ActiveCfg = Release|Any CPU
		{{{infra_guid}}}.Release|Any CPU.Build.0 = Release|Any CPU
	EndGlobalSection
EndGlobal
"""
        path = self.modulo_path / f"SaludSa.{self.nombre}.Api.sln"
        self._crear_archivo(path, contenido)
    
    def compilar(self):
        """Compila la solución"""
        print("\n🔨 Compilando solución...")
        
        sln_path = self.modulo_path / f"SaludSa.{self.nombre}.Api.sln"
        result = subprocess.run(
            ["dotnet", "build", str(sln_path)],
            capture_output=True,
            text=True
        )
        
        if result.returncode == 0:
            print("✅ Compilación exitosa!\n")
            return True
        else:
            print("❌ Compilación con errores:")
            print(result.stdout)
            print(result.stderr)
            return False
    
    def generar(self):
        """Genera el microservicio completo"""
        self.crear_estructura()
        self.generar_archivos()
        
        if self.compilar():
            self._mostrar_resumen()
            return True
        else:
            return False
    
    def _mostrar_resumen(self):
        print("=" * 50)
        print("  ✅ MICROSERVICIO CREADO EXITOSAMENTE!")
        print("=" * 50 + "\n")
        print(f"📍 Ubicación: {self.modulo_path}\n")
        print("🚀 Para ejecutar:")
        print(f"  cd src\\saludsa-{self.nombre_kebab}-api")
        print(f"  dotnet run --project SaludSa.{self.nombre}.Api\n")
        print("📡 Endpoints disponibles:")
        print(f"  GET /api/{self.nombre_lower}/v1/salud - Health check\n")
        print("📂 Estructura creada:")
        print(f"  - SaludSa.{self.nombre}.Api/ → API principal")
        print(f"  - SaludSa.{self.nombre}.Core/ → Lógica de negocio")
        print(f"  - SaludSa.{self.nombre}.Infraestructura/ → Acceso a datos y servicios externos")
        print(f"  - tests/saludsa-{self.nombre_kebab}-api/ → Tests unitarios\n")


def main():
    parser = argparse.ArgumentParser(
        description="Generador de Microservicios SaludSa (versión simplificada)",
        formatter_class=argparse.RawDescriptionHelpFormatter,
        epilog="""
Ejemplos:
  python nuevo_microservicio.py Facturacion
  python nuevo_microservicio.py Facturacion --compartido
  python nuevo_microservicio.py Polizas --compartido
        """
    )
    
    parser.add_argument("nombre", help="Nombre del microservicio en PascalCase")
    parser.add_argument("--compartido", action="store_true", help="Agregar referencias al proyecto Compartido")
    
    args = parser.parse_args()
    
    try:
        generador = MicroserviceGenerator(
            args.nombre,
            con_compartido=args.compartido
        )
        
        if generador.generar():
            sys.exit(0)
        else:
            sys.exit(1)
    except Exception as e:
        print(f"❌ Error: {str(e)}", file=sys.stderr)
        sys.exit(1)


if __name__ == "__main__":
    main()
