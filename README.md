# WebApiFarmaAhorro

API REST en .NET 7 para administrar doctores y citas medicas usando ASP.NET Core Web API, Entity Framework Core y SQLite.

## Requisitos cubiertos

- CRUD de doctores.
- CRUD operativo de citas: crear, consultar, actualizar y cancelar.
- Validaciones de entrada con respuestas consistentes.
- Reglas de negocio:
  - No se permiten traslapes de horarios para citas activas del mismo doctor.
  - Las citas canceladas no bloquean horarios.
  - No se puede agendar con doctores inactivos.
  - No se puede modificar ni cancelar una cita completada.
  - No se puede eliminar un doctor con citas futuras activas.
- Filtros, paginacion y ordenamiento en `GET /api/appointments`.
- Persistencia SQLite con migracion inicial.
- Swagger habilitado en ambiente `Development`.
- Ambiente Docker para compilar y ejecutar la API.

## Ejecutar con Docker

```bash
docker compose up --build
```

La API quedara disponible en:

- Swagger: `http://localhost:8080/swagger`
- Base URL: `http://localhost:8080`

SQLite se persiste en `./data/appointments.db`.

## Pruebas unitarias

Requiere .NET SDK 7 instalado:

```bash
dotnet test WebApiFarmaAhorro.sln --configuration Release
```

## Ejecutar localmente

Requiere .NET SDK 7 instalado.

```bash
dotnet restore
dotnet run --project src/WebApiFarmaAhorro.Api/WebApiFarmaAhorro.Api.csproj
```

La base de datos local se crea automaticamente con EF Core en `appointments.db`.

## Endpoints principales

### Doctores

- `POST /api/doctors`
- `GET /api/doctors`
- `GET /api/doctors/{id}`
- `PUT /api/doctors/{id}`
- `DELETE /api/doctors/{id}`

Ejemplo para crear doctor:

```json
{
  "name": "Dra. Ana Perez",
  "specialty": "Cardiologia",
  "isActive": true
}
```

### Citas

- `POST /api/appointments`
- `GET /api/appointments`
- `GET /api/appointments/{id}`
- `PUT /api/appointments/{id}`
- `PATCH /api/appointments/{id}/cancel`

Ejemplo para crear cita:

```json
{
  "doctorId": 1,
  "patientName": "Juan Garcia",
  "appointmentDate": "2026-06-01T15:00:00Z",
  "durationMinutes": 60,
  "status": "Scheduled",
  "notes": "Primera consulta"
}
```

## Filtros de citas

`GET /api/appointments` soporta:

- `doctorId`
- `status`: `Scheduled`, `Completed`, `Cancelled`
- `patientName`
- `appointmentDateFrom`
- `appointmentDateTo`
- `page`: default `1`
- `pageSize`: default `10`, maximo `50`
- `sortBy`: `appointmentDate` o `createdAt`
- `sortOrder`: `asc` o `desc`

Ejemplo:

```http
GET /api/appointments?status=Scheduled&doctorId=1&page=1&pageSize=10&sortBy=appointmentDate&sortOrder=asc
```

Respuesta paginada:

```json
{
  "data": [],
  "total": 0,
  "page": 1,
  "pageSize": 10
}
```
