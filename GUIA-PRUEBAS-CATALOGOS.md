# 🧪 Guía de Pruebas - API de Catálogos de Affinity

## 📋 **Información General**

**Base URL:** `http://localhost:5013`  
**API Version:** v1  
**Puerto:** 5013

---

## 🔐 **Credenciales (desde Key Vault)**

Todas las credenciales se obtienen automáticamente del Key Vault de Azure:

- ✅ `Affinity--Username`: Affinity2
- ✅ `Affinity--Password`: ZZ&Uh+q8AK_dPU
- ✅ `Affinity--BaseUrl`: https://servialamodesarrollo.southcentralus.cloudapp.azure.com:7007/api
- ✅ `EventGrid--TopicKey`: [configurado en Key Vault]
- ✅ `Seguridad--ClaveEncriptacion`: [configurado en Key Vault]

---

## 🧪 **Valores de Prueba**

Usa estos valores para probar los endpoints:

| Parámetro | Valor | Descripción |
|-----------|-------|-------------|
| `provinciaId` | **11** | ID de provincia Pichincha (ejemplo) |
| `sponsorId` | **9** | ID del sponsor (Banco Internacional) |
| `empresaId` | **9** | ID de la empresa (Banco Internacional) |

**Nota:** La precarga ahora es automática y carga datos para **TODOS** los IDs disponibles.

---

## 🚀 **Endpoints - Orden de Prueba**

### **1️⃣ Health Check (Primero - verificar que funciona)**

```http
GET http://localhost:5013/api/salud/v1
```

**Respuesta esperada:**
```json
{
  "estado": "Saludable",
  "servicio": "SaludSa.Catalogos.Api",
  "fecha": "2025-12-12T..."
}
```

✅ **Resultado:** API funcionando correctamente

---

### **2️⃣ Precargar Catálogos (Segundo - cargar datos en Redis)**

```http
POST http://localhost:5013/api/catalogos/v1/precargar
```

**Parámetros:** Ninguno (precarga TODO automáticamente)

⏱️ **Duración esperada:** 2-3 minutos

**¿Qué precarga?**
- ✅ Todos los catálogos básicos (provincias, géneros, tipos ID, etc.)
- ✅ Planes para **TODOS** los sponsors activos (24 sponsors)
- ✅ Zonificación para **TODAS** las empresas activas (56 empresas)
- ✅ Ciudades para **TODAS** las provincias (24 provincias)

**Respuesta esperada:**
```json
{
  "data": {
    "catalogosActualizados": 114,
    "catalogos": [
      "provincias",
      "generos",
      "tiposIdentificacion",
      "estructurasPyme",
      "partesPyme",
      "materialesPyme",
      "aceptacionesPyme",
      "tiposCuenta",
      "periodicidadesPago",
      "empresas",
      "ciudades:provincia:1",
      "ciudades:provincia:2",
      "...",
      "ciudades:provincia:25",
      "planes:sponsor:1",
      "planes:sponsor:8",
      "planes:sponsor:9",
      "...",
      "planes:sponsor:63",
      "zonificacion:empresa:0",
      "zonificacion:empresa:1",
      "zonificacion:empresa:2",
      "...",
      "zonificacion:empresa:63"
    ],
    "fechaPrecarga": "2025-12-15T..."
  },
  "resultado": {
    "codigo": 200,
    "mensaje": "Precarga completada: 114 catálogos actualizados",
    "detalle": []
  }
}
```

**Desglose:**
- 10 catálogos básicos
- 24 catálogos de ciudades (uno por provincia)
- 24 catálogos de planes (uno por sponsor activo)
- 56 catálogos de zonificación (uno por empresa activa, incluye ID 0)
- **Total: 114 catálogos**

**Tiempo real:** ~1-2 minutos

✅ **Resultado:** **TODOS** los catálogos guardados en Redis (100% de cobertura)

---

### **3️⃣ Obtener Provincias**

```http
GET http://localhost:5013/api/catalogos/v1/provincias
```

**Respuesta esperada:**
```json
{
  "data": [
    {
      "id": 1,
      "name": "Azuay",
      "code": "01"
    },
    {
      "id": 11,
      "name": "Pichincha",
      "code": "11"
    }
  ],
  "resultado": {
    "codigo": 200,
    "mensaje": "Provincias obtenidas desde caché",
    "detalle": []
  }
}
```

---

### **4️⃣ Obtener Géneros**

```http
GET http://localhost:5013/api/catalogos/v1/generos
```

**Respuesta esperada:**
```json
{
  "data": [
    {
      "id": 1,
      "name": "Masculino",
      "code": "M"
    },
    {
      "id": 2,
      "name": "Femenino",
      "code": "F"
    }
  ],
  "resultado": {
    "codigo": 200,
    "mensaje": "Géneros obtenidos desde caché",
    "detalle": []
  }
}
```

---

### **5️⃣ Obtener Tipos de Identificación**

```http
GET http://localhost:5013/api/catalogos/v1/tipos-identificacion
```

**Respuesta esperada:**
```json
{
  "data": [
    {
      "id": 1,
      "name": "Cédula",
      "code": "CI"
    },
    {
      "id": 2,
      "name": "Pasaporte",
      "code": "PS"
    },
    {
      "id": 3,
      "name": "RUC",
      "code": "RUC"
    }
  ],
  "resultado": {
    "codigo": 200,
    "mensaje": "Tipos de identificación obtenidos desde caché",
    "detalle": []
  }
}
```

---

### **6️⃣ Obtener Empresas**

```http
GET http://localhost:5013/api/catalogos/v1/empresas
```

**Respuesta esperada:**
```json
{
  "data": [
    {
      "classificationId": 3,
      "companyId": 3,
      "companyName": "Salud S.A.",
      "status": "ACTIVO"
    }
  ],
  "resultado": {
    "codigo": 200,
    "mensaje": "Empresas obtenidas desde caché",
    "detalle": []
  }
}
```

---

### **7️⃣ Obtener Ciudades por Provincia**

```http
GET http://localhost:5013/api/catalogos/v1/ciudades/11
```

**Parámetros:**
- `provinciaId`: 11 (Pichincha)

**Respuesta esperada:**
```json
{
  "data": [
    {
      "id": 1101,
      "name": "Quito",
      "provinciaId": 11,
      "code": "1101"
    },
    {
      "id": 1102,
      "name": "Cayambe",
      "provinciaId": 11,
      "code": "1102"
    }
  ],
  "resultado": {
    "codigo": 200,
    "mensaje": "Ciudades de provincia 11 obtenidas desde caché",
    "detalle": []
  }
}
```

**Otras provincias para probar:**
- `1` - Azuay (Cuenca)
- `7` - Guayas (Guayaquil)
- `11` - Pichincha (Quito)

---

### **8️⃣ Obtener Planes por Sponsor**

```http
GET http://localhost:5013/api/catalogos/v1/planes/9
```

**Parámetros:**
- `sponsorId`: 9

**Respuesta esperada:**
```json
{
  "data": [
    {
      "productId": 101,
      "productName": "Plan Básico",
      "planId": 201,
      "planName": "Cobertura Básica",
      "price": 50.00,
      "periodicityId": 1,
      "periodicity": "Mensual"
    },
    {
      "productId": 102,
      "productName": "Plan Premium",
      "planId": 202,
      "planName": "Cobertura Completa",
      "price": 150.00,
      "periodicityId": 1,
      "periodicity": "Mensual"
    }
  ],
  "resultado": {
    "codigo": 200,
    "mensaje": "Planes de sponsor 9 obtenidos desde caché",
    "detalle": []
  }
}
```

---

### **9️⃣ Obtener Zonificación por Empresa**

```http
GET http://localhost:5013/api/catalogos/v1/zonificacion/9
```

**Parámetros:**
- `empresaId`: 9

**Respuesta esperada:**
```json
{
  "data": [
    {
      "idZone": 1,
      "name": "Zona Norte",
      "code": 101,
      "parentId": 0,
      "children": []
    },
    {
      "idZone": 2,
      "name": "Zona Sur",
      "code": 102,
      "parentId": 0,
      "children": []
    }
  ],
  "resultado": {
    "codigo": 200,
    "mensaje": "Zonificación de empresa 9 obtenida desde caché",
    "detalle": []
  }
}
```

---

## ⚠️ **Errores Comunes**

### **Error 404 - Catálogo no encontrado**

```json
{
  "mensaje": "Catálogo no encontrado en caché"
}
```

**Causa:** No has ejecutado el endpoint de **Precargar** primero.  
**Solución:** Ejecuta `POST /api/catalogos/v1/precargar?sponsorId=9&empresaId=9`

---

### **Error 500 - No se puede conectar a Affinity**

**Causa:** Credenciales incorrectas o API de Affinity no disponible.  
**Solución:** Verifica que los secretos en Key Vault sean correctos.

---

### **Error - No se puede conectar a Redis**

**Causa:** Memurai (Redis) no está corriendo.  
**Solución:** 
```powershell
Get-Service Memurai
Start-Service Memurai
```

---

## 📊 **Flujo de Prueba Completo**

```
1. Health Check
   ↓
2. Precargar TODOS los Catálogos
   ↓ (esperar 2-3 minutos - precarga TODO automáticamente)
   ↓
3. Obtener Provincias ✅
4. Obtener Géneros ✅
5. Obtener Tipos de Identificación ✅
6. Obtener Empresas ✅
7. Obtener Ciudades (cualquier provinciaId) ✅
8. Obtener Planes (cualquier sponsorId) ✅
9. Obtener Zonificación (cualquier empresaId) ✅

✅ TODOS los IDs están disponibles en Redis
```

---

## 🎯 **Datos de Referencia**

### **IDs de Provincias Comunes:**
- `1` - Azuay
- `7` - Guayas
- `11` - Pichincha
- `13` - Manabí

### **IDs de Empresas:**
- `9` - SaludSA (principal)

### **IDs de Sponsors:**
- `9` - Sponsor principal

---

## 🔍 **Verificar datos en Redis (opcional)**

Si tienes Redis CLI instalado, puedes verificar los datos:

```bash
# Conectar a Redis
redis-cli

# Ver todas las claves
KEYS affinity:catalogos:*

# Ver un catálogo específico
GET affinity:catalogos:provincias

# Ver tiempo de expiración
TTL affinity:catalogos:provincias
```

---

## ✅ **Checklist de Pruebas**

- [ ] Health Check funciona
- [ ] Precargar catálogos exitoso (sin errores)
- [ ] Obtener provincias devuelve datos
- [ ] Obtener géneros devuelve datos
- [ ] Obtener tipos de identificación devuelve datos
- [ ] Obtener empresas devuelve datos
- [ ] Obtener ciudades por provincia devuelve datos
- [ ] Obtener planes por sponsor devuelve datos
- [ ] Obtener zonificación por empresa devuelve datos
- [ ] Los datos se mantienen en Redis (verificar segunda consulta es más rápida)

---

## 🎉 **¡Listo para usar!**

Ahora puedes probar todos los endpoints desde:
- **Swagger UI**: `http://localhost:5013/swagger`
- **Archivo .http**: `SaludSa.Catalogos.Api/Catalogos.Api.http`
- **Postman / curl**: Usando las URLs de arriba

