---
description: Eliminación de código duplicado - Refactorización (Pasos 5-8)
---

# Eliminación de Código Duplicado - Refactorización

Parte 2 de 3. Técnicas de refactorización y aplicación.

**Ver análisis:** `@duplication-fix-analysis`  
**Ver validación:** `@duplication-fix-validation`

---

## Paso 5: Refactorizar Código Duplicado Sistemáticamente

Para cada archivo con duplicación, Cascade debe aplicar técnicas de refactorización:

### 5.1. Leer el archivo afectado
```
read_file <ruta_completa_del_archivo>
```

### 5.2. Identificar patrones de duplicación
- **Tipo A**: Bloques idénticos → Extract Method
- **Tipo B**: Bloques similares con variaciones → Template Method o Strategy
- **Tipo C**: Lógica repetida en diferentes clases → Extract Class/Utility

### 5.3. Aplicar técnicas de refactorización

**Reglas de refactorización (CRÍTICAS - NO VIOLAR):**
- ✅ **NO CAMBIAR LA LÓGICA DE NEGOCIO**: Solo extraer/consolidar código, no alterar comportamiento
- ✅ **NO ELIMINAR FUNCIONALIDAD**: Refactorizar sin perder features
- ✅ **NO BORRAR TESTS**: Actualizar tests si es necesario, nunca eliminarlos
- ✅ **PRESERVAR APIs PÚBLICAS**: No cambiar firmas de métodos públicos sin justificación
- ✅ **MANTENER COMPATIBILIDAD**: No romper contratos de interfaz
- ✅ **SEGUIR CLEAN CODE**: Aplicar reglas de `clean_code.md`
- ✅ **RESPETAR HEXAGONAL**: Mantener separación de capas según `hexagonal_structure.md`
- ✅ **TESTS PRIMERO**: Asegurar que existan tests antes de refactorizar

---

## Paso 6: Técnicas de Refactorización por Patrón

### 6.1. Extract Method (Bloques Idénticos)

**Cuando usar:** Código idéntico repetido 2+ veces en la misma clase.

**Ejemplo:**
```java
// ANTES (duplicado)
public void processOrderA() {
    validateCustomer();
    calculateTotal();
    applyDiscount();
    sendNotification();
}

public void processOrderB() {
    validateCustomer();
    calculateTotal();
    applyDiscount();
    sendNotification();
}

// DESPUÉS (extraído)
private void executeOrderWorkflow() {
    validateCustomer();
    calculateTotal();
    applyDiscount();
    sendNotification();
}

public void processOrderA() {
    executeOrderWorkflow();
}

public void processOrderB() {
    executeOrderWorkflow();
}
```

---

### 6.2. Extract Method with Parameters (Bloques Similares)

**Cuando usar:** Código similar con pequeñas variaciones.

**Ejemplo:**
```java
// ANTES (duplicado con variaciones)
public void validateUserRequest(UserRequest request) {
    if (request == null) {
        throw new ValidationException("User request cannot be null");
    }
    if (request.getId() == null) {
        throw new ValidationException("User ID is required");
    }
}

public void validateProductRequest(ProductRequest request) {
    if (request == null) {
        throw new ValidationException("Product request cannot be null");
    }
    if (request.getId() == null) {
        throw new ValidationException("Product ID is required");
    }
}

// DESPUÉS (parametrizado)
private <T extends BaseRequest> void validateRequest(T request, String entityName) {
    if (request == null) {
        throw new ValidationException(entityName + " request cannot be null");
    }
    if (request.getId() == null) {
        throw new ValidationException(entityName + " ID is required");
    }
}

public void validateUserRequest(UserRequest request) {
    validateRequest(request, "User");
}

public void validateProductRequest(ProductRequest request) {
    validateRequest(request, "Product");
}
```

---

### 6.3. Extract Utility Class (Duplicación Cross-File)

**Cuando usar:** Mismo código repetido en múltiples clases no relacionadas.

**Ejemplo:**
```java
// ANTES (duplicado en UserService, ProductService, OrderService)
// UserService.java
private boolean isValidEmail(String email) {
    return email != null && email.matches("^[A-Za-z0-9+_.-]+@(.+)$");
}

// ProductService.java
private boolean isValidEmail(String email) {
    return email != null && email.matches("^[A-Za-z0-9+_.-]+@(.+)$");
}

// DESPUÉS (centralizado)
// ValidationUtils.java
public class ValidationUtils {
    private static final Pattern EMAIL_PATTERN = 
        Pattern.compile("^[A-Za-z0-9+_.-]+@(.+)$");
    
    public static boolean isValidEmail(String email) {
        return email != null && EMAIL_PATTERN.matcher(email).matches();
    }
}

// UserService.java, ProductService.java, etc.
import static com.package.utils.ValidationUtils.isValidEmail;
```

---

### 6.4. Template Method Pattern (Flujo Similar, Pasos Diferentes)

**Cuando usar:** Mismo flujo algorítmico con variaciones en pasos específicos.

**Ejemplo:**
```java
// ANTES (duplicado con variaciones)
public class EmailNotificationService {
    public void sendNotification(User user) {
        String template = loadEmailTemplate();
        String content = populateTemplate(template, user);
        sendEmail(user.getEmail(), content);
        logNotification("EMAIL", user.getId());
    }
}

public class SmsNotificationService {
    public void sendNotification(User user) {
        String template = loadSmsTemplate();
        String content = populateTemplate(template, user);
        sendSms(user.getPhone(), content);
        logNotification("SMS", user.getId());
    }
}

// DESPUÉS (template method)
public abstract class NotificationService {
    public final void sendNotification(User user) {
        String template = loadTemplate();
        String content = populateTemplate(template, user);
        send(user, content);
        logNotification(getNotificationType(), user.getId());
    }
    
    protected abstract String loadTemplate();
    protected abstract void send(User user, String content);
    protected abstract String getNotificationType();
    
    private String populateTemplate(String template, User user) {
        return template.replace("{{name}}", user.getName());
    }
    
    private void logNotification(String type, Long userId) {
        // Lógica común
    }
}

public class EmailNotificationService extends NotificationService {
    @Override
    protected String loadTemplate() { return loadEmailTemplate(); }
    
    @Override
    protected void send(User user, String content) {
        sendEmail(user.getEmail(), content);
    }
    
    @Override
    protected String getNotificationType() { return "EMAIL"; }
}
```

---

### 6.5. Strategy Pattern (Múltiples Algoritmos Similares)

**Cuando usar:** Diferentes implementaciones del mismo concepto.

**Ejemplo:**
```java
// ANTES (duplicación en múltiples calculadores)
public class StandardDiscountCalculator {
    public BigDecimal calculate(Order order) {
        BigDecimal total = order.getTotal();
        if (total.compareTo(new BigDecimal("100")) > 0) {
            return total.multiply(new BigDecimal("0.10"));
        }
        return BigDecimal.ZERO;
    }
}

public class VipDiscountCalculator {
    public BigDecimal calculate(Order order) {
        BigDecimal total = order.getTotal();
        if (total.compareTo(new BigDecimal("100")) > 0) {
            return total.multiply(new BigDecimal("0.20"));
        }
        return BigDecimal.ZERO;
    }
}

// DESPUÉS (strategy pattern)
public interface DiscountStrategy {
    BigDecimal calculate(Order order);
}

public abstract class BaseDiscountStrategy implements DiscountStrategy {
    protected abstract BigDecimal getDiscountRate();
    
    @Override
    public BigDecimal calculate(Order order) {
        BigDecimal total = order.getTotal();
        if (total.compareTo(new BigDecimal("100")) > 0) {
            return total.multiply(getDiscountRate());
        }
        return BigDecimal.ZERO;
    }
}

public class StandardDiscountStrategy extends BaseDiscountStrategy {
    @Override
    protected BigDecimal getDiscountRate() {
        return new BigDecimal("0.10");
    }
}

public class VipDiscountStrategy extends BaseDiscountStrategy {
    @Override
    protected BigDecimal getDiscountRate() {
        return new BigDecimal("0.20");
    }
}
```

---

### 6.6. Extract Superclass (Duplicación en Clases Relacionadas)

**Cuando usar:** Múltiples clases con campos/métodos duplicados.

**Ejemplo:**
```java
// ANTES (duplicación de campos y métodos)
public class UserEntity {
    private Long id;
    private LocalDateTime createdAt;
    private LocalDateTime updatedAt;
    private String createdBy;
    // getters, setters duplicados
}

public class ProductEntity {
    private Long id;
    private LocalDateTime createdAt;
    private LocalDateTime updatedAt;
    private String createdBy;
    // getters, setters duplicados
}

// DESPUÉS (superclase común)
@MappedSuperclass
public abstract class BaseEntity {
    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    private Long id;
    
    @Column(nullable = false, updatable = false)
    private LocalDateTime createdAt;
    
    @Column(nullable = false)
    private LocalDateTime updatedAt;
    
    @Column(nullable = false)
    private String createdBy;
    
    @PrePersist
    protected void onCreate() {
        createdAt = LocalDateTime.now();
        updatedAt = LocalDateTime.now();
    }
    
    @PreUpdate
    protected void onUpdate() {
        updatedAt = LocalDateTime.now();
    }
    
    // getters, setters
}

@Entity
public class UserEntity extends BaseEntity {
    // Solo campos específicos de User
}

@Entity
public class ProductEntity extends BaseEntity {
    // Solo campos específicos de Product
}
```

---

## Paso 7: Aplicar Refactorizaciones en Batch

### 7.1. Por cada archivo con densidad > 10%, ejecutar:

```
1. Leer archivo completo
2. Identificar bloques duplicados (del JSON de detalles)
3. Seleccionar técnica de refactorización apropiada
4. Aplicar multi_edit con:
   - Extracción de métodos comunes
   - Creación de clases utility si necesario
   - Actualización de llamadas duplicadas
5. Verificar que compile
```

### 7.2. Si se requiere crear nuevas clases (Utility, Base, etc.):

```
1. Crear clase en paquete apropiado según arquitectura hexagonal:
   - Utilities → infrastructure/utils
   - Base classes → domain/model/common
   - Strategies → domain/service/strategy
2. Mover código común a la nueva clase
3. Actualizar imports en clases afectadas
4. Aplicar edits para usar la nueva clase
```

---

## Paso 8: Verificar Refactorizaciones Incrementales

Después de refactorizar cada 2-3 archivos, ejecutar tests para validar:

// turbo
```powershell
./gradlew --no-daemon test --tests "*" -x integrationTest
```

**Si los tests FALLAN:**
- ❌ **NO CONTINUAR** con más refactorizaciones
- 🔍 Analizar el error en detalle
- 🔄 Revisar la refactorización que rompió el test
- ✅ Ajustar para preservar comportamiento exacto
- 💡 Posible causa: Cambio inadvertido en lógica, null handling, o side effects

**Si los tests PASAN:**
- ✅ Continuar con el siguiente grupo de archivos
- 📝 Actualizar plan con progreso

---

## 📋 Checklist de Refactorización Segura

Antes de aplicar cada refactorización, validar:

- [ ] ✅ El archivo tiene cobertura de tests ≥ 70%
- [ ] ✅ Los tests relacionados están pasando (pre-refactor)
- [ ] ✅ He leído todo el código del archivo a refactorizar
- [ ] ✅ Entiendo la lógica de negocio afectada
- [ ] ✅ He identificado el patrón de duplicación (Extract Method, Utility, Pattern, etc.)
- [ ] ✅ La refactorización NO cambia comportamiento observable
- [ ] ✅ La refactorización NO requiere cambios en APIs públicas
- [ ] ✅ Los tests siguen pasando (post-refactor)
- [ ] ✅ El coverage se mantiene o mejora
- [ ] ✅ La arquitectura hexagonal se respeta

---

**Continuar con:** `@duplication-fix-validation`
