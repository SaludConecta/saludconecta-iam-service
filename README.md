# saludconecta-iam-service

Servicio de **Identity & Access Management** de SaludConecta: cuentas de pacientes, profesionales y administradores, sesiones, roles, establecimientos y emisión de JWT (RS256).

> Proyecto académico. Todos los datos son ficticios.

## Requisitos
- .NET SDK 10
- Docker (infraestructura local y Testcontainers)
- Repos clonados lado a lado (`../saludconecta-contracts/`)

## Ejecutar en local
```bash
(cd ../saludconecta-contracts/local-env && docker compose up -d)   # PostgreSQL + RabbitMQ
dotnet tool restore
dotnet run --project src/SaludConecta.Iam.Interfaces               # http://localhost:5101
```
En `Development` se aplican las migraciones y se carga `../saludconecta-contracts/seed/users.json` (contraseña de la demo: `Demo1234!`).

- Swagger UI: http://localhost:5101/swagger
- OpenAPI: http://localhost:5101/openapi/v1.json
- Health: http://localhost:5101/health

## Tests
```bash
dotnet test        # unitarias + integración (PostgreSQL y RabbitMQ reales con Testcontainers)
```

## Migraciones
```bash
dotnet ef migrations add <Name> -p src/SaludConecta.Iam.Infrastructure -s src/SaludConecta.Iam.Interfaces -o Persistence/Migrations
```

## Configuración
Variables de entorno según `../saludconecta-contracts/local-env/README.md`:

| Clave | Uso |
|---|---|
| `ConnectionStrings__Default` | Base de datos `iam_db` |
| `RabbitMq__Host/Port/Username/Password` | Broker (exchange `saludconecta.events`) |
| `Auth__Issuer/Audience` | Emisión de JWT (`saludconecta-iam` / `saludconecta-api`) |
| `Seed__Enabled/Path` | Carga idempotente de `seed/users.json` |
| `Database__MigrateOnStartup` | Aplica migraciones al iniciar (activo en Development) |

Documentación completa del servicio y reglas: [AGENTS.md](AGENTS.md).
