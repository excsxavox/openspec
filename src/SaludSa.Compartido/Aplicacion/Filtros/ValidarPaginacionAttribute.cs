using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SaludSa.Compartido.Aplicacion.Contratos;

namespace SaludSa.Compartido.Aplicacion.Filtros;

/// <summary>
/// Action Filter que valida automáticamente los parámetros de paginación (pagina y tamanoPagina) 
/// cuando se envían como query parameters.
/// 
/// Uso: Aplicar como atributo en el controlador o acción:
/// [ValidarPaginacion]
/// public async Task&lt;IActionResult&gt; MiEndpoint([FromQuery] int? pagina, [FromQuery] int? tamanoPagina)
/// 
/// Si los parámetros son inválidos, retorna automáticamente BadRequest con RespuestaApi.
/// Si son válidos o no están presentes, permite que la acción continúe.
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false)]
public class ValidarPaginacionAttribute : ActionFilterAttribute
{
    private const int TAMANO_PAGINA_MAXIMO = 100;
    private const int TAMANO_PAGINA_MINIMO = 1;
    private const int PAGINA_MINIMA = 1;

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var query = context.HttpContext.Request.Query;
        
        // Leer parámetros directamente de los query params
        var paginaQuery = query["pagina"].FirstOrDefault();
        var tamanoPaginaQuery = query["tamanoPagina"].FirstOrDefault();

        // Si ambos están vacíos, no hay paginación solicitada - permitir continuar
        if (string.IsNullOrEmpty(paginaQuery) && string.IsNullOrEmpty(tamanoPaginaQuery))
        {
            base.OnActionExecuting(context);
            return;
        }

        // Si solo uno está presente, es un error (deben venir ambos o ninguno)
        if ((string.IsNullOrEmpty(paginaQuery) && !string.IsNullOrEmpty(tamanoPaginaQuery)) || 
            (!string.IsNullOrEmpty(paginaQuery) && string.IsNullOrEmpty(tamanoPaginaQuery)))
        {
            var respuesta = RespuestaApi.Error(
                400, 
                "Los parámetros de paginación deben enviarse juntos: 'pagina' y 'tamanoPagina'",
                "Si deseas paginación, ambos parámetros son requeridos. Si no deseas paginación, omite ambos."
            );
            context.Result = new BadRequestObjectResult(respuesta);
            return;
        }

        // Ambos están presentes - validar que sean números enteros válidos
        if (!int.TryParse(paginaQuery, out var pagina))
        {
            var respuesta = RespuestaApi.Error(
                400,
                "Parámetro de paginación inválido",
                $"El parámetro 'pagina' debe ser un número entero válido. Valor recibido: '{paginaQuery}'"
            );
            context.Result = new BadRequestObjectResult(respuesta);
            return;
        }

        if (!int.TryParse(tamanoPaginaQuery, out var tamanoPagina))
        {
            var respuesta = RespuestaApi.Error(
                400,
                "Parámetro de paginación inválido",
                $"El parámetro 'tamanoPagina' debe ser un número entero válido. Valor recibido: '{tamanoPaginaQuery}'"
            );
            context.Result = new BadRequestObjectResult(respuesta);
            return;
        }

        // Validar rangos
        var errores = new List<string>();

        if (pagina < PAGINA_MINIMA)
        {
            errores.Add($"El parámetro 'pagina' debe ser mayor o igual a {PAGINA_MINIMA}. Valor recibido: {pagina}");
        }

        if (tamanoPagina < TAMANO_PAGINA_MINIMO)
        {
            errores.Add($"El parámetro 'tamanoPagina' debe ser mayor o igual a {TAMANO_PAGINA_MINIMO}. Valor recibido: {tamanoPagina}");
        }
        else if (tamanoPagina > TAMANO_PAGINA_MAXIMO)
        {
            errores.Add($"El parámetro 'tamanoPagina' no puede ser mayor a {TAMANO_PAGINA_MAXIMO}. Valor recibido: {tamanoPagina}");
        }

        // Si hay errores, retornar BadRequest
        if (errores.Count > 0)
        {
            var respuesta = RespuestaApi.Error(
                400,
                "Parámetros de paginación inválidos",
                errores
            );
            context.Result = new BadRequestObjectResult(respuesta);
            return;
        }

        // Actualizar ActionArguments con los valores validados (por si acaso)
        context.ActionArguments["pagina"] = pagina;
        context.ActionArguments["tamanoPagina"] = tamanoPagina;

        // Validación exitosa - continuar con la ejecución
        base.OnActionExecuting(context);
    }
}

