# Prueba de Load Balancer y tolerancia a fallos

## Arquitectura probada

Cliente → NGINX → API 1 / API 2 → Kafka → Worker ETL → MongoDB

## Distribución normal

Con ambas instancias disponibles, seis solicitudes consecutivas fueron
distribuidas alternativamente entre API-1 y API-2 mediante round-robin.

## Caída de API 1

Se detuvo el servicio API 1 con:

docker compose stop api1

Las solicitudes posteriores fueron atendidas únicamente por API-2.
También se registró una emergencia correctamente, la cual fue enviada
a Kafka, procesada por el Worker y almacenada en MongoDB.

## Recuperación

Al iniciar nuevamente API 1, el health check la marcó como saludable
y NGINX volvió a incluirla en la distribución de tráfico.

## Resultado

La aplicación permaneció disponible durante la caída de una instancia
de la API, demostrando redundancia y tolerancia a fallos.

## Limitación

Kafka y MongoDB todavía funcionan con una sola instancia cada uno.
Por lo tanto, la redundancia actual protege la capa de API, pero todavía
existen puntos únicos de fallo en la mensajería y la base de datos.