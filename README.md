# Central de Emergencias 911

Proyecto individual desarrollado para registrar, procesar, consultar y gestionar emergencias mediante una arquitectura distribuida.

## Descripción

La aplicación permite:

- Registrar emergencias individuales.
- Generar lotes de emergencias para pruebas de rendimiento.
- Publicar eventos en Apache Kafka.
- Procesar los eventos mediante un Worker ETL.
- Almacenar la información en MongoDB.
- Consultar emergencias con filtros y paginación.
- Consultar el detalle de un reporte.
- Actualizar el estado de una emergencia.
- Visualizar el balance de carga por distrito.
- Distribuir solicitudes entre dos instancias de la API.
- Mantener el servicio disponible cuando una API deja de funcionar.

## Arquitectura

```mermaid
flowchart LR
    A[Cliente web] --> B[NGINX]
    B --> C[API 1]
    B --> D[API 2]
    C --> E[Apache Kafka]
    D --> E
    E --> F[Worker ETL]
    F --> G[MongoDB]
```

Flujo principal:

```text
Cliente web
    ↓
NGINX
    ├── API 1
    └── API 2
          ↓
       Apache Kafka
          ↓
       Worker ETL
          ↓
        MongoDB
```

## Tecnologías utilizadas

- .NET 10
- ASP.NET Core Web API
- Worker Service
- Apache Kafka
- MongoDB 8
- NGINX
- Docker y Docker Compose
- HTML
- CSS
- JavaScript

## Estructura general

```text
central-emergencias-911/
├── CentralEmergencias/
│   ├── CentralEmergencias.Api/
│   ├── CentralEmergencias.Shared/
│   ├── CentralEmergencias.Worker/
│   └── CentralEmergencias.sln
├── frontend/
│   ├── index.html
│   ├── styles.css
│   └── app.js
├── nginx/
│   └── nginx.conf
├── docs/
│   ├── bitacora.md
│   ├── guion-video.md
│   └── checklist-entrega.md
├── compose.yaml
├── .dockerignore
└── README.md
```

## Requisitos

Antes de ejecutar el proyecto se necesita:

- Git.
- Docker Desktop.
- Un navegador web.
- Aproximadamente 6 GB de memoria disponible para Docker.
- Los puertos `8080`, `9092` y `27018` libres.

No es obligatorio instalar Kafka, MongoDB ni NGINX manualmente, porque Docker descarga y ejecuta sus imágenes.

## Descargar el proyecto

### Opción 1: clonar con Git

Abrir PowerShell o una terminal y ejecutar:

```powershell
git clone <URL_DEL_REPOSITORIO>
cd central-emergencias-911
```

Reemplazar `<URL_DEL_REPOSITORIO>` por la dirección del repositorio de GitHub.

Ejemplo:

```powershell
git clone https://github.com/USUARIO/central-emergencias-911.git
cd central-emergencias-911
```

### Opción 2: descargar ZIP desde GitHub

1. Abrir el repositorio en GitHub.
2. Presionar el botón **Code**.
3. Seleccionar **Download ZIP**.
4. Extraer el archivo.
5. Abrir una terminal dentro de la carpeta extraída.

## Ejecutar el sistema con Docker

Desde la raíz del repositorio, donde se encuentra `compose.yaml`, ejecutar:

```powershell
docker compose up -d --build
```

La primera ejecución puede tardar varios minutos porque Docker debe descargar las imágenes y compilar la API y el Worker.

Revisar el estado de los contenedores:

```powershell
docker compose ps
```

El resultado esperado debe incluir:

```text
central-kafka     Up (healthy)
central-mongo     Up (healthy)
central-api-1     Up (healthy)
central-api-2     Up (healthy)
central-worker    Up
central-nginx     Up
```

## Abrir la aplicación

Abrir en el navegador:

```text
http://localhost:8080
```

La aplicación incluye:

- Dashboard.
- Registro de emergencias.
- Gestión de operaciones.

## Servicios y puertos

| Servicio | Dirección |
|---|---|
| Frontend y NGINX | `http://localhost:8080` |
| Kafka externo | `localhost:9092` |
| MongoDB externo | `localhost:27018` |
| API 1 interna | `api1:8080` |
| API 2 interna | `api2:8080` |
| Kafka interno | `kafka:29092` |
| MongoDB interno | `mongodb:27017` |

Las APIs no se publican directamente al equipo anfitrión. El acceso principal se realiza por NGINX.

## Endpoints principales

### Estado del sistema

```http
GET /health
```

### Identificar la instancia que respondió

```http
GET /api/sistema/instancia
```

### Registrar una emergencia

```http
POST /api/emergencias
Content-Type: application/json
```

Ejemplo:

```json
{
  "distritoId": "DISTRITO-CENTRAL",
  "tipo": "AccidenteVial",
  "prioridad": "Alta",
  "serviciosRequeridos": [
    "Ambulancia",
    "Policia"
  ],
  "cantidadHeridos": 2,
  "descripcion": "Accidente vial con dos personas heridas.",
  "ubicacion": {
    "direccion": "Boulevard Centroamérica",
    "ciudad": "Tegucigalpa",
    "latitud": 14.0862,
    "longitud": -87.1921
  },
  "reportante": {
    "nombre": "Edwin",
    "apellido": "Garcia",
    "edad": 22,
    "telefono": "9999-9999"
  }
}
```

### Generar un lote

```http
POST /api/emergencias/lote
Content-Type: application/json
```

Ejemplo:

```json
{
  "cantidad": 100,
  "escenario": "Aleatorio",
  "distritoId": null
}
```

### Listar emergencias

```http
GET /api/emergencias?pagina=1&tamanoPagina=10
```

Filtros disponibles:

```text
distritoId
tipo
prioridad
estado
buscar
pagina
tamanoPagina
```

Ejemplo:

```http
GET /api/emergencias?distritoId=DISTRITO-CENTRAL&prioridad=Alta&pagina=1&tamanoPagina=10
```

### Consultar detalle

```http
GET /api/emergencias/{numeroReporte}
```

### Actualizar estado

```http
PATCH /api/emergencias/{numeroReporte}/estado
Content-Type: application/json
```

Ejemplo:

```json
{
  "estado": "Atendida"
}
```

Estados permitidos:

```text
Atendida
Cerrada
Rechazada
```

### Consultar balance

```http
GET /api/balance
```

### Consultar un distrito

```http
GET /api/balance/{distritoId}
```

## Pruebas rápidas

### Verificar el balanceo de carga

Ejecutar en PowerShell:

```powershell
1..6 | ForEach-Object {
    (Invoke-RestMethod http://localhost:8080/api/sistema/instancia).instancia
}
```

Debe observarse una alternancia parecida a:

```text
API-1
API-2
API-1
API-2
API-1
API-2
```

### Probar tolerancia a fallos

Detener API 1:

```powershell
docker compose stop api1
```

Volver a ejecutar:

```powershell
1..6 | ForEach-Object {
    (Invoke-RestMethod http://localhost:8080/api/sistema/instancia).instancia
}
```

Las respuestas deben provenir de API 2.

Volver a iniciar API 1:

```powershell
docker compose start api1
```

También puede repetirse la prueba con API 2:

```powershell
docker compose stop api2
docker compose start api2
```

## Consultar los registros

### Worker

```powershell
docker compose logs worker --tail 50
```

### API 1

```powershell
docker compose logs api1 --tail 50
```

### API 2

```powershell
docker compose logs api2 --tail 50
```

### Kafka

```powershell
docker compose logs kafka --tail 50
```

### MongoDB

```powershell
docker compose logs mongodb --tail 50
```

## Acceder a MongoDB

Ejecutar:

```powershell
docker exec -it central-mongo mongosh `
  -u admin `
  -p Central911Dev `
  --authenticationDatabase admin
```

Seleccionar la base de datos:

```javascript
use central_emergencias
```

Consultar las emergencias más recientes:

```javascript
db.emergencias
  .find()
  .sort({ fechaHoraUtc: -1 })
  .limit(10)
```

Salir:

```javascript
exit
```

## Detener el sistema

Para detener y eliminar los contenedores sin borrar los datos:

```powershell
docker compose down
```

Para iniciarlo nuevamente:

```powershell
docker compose up -d
```

No usar `docker compose down -v` durante una ejecución normal, porque `-v` elimina los volúmenes de Kafka y MongoDB.

## Reconstruir después de modificar el código

Después de cambiar la API o el Worker:

```powershell
docker compose up -d --build
```

Después de modificar solamente el frontend, normalmente basta con guardar los archivos y actualizar el navegador con:

```text
Ctrl + F5
```

Después de modificar `nginx.conf`:

```powershell
docker compose restart nginx
```

## Problemas frecuentes

### Un contenedor aparece como `unhealthy`

Revisar:

```powershell
docker compose ps -a
docker compose logs NOMBRE_DEL_SERVICIO --tail 100
```

Ejemplo:

```powershell
docker compose logs api2 --tail 100
```

### El puerto 8080 está ocupado

Buscar el proceso:

```powershell
netstat -ano | findstr :8080
```

Cerrar el proceso o cambiar el puerto publicado en `compose.yaml`.

### La aplicación no muestra los cambios del frontend

Actualizar con:

```text
Ctrl + F5
```

También puede reiniciarse NGINX:

```powershell
docker compose restart nginx
```

### Todos los distritos aparecen saturados

Esto puede ocurrir después de generar miles de eventos masivos que permanecen en estados activos. No necesariamente es un error del sistema; el balance refleja la demanda almacenada.

Para una demostración limpia se pueden cerrar emergencias antiguas desde MongoDB:

```javascript
db.emergencias.updateMany(
  {
    estado: {
      $in: ["Recibida", "EnProcesamiento"]
    }
  },
  {
    $set: {
      estado: "Cerrada"
    }
  }
)
```

## Limitaciones

- Kafka utiliza una sola instancia.
- MongoDB utiliza una sola instancia.
- La tolerancia a fallos implementada se concentra en la capa de API.
- La autenticación y los roles no forman parte de la versión final.
- Las credenciales incluidas son únicamente para el entorno local de desarrollo.

## Autor

**Edwin Andrei García Lezama**  
