# 📮 Colecciones Postman - SaludSa API

Esta carpeta contiene las colecciones de Postman para todos los microservicios de SaludSa.

## 📦 Colecciones Disponibles

### 1. **SaludSa Ventas API** ✅ Actualizado

**Archivos:**
- `saludsa-ventas-api.postman_collection.json`
- `saludsa-ventas-api.postman_environment.json`

**Endpoints Disponibles:**
- ✅ Health Check
- ✅ CRUD de Ventas (Obtener todas, Obtener por ID, Crear)
- ✅ **Generar Certificado - Completo** (16 variables)
- ✅ **Generar Certificado - Mínimo** (Solo parámetros requeridos)
- ✅ **Generar Certificado - Parcial** (Algunas variables)
- ✅ Obtener Catálogo por Código

**Variables de Environment:**
- `base_url`: `http://localhost:7008`
- `base_url_https`: `https://localhost:5008`
- `catalogos_base_url`: `http://localhost:7006`

---

### 2. **SaludSa Catálogos API**

**Archivos:**
- `saludsa-catalogos-api.postman_collection.json`
- `saludsa-catalogos-api.postman_environment.json`

**Endpoints:** Consultar colección para ver endpoints disponibles

---

### 3. **SaludSa Reportes API**

**Archivos:**
- `saludsa-reportes-api.postman_collection.json`
- `saludsa-reportes-api.postman_environment.json`

**Endpoints:** Consultar colección para ver endpoints disponibles

---

## 🚀 Cómo Importar en Postman

### Paso 1: Abrir Postman

Abre la aplicación de Postman en tu computadora.

### Paso 2: Importar Colección

1. Clic en **"Import"** (arriba a la izquierda)
2. Arrastra o selecciona el archivo de colección:
   - Para Ventas: `saludsa-ventas-api.postman_collection.json`
   - Para Catálogos: `saludsa-catalogos-api.postman_collection.json`
   - Para Reportes: `saludsa-reportes-api.postman_collection.json`

### Paso 3: Importar Environment

1. Clic en **"Environments"** (icono de engranaje en la parte superior)
2. Clic en **"Import"**
3. Selecciona el archivo de environment correspondiente:
   - `saludsa-ventas-api.postman_environment.json`
   - `saludsa-catalogos-api.postman_environment.json`
   - `saludsa-reportes-api.postman_environment.json`

### Paso 4: Activar Environment

- Selecciona el environment importado en el dropdown de environments (arriba a la derecha)
- Ejemplo: **"SaludSa Ventas API - Local"**

---

## ⚙️ Configuración de Variables

Cada microservicio tiene sus propias variables de environment:

### **Ventas API**

| Variable | Valor por Defecto | Descripción |
|----------|-------------------|-------------|
| `base_url` | `http://localhost:7008` | URL HTTP del microservicio de Ventas |
| `base_url_https` | `https://localhost:5008` | URL HTTPS del microservicio de Ventas |
| `catalogos_base_url` | `http://localhost:7006` | URL del microservicio de Catálogos |

### **Catálogos API**

| Variable | Valor por Defecto | Descripción |
|----------|-------------------|-------------|
| `base_url` | `http://localhost:7006` | URL HTTP del microservicio de Catálogos |

### **Reportes API**

| Variable | Valor por Defecto | Descripción |
|----------|-------------------|-------------|
| `base_url` | Ver archivo | URL del microservicio de Reportes |

---

## 🧪 Probar los Endpoints

### 1. Asegúrate de que los microservicios estén corriendo

```powershell
# Terminal 1 - Catalogos
cd src/saludsa-catalogos-api/SaludSa.Catalogos.Api
dotnet run

# Terminal 2 - Ventas
cd src/saludsa-ventas-api/SaludSa.Ventas.Api
dotnet run
```

### 2. Selecciona un Request en Postman

Expande la colección y selecciona el endpoint que quieres probar.

### 3. Haz clic en "Send"

El request se ejecutará usando las variables del environment activado.

### 4. Verifica la respuesta

La respuesta aparecerá en la parte inferior de Postman.

---

## 📖 Documentación Adicional

### Para Ventas API:
- **Guía de Pruebas**: `docs/guia-pruebas-endpoint-certificado.md`
- **Endpoint de Certificado**: `docs/endpoint-generar-certificado.md`
- **Resumen de Implementación**: `docs/resumen-implementacion-certificado.md`

---

## 🆕 Actualización: Endpoint de Certificados

Se agregaron 3 nuevos requests para el endpoint de generación de certificados:

### **1. Generar Certificado - Completo**
Request con todas las 16 variables de reemplazo.

### **2. Generar Certificado - Mínimo (Solo Requeridos)**
Request solo con los parámetros obligatorios:
```json
{
  "clientTypeId": 1,
  "planId": 169,
  "paymentTypeId": 1
}
```

### **3. Generar Certificado - Parcial**
Request con solo algunas variables opcionales.

---

## ✅ Checklist antes de usar

- [ ] Postman instalado
- [ ] Colección importada
- [ ] Environment importado
- [ ] Environment activado
- [ ] Microservicios corriendo en los puertos correctos
- [ ] Variables de environment configuradas (si es necesario ajustarlas)

---

## 📝 Notas

- Las colecciones están configuradas para desarrollo local (`localhost`)
- Los puertos por defecto son:
  - Ventas: `7008` (HTTP), `5008` (HTTPS)
  - Catálogos: `7006` (HTTP), `5006` (gRPC)
- Puedes modificar las variables de environment para apuntar a otros ambientes (dev, staging, prod)

---

## 🔧 Troubleshooting

### ❌ Error: "Connection refused" o "Could not send request"

**Causa:** El microservicio no está corriendo.

**Solución:** Inicia el microservicio correspondiente usando `dotnet run`.

---

### ❌ Error: Variables no definidas ({{base_url}} aparece literalmente)

**Causa:** El environment no está activado.

**Solución:** Selecciona el environment en el dropdown de environments (arriba a la derecha en Postman).

---

### ❌ Error: Puerto incorrecto

**Causa:** La variable de environment tiene un puerto diferente al que está corriendo el microservicio.

**Solución:** Edita la variable de environment o cambia el puerto del microservicio en `launchSettings.json`.

---

## 🎉 ¡Listo para Usar!

Todas las colecciones están actualizadas y listas para usar en Postman.

