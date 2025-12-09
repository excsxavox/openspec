using SaludSa.Usuarios.Api.Grpc;
using SaludSa.Usuarios.Nucleo;
using SaludSa.Usuarios.Infraestructura;
using SaludSa.Compartido.Infraestructura;

var builder = WebApplication.CreateBuilder(args);

// ============================================
// CONFIGURACIÓN COMPARTIDA + KEY VAULT
// ============================================
builder.Configuration.AddJsonFile(
    Path.Combine(builder.Environment.ContentRootPath, "..", "..", "saludsa-compartido", "shared-settings.json"),
    optional: true,
    reloadOnChange: true);
builder.Configuration.AddKeyVaultIfConfigured();

// Configurar servicios
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// gRPC
builder.Services.AddGrpc();
builder.Services.AddGrpcReflection();

// Capas de la aplicación
builder.Services.AgregarInfraestructuraCompartida(builder.Configuration);
builder.Services.AgregarNucleoUsuarios();
builder.Services.AgregarInfraestructuraUsuarios(builder.Configuration);

// Logging y Auditoría con Event Grid
var servicioOrigen = builder.Configuration["Auditoria:ServicioOrigen"] ?? "SaludSa.Usuarios.Api";
builder.Services.AgregarLoggingEventGrid(builder.Configuration, servicioOrigen);

// CORS (para desarrollo)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader()
              .WithExposedHeaders("Grpc-Status", "Grpc-Message", "Grpc-Encoding", "Grpc-Accept-Encoding");
    });
});

var app = builder.Build();

// Configurar pipeline HTTP
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapGrpcReflectionService();
}

app.UseCors("AllowAll");
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Mapear servicios gRPC
app.MapGrpcService<UsuariosServicioGrpc>();

// Endpoint de salud para gRPC
app.MapGet("/", () => "Usuarios API con gRPC en puerto 5012. Use un cliente gRPC para conectarse.");

app.Run();
