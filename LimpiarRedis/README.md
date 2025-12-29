# Limpiador de Catálogos Redis

Script utilitario para limpiar las claves de catálogos precargados en Redis Azure.

## Uso

```bash
cd LimpiarRedis
dotnet run
```

## Qué hace

1. Se conecta al Redis de Azure (DEV)
2. Busca todas las claves con patrón `affinity:catalogos:*`
3. Muestra las claves encontradas
4. Pide confirmación (debes escribir `SI` en mayúsculas)
5. Elimina las claves
6. Muestra el resultado

## Cuándo usarlo

- Después de cambiar configuraciones en `appsettings.json` relacionadas con la precarga
- Cuando necesites forzar una recarga completa de catálogos
- Para solucionar problemas de datos obsoletos en cache

## Nota

Después de limpiar el Redis, la API precargará automáticamente los catálogos al iniciarse.

