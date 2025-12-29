using StackExchange.Redis;

Console.WriteLine("=== Eliminar Clave Específica de Redis ===");
Console.WriteLine();

var connectionString = "redis-grnexsa-dev.redis.cache.windows.net:6380,password=eR9XelUgxJjL3HMw95SWv3SXjcqkO6zwVAzCaNOkBCQ=,ssl=True,abortConnect=False";

Console.WriteLine("Conectando a Redis Azure...");

try
{
    var redis = await ConnectionMultiplexer.ConnectAsync(connectionString);
    var db = redis.GetDatabase();

    Console.WriteLine("✅ Conectado a Redis");
    Console.WriteLine();

    // Clave específica a eliminar
    var clave = "affinity:catalogos:zonificacion:sponsor_id=9";
    
    Console.WriteLine($"Buscando clave: {clave}");
    
    var existe = await db.KeyExistsAsync(clave);
    
    if (!existe)
    {
        Console.WriteLine($"ℹ️  La clave '{clave}' no existe en Redis");
        await redis.CloseAsync();
        return;
    }
    
    var valor = await db.StringGetAsync(clave);
    Console.WriteLine($"📋 Valor actual: {valor}");
    Console.WriteLine();
    
    Console.Write($"⚠️  ¿Eliminar esta clave? (SI/no): ");
    var respuesta = Console.ReadLine();
    
    if (respuesta != "SI")
    {
        Console.WriteLine("❌ Operación cancelada");
        await redis.CloseAsync();
        return;
    }
    
    await db.KeyDeleteAsync(clave);
    Console.WriteLine($"✅ Clave '{clave}' eliminada exitosamente");
    Console.WriteLine();
    Console.WriteLine("📝 Ahora prueba de nuevo la petición desde Postman");

    await redis.CloseAsync();
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Error: {ex.Message}");
    Environment.Exit(1);
}


