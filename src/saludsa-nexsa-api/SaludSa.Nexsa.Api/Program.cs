using Microsoft.OpenApi.Models;
using SaludSa.Nexsa.Core;
using SaludSa.Nexsa.Infraestructura;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
    });
builder.Services.AddEndpointsApiExplorer();

builder.Services.AgregarNucleoNexsa();
builder.Services.AgregarInfraestructuraNexsa(builder.Configuration);

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "API Nexsa - Productos y Transacciones",
        Version = "v1",
        Description = "API para listar, crear, modificar y eliminar productos y transacciones con paginación y filtros dinámicos."
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "API Nexsa v1");
        options.RoutePrefix = string.Empty;
    });
}

app.UseRouting();
app.UseAuthorization();
app.MapControllers();

app.MapGet("/", () => Results.Ok(new
{
    Mensaje = "API Nexsa - Productos y Transacciones",
    Version = "1.0.0",
    Documentacion = "/swagger",
    Endpoints = new
    {
        Productos = "/api/nexsa/v1/productos",
        Transacciones = "/api/nexsa/v1/transacciones"
    }
}))
.AllowAnonymous()
.WithName("Root")
.ExcludeFromDescription();

await app.RunAsync();
