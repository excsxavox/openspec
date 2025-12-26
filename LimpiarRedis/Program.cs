using StackExchange.Redis;

Console.WriteLine("=== Limpiador de Catalogos Redis Azure ===");
Console.WriteLine();

var connectionString = "redis-grnexsa-dev.redis.cache.windows.net:6380,password=eR9XelUgxJjL3HMw95SWv3SXjcqkO6zwVAzCaNOkBCQ=,ssl=True,abortConnect=False";

Console.WriteLine("Conectando a Redis Azure...");

try
{
    var redis = await ConnectionMultiplexer.ConnectAsync(connectionString);
    var db = redis.GetDatabase();
    var endpoints = redis.GetEndPoints();
    var server = redis.GetServer(endpoints[0]);

    Console.WriteLine("✅ Conectado a Redis");
    Console.WriteLine();

    // Buscar claves
    Console.WriteLine("Buscando claves 'affinity:catalogos:*'...");
    var keys = new List<string>();

    await foreach (var key in server.KeysAsync(pattern: "affinity:catalogos:*"))
    {
        keys.Add(key.ToString());
    }

    if (keys.Count == 0)
    {
        Console.WriteLine("ℹ️  No se encontraron claves de catalogos");
        return;
    }

    Console.WriteLine($"📋 Encontradas {keys.Count} claves:");
    foreach (var key in keys.Take(10))
    {
        Console.WriteLine($"   - {key}");
    }
    if (keys.Count > 10)
    {
        Console.WriteLine($"   ... y {keys.Count - 10} mas");
    }
    Console.WriteLine();

    // Confirmar antes de eliminar
    Console.Write($"⚠️  ¿Eliminar {keys.Count} claves? (SI/no): ");
    var respuesta = Console.ReadLine();
    
    if (respuesta != "SI")
    {
        Console.WriteLine("❌ Operacion cancelada (debes escribir SI en mayusculas)");
        return;
    }

    // Eliminar
    Console.WriteLine();
    Console.WriteLine("🗑️  Eliminando claves...");
    int eliminadas = 0;

    foreach (var key in keys)
    {
        await db.KeyDeleteAsync(key);
        eliminadas++;
        if (eliminadas % 10 == 0)
        {
            Console.WriteLine($"   Eliminadas: {eliminadas} / {keys.Count}");
        }
    }

    Console.WriteLine();
    Console.WriteLine($"✅ {eliminadas} claves eliminadas exitosamente");
    Console.WriteLine();
    Console.WriteLine("📝 Siguiente paso: Reinicia la API para que precargue automaticamente");

    await redis.CloseAsync();
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Error: {ex.Message}");
    Environment.Exit(1);
}

