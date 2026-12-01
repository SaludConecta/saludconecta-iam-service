# AGENTS.md: saludconecta-iam-service (Identity & Access Management)

## Contexto del proyecto
SaludConecta es una capa de interoperabilidad clínica para la red del MINSA. Lee información de los sistemas de historia clínica (SIHCE) mediante HL7 FHIR en modo solo lectura y la presenta a profesionales autorizados (portal web) y a pacientes (app móvil). El paciente controla quién accede mediante consentimientos, y todo acceso queda auditado con evidencia verificable.

Es un proyecto académico (curso Arquitecturas Emergentes, UPC) que se desarrolla **como si fuera real**. El entregable es un **MVP demostrable**: las fuentes FHIR son servidores simulados y **todos los datos son ficticios**.

Arquitectura: 5 microservicios .NET (uno por bounded context), cada uno con su **propia base de datos PostgreSQL**, comunicados por REST (síncrono) y eventos en RabbitMQ con patrón Outbox (asíncrono), detrás de un API Gateway (YARP).

| Servicio | Responsabilidad |
|---|---|
| `saludconecta-iam-service` | Cuentas, sesiones, roles, establecimientos, emisión de JWT |
| `saludconecta-consent-service` | Solicitudes de acceso, consentimientos (event sourcing), acceso de emergencia, auditoría de accesos, cadena de hashes, anclaje blockchain, notificaciones |
| `saludconecta-integration-service` | Conectores FHIR, normalización, ODS por red, hash por recurso, documentos |
| `saludconecta-consultation-service` | Búsqueda de pacientes, resumen, historial, resultados y tendencias, documentos y referencias, asistente de IA, glosario |
| `saludconecta-alerts-service` | Reglas de inconsistencia, alertas priorizadas, revisión profesional |
| `saludconecta-api-gateway` | Enrutamiento, validación de JWT, rate limiting, CORS |
| `saludconecta-anchoring-contract` | Contrato Solidity de anclaje de hashes raíz (Hardhat) |
| `saludconecta-web-app` | Portal Clínico Web (Angular) para profesionales y administradores |
| `saludconecta-mobile-app` | App del paciente (Flutter, Android) |
| `saludconecta-contracts` | **Fuente de verdad compartida**: OpenAPI, eventos, features Gherkin, inventario de pantallas, datos semilla y entorno local (Docker Compose) |

Todos los repos se clonan lado a lado en una misma carpeta; los contratos están en `../saludconecta-contracts/`.

## Este servicio
**Identity & Access Management (IAM)** es un dominio de soporte. Administra la identidad digital: registro de pacientes y profesionales, inicio y cierre de sesión, roles, pertenencia a establecimientos, perfil, y emisión y validación de JWT.

**No le corresponde** decidir si un profesional puede ver datos clínicos (eso lo decide Consent & Traceability) ni almacenar información clínica.

Trazabilidad: EP001 · US001, US002, US004, US005, US006 · TS001, TS002 · RF-01 a RF-04.

## Modelo de dominio
- **`UserAccount`** (aggregate root): `AccountId`, `DocumentNumber` (tipo + número), nombres, `Email`, celular opcional, `PasswordHash`, `UserRole`, `AccountStatus`, profesión (solo profesionales), `EstablishmentId` (profesionales y administradores), `PatientId` (solo pacientes; se genera al registrarse).
- **`UserSession`**: `SessionId`, cuenta, refresh token (hash), emisión, expiración, `SessionStatus`.
- **`Establishment`**: catálogo de los establecimientos de la red (seed: 10 establecimientos ficticios de una RIS).
- **`PatientIdentity`**: registro de identidad de pacientes conocidos (`PatientId`, documento, nombres, fecha de nacimiento), **tengan o no cuenta**. Una cuenta `PATIENT` siempre apunta a un `PatientIdentity`. Si un paciente se registra con un documento que ya existe como identidad sin cuenta, se vincula a ese `PatientId` (no se crea otro). Esto permite buscar y atender por emergencia a pacientes sin la app.
- **`ServiceClient`**: clientes de servicio (`clientId`, hash del secreto) para los tokens internos.
- Value objects: `DocumentNumber` (DNI: 8 dígitos; carné de extranjería: hasta 12 caracteres; pasaporte), `Email`, `EstablishmentId`, `AccountId`, `SessionId`.
- Enums: `UserRole` (`PATIENT`, `PROFESSIONAL`, `ADMIN`), `AccountStatus` (`ACTIVE`, `LOCKED`, `INACTIVE`), `SessionStatus` (`ACTIVE`, `REVOKED`, `EXPIRED`).

## Reglas de negocio
- El documento y el correo son únicos. Un registro duplicado o incompleto se rechaza (US001 E02).
- Tras 3 intentos fallidos, la cuenta queda bloqueada 15 minutos.
- Las contraseñas se guardan con `PasswordHasher<T>` de ASP.NET Core Identity (PBKDF2). Nunca se guardan en texto plano ni se registran en logs.
- Al desactivar un profesional se revocan todas sus sesiones y se publica `ProfessionalDeactivatedEvent`. C&T deja de autorizarlo en menos de 15 s, sin esperar a que venza su JWT.
- El cierre de sesión revoca el refresh token; el historial de sesiones se conserva.
- **Seed:** si `Seed__Enabled=true`, al iniciar se cargan de forma idempotente `../saludconecta-contracts/seed/users.json`: establecimientos, cuentas demo (con sus `patientId` fijos), pacientes sin cuenta y clientes de servicio. No hay autoregistro de administradores.
- Claves RSA para firmar JWT: en Development se generan y guardan localmente si no existen; en producción se leen de la configuración o de un KMS. `jwks.json` publica la clave pública con su `kid`.
- Solo `ADMIN` registra y desactiva profesionales.

## Contrato
### Endpoints públicos (vía Gateway)
| Método | Ruta | Rol | US |
|---|---|---|---|
| POST | `/api/v1/patient-accounts` | Público | US001 |
| POST | `/api/v1/sessions` | Público | US002 |
| POST | `/api/v1/sessions/refresh` | Público (con refresh token) | US002 |
| DELETE | `/api/v1/sessions/current` | Autenticado | US002 |
| GET | `/api/v1/me` | Autenticado | US006 |
| PATCH | `/api/v1/me/contact` | Autenticado | US006 |
| POST | `/api/v1/professional-accounts` | ADMIN | US004 |
| GET | `/api/v1/professional-accounts?document=&establishmentId=&profession=&status=&page=&size=` | ADMIN | US004, US005 |
| GET | `/api/v1/professional-accounts/{accountId}` | ADMIN | US005 |
| PATCH | `/api/v1/professional-accounts/{accountId}/deactivation` | ADMIN | US005 |
| GET | `/api/v1/establishments` | ADMIN, PROFESSIONAL | US004 |
| GET | `/.well-known/jwks.json` | Público | TS002 |

### Endpoints internos
| Método | Ruta | Consumidor | Propósito |
|---|---|---|---|
| GET | `/internal/v1/users/{userId}` | C&T, CCC, CI | Nombre, rol, establecimiento y documento (este último solo para pacientes). `{userId}` acepta `accountId` o `patientId` (con o sin cuenta); para identificar al paciente se lee `patientId`, no `userId` |
| GET | `/internal/v1/patient-accounts?documentType=&documentNumber=` | CCC | Resolver un paciente por documento (búsqueda); devuelve `hasAccount` |
| POST | `/internal/v1/service-tokens` | Todos | Token de servicio (client credentials) |
| POST | `/internal/v1/credentials/verify` | C&T | Reautenticación para el acceso de emergencia (`accountId` + contraseña → válido/no válido; cuenta como intento fallido) |

### Eventos
- **Publica:** `PatientRegisteredEvent`, `ProfessionalRegisteredEvent`, `ProfessionalDeactivatedEvent`.
- **Consume:** ninguno.

## Tablas
`user_accounts`, `patient_identities`, `user_sessions`, `establishments`, `service_clients`, `outbox_messages`.

## Documentos de referencia (en `../saludconecta-contracts/`)
Léelos antes de implementar. Son la fuente de verdad; este archivo solo los resume.

| Archivo | Para qué |
|---|---|
| `openapi/iam-service.yaml` | **Tu contrato**: impleméntalo tal cual |
| `events/events.md` | Sobre, routing keys y payloads de eventos |
| `features/identity-access.feature` | Escenarios de aceptación: cada uno debe tener al menos un test |
| `seed/` y `local-env/README.md` | Datos demo, puertos y convención de configuración |

## Stack
- C# / **.NET 10 (LTS)**, ASP.NET Core Web API con controllers.
- **EF Core + Npgsql**, PostgreSQL 16 (base de datos propia de este servicio). Migraciones con `dotnet ef`.
- **RabbitMQ** con el cliente oficial `RabbitMQ.Client` y patrón **Outbox** propio. No se usan MediatR ni MassTransit (licencia).
- OpenAPI con `Microsoft.AspNetCore.OpenApi`, UI en `/swagger`.
- Tests: **xUnit + Moq** (unitarias) y **Testcontainers** (integración con PostgreSQL y RabbitMQ reales).
- Errores en formato **ProblemDetails (RFC 9457)**.
- Logging estructurado con `ILogger` y `correlationId` (cabecera `X-Correlation-Id`, propagada en llamadas y eventos).

## Estructura (Clean Architecture)
```
src/
  SaludConecta.Iam.Domain/          # Agregados, entidades, value objects, enums, eventos de dominio, interfaces de repositorio. Sin dependencias externas.
  SaludConecta.Iam.Application/     # Commands, Queries, Handlers, puertos (interfaces) hacia infraestructura. Sin HTTP ni EF.
  SaludConecta.Iam.Infrastructure/  # EF Core (DbContext, configuraciones, repositorios), Outbox, consumidores RabbitMQ, clientes HTTP, adaptadores.
  SaludConecta.Iam.Interfaces/      # API: Controllers, Resources (DTO), Assemblers, Program.cs, middlewares.
tests/
  SaludConecta.Iam.UnitTests/
  SaludConecta.Iam.IntegrationTests/
Dockerfile                            # multi-stage, expone 8080 (lo usa el perfil "apps" de local-env)
```
Reglas de dependencia: `Domain` ← `Application` ← `Infrastructure` / `Interfaces`. Domain no referencia a nadie. Application no contiene lógica HTTP. Los controllers solo traducen (Resource → Command/Query → Resource) y delegan.

Patrón de casos de uso (sin librería): `ICommandHandler<TCommand, TResult>` y `IQueryHandler<TQuery, TResult>` propios, registrados por inyección de dependencias.

## Comandos
```bash
(cd ../saludconecta-contracts/local-env && docker compose up -d)   # infraestructura compartida
dotnet restore
dotnet build
dotnet test                               # unitarias + integración (requiere Docker para Testcontainers)
dotnet ef migrations add <Name> -p src/SaludConecta.Iam.Infrastructure -s src/SaludConecta.Iam.Interfaces
dotnet run --project src/SaludConecta.Iam.Interfaces
```
Configuración por variables de entorno, siguiendo la convención de `../saludconecta-contracts/local-env/README.md` (`ConnectionStrings__Default`, `RabbitMq__*`, `Auth__*`, `Services__*`, `ServiceClient__*`). `appsettings.Development.json` solo lleva valores locales ficticios que apuntan a `localhost`. Puerto local: **5101** (en Docker, 8080).

## Autenticación y autorización (contrato común)
- JWT firmado con **RS256** por IAM. Los servicios lo validan con las claves de `GET <IAM_BASE_URL>/.well-known/jwks.json` (issuer `saludconecta-iam`, audience `saludconecta-api`).
- Claims: `sub` (accountId), `role` (`PATIENT` | `PROFESSIONAL` | `ADMIN`), `establishmentId` (solo profesionales y administradores), `patientId` (solo pacientes), `sid` (sessionId).
- Access token de 10 min y refresh token de 8 h (rotativo).
- El Gateway valida el JWT, pero **cada servicio lo vuelve a validar** (defensa en profundidad).
- Rol `PATIENT`: solo puede consultar recursos con su propio `patientId` (titularidad).
- Rol `PROFESSIONAL`: requiere un consentimiento vigente o un acceso de emergencia vigente sobre el paciente (lo decide C&T).
- Rol `ADMIN`: gestiona el personal y revisa los accesos de emergencia; **no** ve datos clínicos.
- Llamadas internas (`/internal/v1/*`): token de servicio (client credentials emitido por IAM, claim `role=SERVICE`). El Gateway nunca expone `/internal`.

## Reglas que nunca se rompen
1. **Ningún dato clínico se entrega sin autorización y auditoría confirmadas.** Antes de responder con información clínica se llama a `POST /internal/v1/authorizations/check` y a `POST /internal/v1/access-records` (Consent & Traceability). Si la auditoría falla, la consulta se rechaza. Una sesión válida **no** reemplaza esta verificación.
2. **"No disponible" no significa ausencia clínica.** Si una fuente no respondió o no hay datos, se informa "Información no disponible", nunca "Sin alergias" o similar. La cobertura parcial se marca como `PARTIAL`.
3. **Los registros de origen nunca se modifican.** SaludConecta solo lee FHIR; las observaciones y revisiones se guardan aparte.
4. **El asistente de IA no diagnostica ni recomienda tratamientos.** Solo localiza datos autorizados y explica términos del glosario.
5. **Los datos clínicos nunca se escriben en logs**, eventos ni mensajes de error. En los logs solo van identificadores y el `correlationId`.
6. **Ningún servicio accede a la base de datos de otro.** Solo se usan sus APIs o eventos.
7. **Solo datos ficticios.** No se suben secretos, credenciales ni datos reales al repositorio.

## Formato de eventos (RabbitMQ)
Exchange `saludconecta.events` (tipo topic). Routing key = nombre del evento en kebab-case (`consent-granted`). Cola por consumidor: `<servicio>.<evento>`.
```json
{ "eventId": "uuid", "eventType": "ConsentGrantedEvent", "version": 1,
  "occurredAt": "2026-12-01T15:00:00Z", "correlationId": "uuid",
  "producer": "consent-service", "payload": { } }
```
El `payload` solo lleva identificadores y metadatos, **nunca datos clínicos**. Para cambiar un evento se crea una nueva `version`; no se rompe la anterior.

## Convenciones de código (cap. VII, 7.1.3 del informe)
- Todo el código, rutas, tablas y commits en **inglés**. Textos para el usuario y documentación funcional en español.
- Nombres de clases y métodos públicos en PascalCase; interfaces con `I`; campos privados en `_camelCase`; métodos asíncronos con sufijo `Async`.
- Sufijos: `Controller`, `Resource` (DTO HTTP), `Command`, `Query`, `CommandHandler`, `QueryHandler`, `Repository`, `Event` (sustantivo + verbo en pasado: `ConsentGrantedEvent`).
- Tablas y columnas en `snake_case`.
- No se usan abreviaturas ambiguas (`cmd`, `svc`, `mgr`, `dataObj`).
- Los eventos de integración se publican **solo** mediante la Outbox (tabla `outbox_messages`, en la misma transacción que el cambio). Ningún handler publica directamente en RabbitMQ.
- Los consumidores son **idempotentes**: tabla `inbox_messages` con el `eventId` procesado.
- Códigos HTTP: 200, 201, 204, 400 (validación), 401 (sin autenticar), 403 (sin permiso o consentimiento), 404, 409 (conflicto de estado), 503 (fuente FHIR o IA no disponible).
- Tests: clase `<Clase>Tests`, método `Should_<Resultado>_When_<Condición>`. Las pruebas unitarias no usan base de datos ni servicios reales.

## Git y flujo de trabajo
- **GitFlow**: `main`, `develop`, `feature/<id>-<descripcion>` (ej. `feature/US008-consent-grant`), `release/<semver>`, `hotfix/<descripcion>`. Las ramas feature se crean desde `develop`.
- **Conventional Commits** en inglés: `feat(consent): add revoke endpoint`. No se aceptan mensajes como "cambios" o "update".
- Toda integración a `develop` o `main` es por pull request, con build y tests en verde en GitHub Actions.

## Definición de terminado
- [ ] Cumple los escenarios de la US/TS en `../saludconecta-contracts/features/`.
- [ ] Respeta exactamente `../saludconecta-contracts/openapi/` y `events/events.md` (nombres, tipos, códigos HTTP).
- [ ] Tiene tests unitarios del dominio y de los handlers, y un test de integración del endpoint.
- [ ] No hay datos clínicos en logs ni secretos en el código.
- [ ] `dotnet build` y `dotnet test` pasan sin advertencias nuevas.

## Lo que el agente NO debe hacer
- **Editar `../saludconecta-contracts/`.** Si el contrato no alcanza o tiene un error, detente y descríbelo; el equipo lo cambia allí.
- Implementar rutas, campos o eventos que no estén en el contrato.
- Acceder a la base de datos de otro servicio o duplicar sus reglas de negocio.
- Agregar dependencias con licencia comercial o no revisada.
- Inventar campos que no existen en el contrato o en el informe. Ante una duda de negocio, **preguntar** en vez de suponer.
- Desactivar validaciones de seguridad, auditoría o integridad para que un test pase.
