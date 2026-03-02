# Checklist – SaludSaLoggingFunction y flujo de logging

## Errores silenciados (logging)

- [x] **FnLoggingProcesar.cs**: El `catch` vacío (líneas 65–68) traga todas las excepciones. Añadir al menos log de la excepción (y opcionalmente re-lanzar si se quiere dead-letter).
- [x] **ProcesarLogUseCase.HandleAsync**: El `catch` vacío (líneas 54–56) oculta fallos de App Insights o Table Storage. Registrar la excepción con el logger.

## Configuración y arranque

- [ ] **Program.cs**: `KeyVault:VaultUri` y `KeyVault:StorageSecretName` son obligatorios en `ConfigureServices`. Si no están (p. ej. solo env sin Key Vault), la app no arranca. Documentar o permitir arranque en dev sin Key Vault (por ejemplo con `local.settings`).
- [x] **ServiceBusConnection**: ~~Si Key Vault falla al arrancar...~~ Ya no aplica: Service Bus fue eliminado de esta función; no hay trigger ni inyección de `ServiceBusConnection`.

## Seguridad

- [x] **local.settings.json**: Quitar o no versionar el connection string de Service Bus. Usar secretos locales o variables de entorno y asegurar que esté en `.gitignore`.
  - Connection string de Service Bus ya eliminado. `**/local.settings.json` añadido a `.gitignore` raíz. Plantilla: `local.settings.example.json` (copiar a `local.settings.json` y rellenar valores locales; no commitear `local.settings.json`).

## Infraestructura

- [x] **TableStorageAdapter**: El connection string se obtiene en el constructor con `GetSecret` síncrono; puede bloquear y no hay reintentos. Valorar obtención lazy o con retry.
  - Implementado: usa **IServicioKeyVault** de Compartido; obtención lazy en la primera llamada a `UpsertEntityAsync` vía `ObtenerSecretoAsync`. Init thread-safe con semáforo. En Program se registra Key Vault de Compartido (OpcionesKeyVault, MemoryCache, NoOpLoggerPort, ServicioKeyVault).

## Trazabilidad y robustez

- [ ] **FnLoggingProcesar**: Si `EventType` no es `auditoria.reporte` ni `log.operacional`, no se hace nada ni se loguea. Añadir log (p. ej. warning) para tipos no reconocidos.
- [ ] **FnLoggingProcesar**: Si `ToObjectFromJson<ReporteEvento>` o `<LogEvento>` devuelve null, se hace `return` sin log. Añadir log antes del return.
- [ ] **ProcesarLogUseCase.HandleAuditoriaReporteAsync**: Si `_tableStorage` es null se hace `return` sin registrar el evento ni el fallo. Loguear cuando no se pueda persistir.

---

## Eliminar uso de Service Bus

### SaludSaLoggingFunction

- [x] Eliminar la función `FnLoggingProcesarServiceBus` (clase y archivo).
- [x] En `Program.cs`: quitar el registro de `FnLoggingProcesarServiceBus`, el bloque que lee `ServiceBus:Auditoria:ConnectionString` del Key Vault y la inyección de `ServiceBusConnection`.
- [x] En `local.settings.json`: quitar la entrada `ServiceBusConnection` (y cualquier otra config de Service Bus de auditoría).

### SaludSa.Compartido (logging / Event Grid)

- [x] En `ServiceCollectionExtensions.cs`: en `RegistrarColaOWorkerSegunConfig`, quitar la rama que comprueba `ServiceBus:Auditoria:ConnectionString` y registra `ServiceBusEventGridEventQueue` y `ServiceBusConFallbackEventGridQueue`. Dejar solo el registro de `EventGridEventQueue` como `IEventGridEventQueue`.
- [x] Eliminar (o dejar sin usar) las clases `ServiceBusEventGridEventQueue` y `ServiceBusConFallbackEventGridQueue` si ya no se referencian.
- [x] Revisar si `SaludSa.Compartido` puede dejar de referenciar `Azure.Messaging.ServiceBus` solo por logging (otros usos, p. ej. Usuarios/Reportes, pueden seguir usándolo).

### Pipeline / despliegue

- [ ] Quitar de la Function App en Azure (si aplica) la configuración `ServiceBusConnection` y `ServiceBus:Auditoria:ConnectionString` usada por esta función.

### Documentación / equipo

- [ ] Comunicar que el canal de logging/auditoría es solo Event Grid; la cola `auditoria-eventos` en Service Bus deja de usarse para este flujo.
