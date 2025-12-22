#!/usr/bin/env dotnet-script
#r "nuget: StackExchange.Redis, 2.7.10"

using StackExchange.Redis;

Console.WriteLine("========================================");
Console.WriteLine("  Limpiando Redis en localhost:6379");
Console.WriteLine("========================================");
Console.WriteLine();

try
{
    var config = ConfigurationOptions.Parse("localhost:6379");
    config.AbortOnConnectFail = false;
    config.ConnectTimeout = 5000;
    
    Console.WriteLine("Conectando a Redis...");
    var redis = ConnectionMultiplexer.Connect(config);
    
    Console.WriteLine("✅ Conectado exitosamente");
    Console.WriteLine();
    
    var server = redis.GetServer("localhost:6379");
    
    // Obtener info antes de limpiar
    var info = server.Info("keyspace");
    Console.WriteLine("Estado actual de Redis:");
    foreach (var section in info)
    {
        foreach (var item in section)
        {
            Console.WriteLine($"  {item.Key}: {item.Value}");
        }
    }
    Console.WriteLine();
    
    Console.WriteLine("Ejecutando FLUSHALL...");
    server.FlushAllDatabases();
    
    Console.WriteLine("✅ Redis limpiado exitosamente");
    Console.WriteLine();
    Console.WriteLine("Ahora puedes iniciar la API y ver la precarga desde cero.");
    
    redis.Dispose();
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Error: {ex.Message}");
    Environment.Exit(1);
}

