---

description: "Tareas para implementar Addresses (API de Direcciones)"
---

# Tasks: Addresses (API de Direcciones)

**Input**: Documentos de diseño en `/specs/001-addresses/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md)

**Tests**: incluidas. La spec pide TDD: en cada grupo, la prueba se escribe primero y debe fallar antes de implementar. `Commons` se comprueba con las pruebas de los proyectos que lo usan.

**Organization**: agrupadas por historia de usuario, en orden de prioridad. HU5 (P2) se adelanta a HU8, porque el alta usa los identificadores de tipo de asentamiento que entrega.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: se puede hacer en paralelo (archivos distintos, sin depender de tareas incompletas)
- **[Story]**: historia a la que pertenece (US1 a US9, equivalentes a HU1 a HU9)
- "R1" a "R17" son las decisiones de [research.md](research.md)

## Path Conventions

- Proyectos compartidos: `src/infrastructure/`
- Proyectos de la spec: `src/services/Addresses/`
- Todo el código sigue las convenciones de `CLAUDE.md`: nombres en inglés, sangría de 2 espacios, sufijo `Async`, `ConfigureAwait(false)`, sufijo `DTO` y sin espacios de nombres sin usar

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: crear la solución y los proyectos vacíos

- [X] T001 Crear los directorios `config`, `src`, `src/infrastructure` y `src/services` (R17), y en la raíz del repositorio `NetErp.slnx`, `Directory.Build.props` (net11.0, nullable, implicit usings), `Directory.Packages.props` con las versiones de R1, `.editorconfig` (2 espacios y salto de línea final) y `.dockerignore` (excluye `bin`, `obj`, `.env`, `config`, `specs` y los certificados con `**/*.pfx`, para que no entren en las imágenes)
- [X] T002 Crear el proyecto `src/infrastructure/Commons/Commons.csproj` con referencia al framework `Microsoft.AspNetCore.App` y los paquetes de Commons de R1
- [X] T003 Crear los proyectos `src/services/Addresses/Addresses.Domain/Addresses.Domain.csproj`, `src/services/Addresses/Addresses.Application/Addresses.Application.csproj`, `src/services/Addresses/Addresses.Infrastructure/Addresses.Infrastructure.csproj` y `src/services/Addresses/Addresses.Api/Addresses.Api.csproj`, con las referencias definidas en plan.md (la ruta a `Commons` está en R17) y el mismo `UserSecretsId` (`neterp-addresses`) en Application y Api (R16). Crear en esos secrets `ConnectionStrings:Addresses` y `ConnectionStrings:AddressesContainer` con valor vacío, solo si no existen
- [X] T004 Crear el proyecto de pruebas `src/services/Addresses/Addresses.Test/Addresses.Test.csproj` con NUnit, Mvc.Testing y Testcontainers.MsSql, y referencia a `Addresses.Api`
- [X] T005 Registrar todos los proyectos en `NetErp.slnx`, en las carpetas `/src/infrastructure/` y `/src/services/Addresses/` (R17), y comprobar que `dotnet build NetErp.slnx` termina sin advertencias (depende de T001 a T004)

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: entidades, acceso a datos, entorno de pruebas y `Commons`

**⚠️ CRITICAL**: ninguna historia puede empezar antes de terminar esta fase

### Entidades y acceso a datos

Las restricciones de cada campo están en [data-model.md](data-model.md); cada tarea cita los campos que implementa. T006 a T013 crean clases `partial` que incluyen también las propiedades de navegación `virtual` de data-model.md.

- [X] T006 [P] Crear la entidad `Country` en `src/services/Addresses/Addresses.Domain/Entities/Country.cs` según data-model.md: `Country.Id`, `Country.Code`, `Country.Iso2`, `Country.Iso3`, `Country.Name`, `Country.ZipCodeRegex`, `Country.SatRegistrationRegex`, `Country.Region`, `Country.CoatOfArms`, `Country.Flag`
- [X] T007 [P] Crear la entidad `City` (estado) en `src/services/Addresses/Addresses.Domain/Entities/City.cs` según data-model.md: `City.CountryId`, `City.Id`, `City.Code`, `City.Iso`, `City.Name`, `City.CoatOfArms`
- [X] T008 [P] Crear la entidad `Municipality` en `src/services/Addresses/Addresses.Domain/Entities/Municipality.cs` según data-model.md: `Municipality.CityId`, `Municipality.Id`, `Municipality.Code`, `Municipality.Iso`, `Municipality.Name`
- [X] T009 [P] Crear la entidad `Locality` en `src/services/Addresses/Addresses.Domain/Entities/Locality.cs` según data-model.md: `Locality.MunicipalityId`, `Locality.Id`, `Locality.Code`, `Locality.Name`, `Locality.IsUrban`, `Locality.Latitude`, `Locality.Longitude`
- [X] T010 [P] Crear la entidad `SettlementType` en `src/services/Addresses/Addresses.Domain/Entities/SettlementType.cs` según data-model.md: `SettlementType.Id`, `SettlementType.Name`
- [X] T011 [P] Crear la entidad `Settlement` en `src/services/Addresses/Addresses.Domain/Entities/Settlement.cs` según data-model.md: `Settlement.SettlementTypeId`, `Settlement.LocalityId`, `Settlement.Id`, `Settlement.Code`, `Settlement.Name`, `Settlement.ZipCode`
- [X] T012 [P] Crear la entidad `Street` en `src/services/Addresses/Addresses.Domain/Entities/Street.cs` según data-model.md: `Street.SettlementId`, `Street.Id`, `Street.Name`
- [X] T013 [P] Crear la entidad `Address` en `src/services/Addresses/Addresses.Domain/Entities/Address.cs` según data-model.md: `Address.StreetId`, `Address.StreetAId`, `Address.StreetBId`, `Address.Id`, `Address.ZipCode`, `Address.InternalNumber`, `Address.ExternalNumber`, `Address.Indications`
- [X] T014 Crear el entorno de pruebas en `src/services/Addresses/Addresses.Test/Integration/`: `Schema.sql` (tablas del Anexo A de spec.md, con `Settlement.Code` nulo), `SqlServerFixture.cs` (Testcontainers con la intercalación `SQL_Latin1_General_CP1_CI_AS`), `AddressesApiFactory.cs` (entorno `Testing` y cadena del contenedor con `UseSetting`, para no cargar los secrets de `erp`; R15) y `TestData.cs`
- [X] T015 Escribir las pruebas de persistencia en `src/services/Addresses/Addresses.Test/Integration/PersistenceTests.cs`: lee y relaciona las ocho entidades, y genera los identificadores solo en las tablas con identidad (depende de T006 a T014)
- [X] T016 Implementar `AddressesDbContext` en `src/services/Addresses/Addresses.Infrastructure/Persistence/AddressesDbContext.cs` y una clase de configuración por entidad en `src/services/Addresses/Addresses.Infrastructure/Persistence/Configurations/`, con las longitudes, precisión, llaves y relaciones de data-model.md: `Country.Id`, `Country.Iso2`, `Country.Iso3`, `Country.Region`, `City.Id`, `City.Iso`, `Municipality.Iso`, `Locality.Latitude`, `Locality.Longitude`, `Settlement.Code`, `Settlement.ZipCode`, `Address.ZipCode`, `Address.InternalNumber`, `Address.ExternalNumber` (depende de T015)

### Commons

`Commons` no lleva pruebas propias: lo comprueban las pruebas de los proyectos que lo usan, según la tabla de [research.md, R15](research.md#r15-pruebas).

- [X] T017 Escribir las pruebas de arranque en `src/services/Addresses/Addresses.Test/Integration/StartupTests.cs`: no arranca si `ConnectionStrings:Addresses` falta o está vacía (FR-026), publica `/openapi/v1.json` y registra la telemetría (FR-028) (depende de T014)
- [X] T018 Implementar `ICommand`, `IQuery`, `ICommandHandler`, `IQueryHandler`, `IPipelineBehavior`, `IMediator` (`SendAsync`, `QueryAsync`) y `Mediator` en `src/infrastructure/Commons/Mediator/`
- [X] T019 Implementar `AddMultiLanguageSupport` y `ResxLocalizer` en `src/infrastructure/Commons/I18n/`, y los textos comunes en `src/infrastructure/Commons/Resources/CommonMessages.resx` (es-MX) y `CommonMessages.en-US.resx`, según R10
- [X] T020 Implementar `NotFoundException`, `InconsistentDataException`, `ServiceUnavailableException` y los cuatro comportamientos del Mediator (`CommandUnhandledExceptionHandler`, `CommandValidationExceptionHandler`, `QueryUnhandledExceptionHandler`, `QueryValidationExceptionHandler`) en `src/infrastructure/Commons/ExceptionHandlers/` (depende de T018)
- [X] T021 Implementar `ValidationExceptionHandler` (errores por campo en snake_case) y `GenericExceptionHandler` en `src/infrastructure/Commons/ExceptionHandlers/` (depende de T019, T020)
- [X] T022 Implementar `IEndpoint`, la extensión de `IEndpointRouteBuilder` que registra todos los `IEndpoint` en el grupo `/api/v1/<spec>` (R2) y `ValidationFilter<T>` en `src/infrastructure/Commons/EndPoints/` (depende de T021)
- [X] T023 Implementar `PaginationDTO` con su lectura desde `X-Pagination`, `PaginationValidator` y la escritura del encabezado de respuesta en `src/infrastructure/Commons/EndPoints/`, según R3 (depende de T021)
- [X] T024 Implementar `RegistrationOfApplicationServices` y `RegistrationOfInfrastructureServices<TContext>` en `src/infrastructure/Commons/AppServices/`, según R16 (depende de T020)
- [X] T025 Implementar `RegistrationOfI18n` y `RegistrationOfOpenApi` en `src/infrastructure/Commons/AppServices/`: servidor `/`, `Accept-Language` en todas las operaciones y `X-Pagination` en las paginadas (depende de T019, T023)
- [X] T026 Implementar `ObservabilitySettings` y `ObservabilityExtensions` en `src/infrastructure/Commons/Observability/`, según R14, sin registrar los datos de las direcciones

### Arranque del Api

- [X] T027 [P] Crear `PagedResult<T>` en `src/services/Addresses/Addresses.Domain/Repositories/PagedResult.cs` y los textos de la spec en `src/services/Addresses/Addresses.Application/Resources/AddressesMessages.resx` (es-MX) y `AddressesMessages.en-US.resx`
- [X] T028 [P] Crear `CatalogItemDTO` (identificador y nombre) en `src/services/Addresses/Addresses.Application/Catalogs/CatalogItemDTO.cs`, compartido por municipios, localidades, colonias, calles y tipos de asentamiento
- [X] T029 Implementar `src/services/Addresses/Addresses.Api/Program.cs`: registro de servicios de Commons, JSON en snake_case, manejo de errores (con `ThrowOnBadRequest` activo, R9), idiomas, telemetría y endpoints con base `/api/v1/addresses` (depende de T022, T024, T025, T026, T016, T017)

**Checkpoint**: las pruebas de persistencia y de arranque pasan, y el Api arranca sin endpoints de negocio

---

## Phase 3: User Story 1 - Consultar países (Priority: P1) 🎯 MVP

**Goal**: consultar países paginados y filtrados, a través del Gateway y por HTTPS

**Independent Test**: llamar a `GET /api/v1/addresses/countries` sin parámetros, con un fragmento de nombre y con distintas páginas

### Tests for User Story 1

- [X] T030 [P] [US1] Escribir las pruebas del endpoint en `src/services/Addresses/Addresses.Test/Integration/GetCountriesTests.cs`: CA01, CA02, sin resultados, página 2, tamaño 25, página fuera de rango, paginación inválida, filtro sin acentos ("mex" encuentra "México" y "pena" no encuentra "Peña"), filtro vacío, nombres repetidos entre páginas, suma de todas las páginas igual al total (SC-003), límites y errores de `X-Pagination` (0, 1, 100, 101, no numérico y JSON inválido), `total_pages` (incluido un total de 0), mensajes en es-MX y en-US, y 503 sin base de datos
- [X] T031 [US1] Crear los proyectos vacíos `src/infrastructure/Gateway/Gateway.csproj` (referencia a Commons y `UserSecretsId` `neterp-gateway`) y `src/infrastructure/Gateway.Test/Gateway.Test.csproj`, y registrarlos en la carpeta `/src/infrastructure/` de `NetErp.slnx`
- [X] T032 [US1] Escribir las pruebas del Gateway en `src/infrastructure/Gateway.Test/GatewayRoutesTests.cs` según [contracts/gateway.md](contracts/gateway.md): reenvía `/api/v1/addresses/**` y `/openapi/addresses/v1.json` con sus encabezados, publica `/swagger` y `/scalar`, y rechaza rutas desconocidas (depende de T031)

### Implementation for User Story 1

- [X] T033 [US1] Crear `ICatalogRepository` con `SearchCountriesAsync` en `src/services/Addresses/Addresses.Domain/Repositories/ICatalogRepository.cs`
- [X] T034 [US1] Implementar `CatalogRepository` en `src/services/Addresses/Addresses.Infrastructure/Repositories/CatalogRepository.cs` con una búsqueda paginada reutilizable: filtro `Modern_Spanish_CI_AI` (R4), orden por nombre e identificador, total y página fuera de rango (R3) (depende de T033)
- [X] T035 [US1] Crear `CountryDTO`, `GetCountriesQuery` y su manejador en `src/services/Addresses/Addresses.Application/Catalogs/GetCountries/` (depende de T033)
- [X] T036 [US1] Crear el endpoint `GET /countries` con paginación, validación y documentación en `src/services/Addresses/Addresses.Api/Endpoints/GetCountriesEndpoint.cs` (depende de T034, T035)
- [X] T037 [P] [US1] Crear `src/services/Addresses/Addresses.Api/Dockerfile`: compila con `sdk:11.0`, ejecuta con `aspnet:11.0`, puerto 8080 y sin HTTPS; el contexto de compilación es la raíz del repositorio (R17)
- [X] T038 [US1] Implementar `src/infrastructure/Gateway/Program.cs`, `src/infrastructure/Gateway/appsettings.json` (rutas de YARP de R12) y `src/infrastructure/Gateway/Dockerfile` (compila con `sdk:11.0`), con telemetría, solo con HTTPS en el 8443 y con Swagger UI y Scalar (depende de T032)
- [X] T039 [P] [US1] Crear la configuración del Collector en `config/otel-collector/config.yaml`: entrada OTLP y salida `debug`
- [X] T040 [US1] Crear `docker-compose.yml` y `docker-compose.dcproj` en la raíz del repositorio, con `otel-collector`, `addresses-api` (Dockerfile en la ruta de R17 y sin puertos publicados) y `gateway` (8443), con `Observability__OtlpEndpoint` en los dos últimos (R14), las dependencias de [contracts/gateway.md](contracts/gateway.md) y `src/infrastructure/config/certs` montado en `/https`, en solo lectura (R12), registrar el proyecto en `NetErp.slnx` y comprobar que la solución sigue compilando (R13) (depende de T037, T038, T039)
- [X] T041 [US1] Preparar el certificado del Gateway según R12: si `KerstelPassword` no existe en los secrets de `src/infrastructure/Gateway/Gateway.csproj`, generar un valor aleatorio en base64 y guardarlo ahí, sin mostrarlo; crear `src/infrastructure/config/certs/certificado.pfx` con ese valor si el archivo no existe o si la contraseña se acaba de generar; y comprobar la confianza con `dotnet dev-certs https --check --trust`. Comprobar que Git ignora el archivo. Windows puede pedir al usuario que confirme la confianza (depende de T031)
- [X] T042 [US1] Crear `New-EnvFile.ps1` en la raíz del repositorio, que genera el `.env` a partir de los secrets de usuario según R12 y R13: `ConnectionStrings:AddressesContainer` de `neterp-addresses` (sustituido en T099) y `KerstelPassword` de `neterp-gateway`; falla con un mensaje claro si falta alguno. Comprobar que Git ignora el `.env` (depende de T040, T041)
- [X] T043 [US1] Levantar los contenedores y validar en `https://localhost:8443/swagger` las comprobaciones de países y de acceso de [quickstart.md](quickstart.md) (secciones 4, 5 y 6: SC-008 y solo HTTPS). Requiere que el usuario haya guardado las cadenas de conexión (sección 1) (depende de T036, T041, T042)

**Checkpoint**: países funciona de punta a punta a través del Gateway (MVP)

---

## Phase 4: User Story 2 - Consultar estados de un país (Priority: P1)

**Goal**: consultar los estados de un país

**Independent Test**: llamar a `GET /api/v1/addresses/states?country_id=` con un país conocido, con y sin fragmento de nombre

### Tests for User Story 2

- [X] T044 [P] [US2] Escribir las pruebas en `src/services/Addresses/Addresses.Test/Integration/GetStatesTests.cs`: CA03, CA04 y `country_id` ausente, no numérico, fuera de rango (`99999999999`) e inexistente

### Implementation for User Story 2

- [X] T045 [US2] Agregar `SearchCitiesAsync` a `src/services/Addresses/Addresses.Domain/Repositories/ICatalogRepository.cs` y a `src/services/Addresses/Addresses.Infrastructure/Repositories/CatalogRepository.cs`
- [X] T046 [US2] Crear `StateDTO`, `GetStatesQuery`, su manejador y el validador del identificador padre (texto numérico dentro del rango de su tipo, R9) en `src/services/Addresses/Addresses.Application/Catalogs/GetStates/` (depende de T045)
- [X] T047 [US2] Crear el endpoint `GET /states` en `src/services/Addresses/Addresses.Api/Endpoints/GetStatesEndpoint.cs`, con `country_id` documentado como entero obligatorio (depende de T046)

**Checkpoint**: HU1 y HU2 funcionan de forma independiente

---

## Phase 5: User Story 3 - Consultar municipios de un estado (Priority: P1)

**Goal**: consultar los municipios de un estado

**Independent Test**: llamar a `GET /api/v1/addresses/municipalities?state_id=` con un estado conocido, con y sin fragmento de nombre

### Tests for User Story 3

- [X] T048 [P] [US3] Escribir las pruebas en `src/services/Addresses/Addresses.Test/Integration/GetMunicipalitiesTests.cs`: CA05, CA06 y `state_id` ausente, no numérico, fuera de rango (`99999999999999999999`) e inexistente

### Implementation for User Story 3

- [X] T049 [US3] Agregar `SearchMunicipalitiesAsync` a `src/services/Addresses/Addresses.Domain/Repositories/ICatalogRepository.cs` y a `src/services/Addresses/Addresses.Infrastructure/Repositories/CatalogRepository.cs`
- [X] T050 [US3] Crear `GetMunicipalitiesQuery`, su manejador y su validador en `src/services/Addresses/Addresses.Application/Catalogs/GetMunicipalities/` (depende de T049)
- [X] T051 [US3] Crear el endpoint `GET /municipalities` en `src/services/Addresses/Addresses.Api/Endpoints/GetMunicipalitiesEndpoint.cs` (depende de T050)

**Checkpoint**: HU3 funciona de forma independiente

---

## Phase 6: User Story 4 - Consultar localidades de un municipio (Priority: P1)

**Goal**: consultar las localidades de un municipio

**Independent Test**: llamar a `GET /api/v1/addresses/localities?municipality_id=` con un municipio conocido, con y sin fragmento de nombre

### Tests for User Story 4

- [X] T052 [P] [US4] Escribir las pruebas en `src/services/Addresses/Addresses.Test/Integration/GetLocalitiesTests.cs`: CA07, CA08 y `municipality_id` ausente, no numérico e inexistente

### Implementation for User Story 4

- [X] T053 [US4] Agregar `SearchLocalitiesAsync` a `src/services/Addresses/Addresses.Domain/Repositories/ICatalogRepository.cs` y a `src/services/Addresses/Addresses.Infrastructure/Repositories/CatalogRepository.cs`
- [X] T054 [US4] Crear `GetLocalitiesQuery`, su manejador y su validador en `src/services/Addresses/Addresses.Application/Catalogs/GetLocalities/` (depende de T053)
- [X] T055 [US4] Crear el endpoint `GET /localities` en `src/services/Addresses/Addresses.Api/Endpoints/GetLocalitiesEndpoint.cs` (depende de T054)

**Checkpoint**: HU4 funciona de forma independiente

---

## Phase 7: User Story 6 - Consultar colonias de una localidad (Priority: P1)

**Goal**: consultar las colonias de una localidad, solo con identificador y nombre

**Independent Test**: llamar a `GET /api/v1/addresses/settlements?locality_id=` con una localidad conocida, con y sin fragmento de nombre

### Tests for User Story 6

- [X] T056 [P] [US6] Escribir las pruebas en `src/services/Addresses/Addresses.Test/Integration/GetSettlementsTests.cs`: CA11, CA12, `locality_id` ausente, no numérico e inexistente, y colonias repetidas como resultados separados sin código postal

### Implementation for User Story 6

- [X] T057 [US6] Agregar `SearchSettlementsAsync` a `src/services/Addresses/Addresses.Domain/Repositories/ICatalogRepository.cs` y a `src/services/Addresses/Addresses.Infrastructure/Repositories/CatalogRepository.cs`
- [X] T058 [US6] Crear `GetSettlementsQuery`, su manejador y su validador en `src/services/Addresses/Addresses.Application/Catalogs/GetSettlements/` (depende de T057)
- [X] T059 [US6] Crear el endpoint `GET /settlements` en `src/services/Addresses/Addresses.Api/Endpoints/GetSettlementsEndpoint.cs` (depende de T058)

**Checkpoint**: HU6 funciona de forma independiente

---

## Phase 8: User Story 7 - Consultar calles de una colonia (Priority: P1)

**Goal**: consultar las calles de una colonia

**Independent Test**: llamar a `GET /api/v1/addresses/streets?settlement_id=` con una colonia conocida, con y sin fragmento de nombre

### Tests for User Story 7

- [X] T060 [P] [US7] Escribir las pruebas en `src/services/Addresses/Addresses.Test/Integration/GetStreetsTests.cs`: CA13, CA14 y `settlement_id` ausente, no numérico e inexistente

### Implementation for User Story 7

- [X] T061 [US7] Agregar `SearchStreetsAsync` a `src/services/Addresses/Addresses.Domain/Repositories/ICatalogRepository.cs` y a `src/services/Addresses/Addresses.Infrastructure/Repositories/CatalogRepository.cs`
- [X] T062 [US7] Crear `GetStreetsQuery`, su manejador y su validador en `src/services/Addresses/Addresses.Application/Catalogs/GetStreets/` (depende de T061)
- [X] T063 [US7] Crear el endpoint `GET /streets` en `src/services/Addresses/Addresses.Api/Endpoints/GetStreetsEndpoint.cs` (depende de T062)

**Checkpoint**: se puede navegar de país a calle

---

## Phase 9: User Story 5 - Consultar tipos de asentamiento (Priority: P2)

**Goal**: consultar todos los tipos de asentamiento, sin paginar

**Independent Test**: llamar a `GET /api/v1/addresses/settlement-types` con y sin fragmento de nombre

### Tests for User Story 5

- [X] T064 [P] [US5] Escribir las pruebas en `src/services/Addresses/Addresses.Test/Integration/GetSettlementTypesTests.cs`: CA09 con más de 10 tipos y sin `X-Pagination`, CA10 y sin resultados

### Implementation for User Story 5

- [X] T065 [US5] Agregar `SearchSettlementTypesAsync` a `src/services/Addresses/Addresses.Domain/Repositories/ICatalogRepository.cs` y a `src/services/Addresses/Addresses.Infrastructure/Repositories/CatalogRepository.cs`
- [X] T066 [US5] Crear `GetSettlementTypesQuery` y su manejador en `src/services/Addresses/Addresses.Application/Catalogs/GetSettlementTypes/` (depende de T065)
- [X] T067 [US5] Crear el endpoint `GET /settlement-types` en `src/services/Addresses/Addresses.Api/Endpoints/GetSettlementTypesEndpoint.cs` (depende de T066)

**Checkpoint**: HU5 funciona de forma independiente

---

## Phase 10: User Story 8 - Guardar una dirección (Priority: P1)

**Goal**: guardar direcciones y crear las colonias y calles que falten, todo o nada

**Independent Test**: guardar una dirección sobre una calle existente y otra sobre una calle nueva, enviar una inválida y revisar las respuestas y las tablas de la base de pruebas

### Tests for User Story 8

- [X] T068 [P] [US8] Escribir las pruebas de altas válidas en `src/services/Addresses/Addresses.Test/Integration/CreateAddressTests.cs`: CA15 y escenarios 2 a 5 de HU8, calle B sin A, calles iguales, calle nueva repetida en la petición, acentos y mayúsculas, espacios en los extremos, sin código postal, colonia repetida (identificador menor) y colonia con otro tipo
- [X] T069 [P] [US8] Escribir las pruebas de rechazos en `src/services/Addresses/Addresses.Test/Integration/CreateAddressValidationTests.cs`: escenarios 6, 7, 8 y 10 de HU8, calles A o B incompletas, `locality_id` y `settlement_type_id` no numéricos, nombres con solo espacios, todos los errores juntos con nombres en snake_case, 503 si falla la base durante la validación, y ningún registro nuevo
- [X] T070 [P] [US8] Escribir las pruebas de dirección idéntica y atomicidad en `src/services/Addresses/Addresses.Test/Integration/CreateAddressConsistencyTests.cs`: 200 con el mismo identificador, nulo igual a vacío, "4b" distinto de "4B", direcciones que solo difieren en las indicaciones, en la calle A o en la calle B son distintas, y ni la colonia ni la calle nuevas quedan guardadas si falla la inserción de la dirección (forzada con una restricción `CHECK` en la base de pruebas, sin triggers)

### Implementation for User Story 8

- [X] T071 [P] [US8] Crear `CreateAddressDTO`, `AddressStreetDTO` y `AddressIdDTO` en `src/services/Addresses/Addresses.Application/AddressManagement/CreateAddress/`, con recorte de espacios y vacíos como nulos
- [X] T072 [US8] Agregar `LocalityExistsAsync` y `SettlementTypeExistsAsync` a `src/services/Addresses/Addresses.Domain/Repositories/ICatalogRepository.cs` y a `src/services/Addresses/Addresses.Infrastructure/Repositories/CatalogRepository.cs`
- [X] T073 [US8] Crear `LocalityExistsQuery` y `SettlementTypeExistsQuery` con sus manejadores en `src/services/Addresses/Addresses.Application/Catalogs/Exists/` (depende de T072)
- [X] T074 [US8] Crear `CreateAddressValidator` en `src/services/Addresses/Addresses.Application/AddressManagement/CreateAddress/CreateAddressValidator.cs` con las reglas de data-model.md para `Address.StreetId`, `Address.StreetAId`, `Address.StreetBId`, `Address.ZipCode`, `Address.InternalNumber`, `Address.ExternalNumber`, `Street.Name`, `Settlement.Name`, `Settlement.SettlementTypeId` y `Settlement.LocalityId`; la existencia se consulta con el Mediator (R9) (depende de T071, T073)
- [X] T075 [US8] Crear `IAddressRepository` en `src/services/Addresses/Addresses.Domain/Repositories/IAddressRepository.cs` con la búsqueda de colonias, calles y direcciones candidatas, y el alta
- [X] T076 [US8] Implementar `AddressRepository` en `src/services/Addresses/Addresses.Infrastructure/Repositories/AddressRepository.cs` según R5, R6 y R7: un solo método abre la transacción, inserta las colonias, las calles y la dirección, y confirma; si algo falla, revierte todo (depende de T075)
- [X] T077 [US8] Escribir las pruebas del manejador en `src/services/Addresses/Addresses.Test/Unit/CreateAddressCommandHandlerTests.cs`: orden principal, A y B, reutilización de lo creado en la petición y omisión de la búsqueda de idénticas cuando se crea una calle (depende de T071, T075)
- [X] T078 [US8] Crear `CreateAddressCommand` y su manejador en `src/services/Addresses/Addresses.Application/AddressManagement/CreateAddress/`, según el flujo del alta de data-model.md (depende de T077)
- [X] T079 [US8] Crear el endpoint `POST /api/v1/addresses` en `src/services/Addresses/Addresses.Api/Endpoints/CreateAddressEndpoint.cs`: 201 con `Location`, 200 si ya existía, y ejemplos en la documentación (depende de T074, T076, T078)

**Checkpoint**: las direcciones se guardan sin duplicar calles ni dejar datos a medias

---

## Phase 11: User Story 9 - Obtener una dirección (Priority: P1)

**Goal**: obtener una dirección con los identificadores de su jerarquía

**Independent Test**: consultar por identificador una dirección creada con los datos de prueba, sin usar HU8

### Tests for User Story 9

- [X] T080 [P] [US9] Escribir las pruebas en `src/services/Addresses/Addresses.Test/Integration/GetAddressByIdTests.cs`: CA16, dirección inexistente (404 localizado), identificador no numérico (400 localizado), calle A con valor y B nula, y 500 genérico con cada nivel faltante (calle, colonia, localidad, municipio, estado y país)

### Implementation for User Story 9

- [X] T081 [US9] Crear `AddressHierarchy` en `src/services/Addresses/Addresses.Domain/Repositories/AddressHierarchy.cs` y agregar `GetHierarchyAsync` a `src/services/Addresses/Addresses.Domain/Repositories/IAddressRepository.cs` y a `src/services/Addresses/Addresses.Infrastructure/Repositories/AddressRepository.cs`, con uniones externas (R8); crear ambos archivos del repositorio si no existen
- [X] T082 [US9] Crear `AddressDTO`, `GetAddressByIdQuery` y su manejador en `src/services/Addresses/Addresses.Application/AddressManagement/GetAddressById/`: `NotFoundException` si no existe e `InconsistentDataException` si falta un nivel (depende de T081)
- [X] T083 [US9] Crear el endpoint `GET /api/v1/addresses/{id}` en `src/services/Addresses/Addresses.Api/Endpoints/GetAddressByIdEndpoint.cs` (depende de T082)

**Checkpoint**: las nueve historias funcionan

---

## Phase 12: Polish & Cross-Cutting Concerns

**Purpose**: comprobar lo que abarca a todas las historias

- [X] T084 [P] Escribir la prueba del contrato en `src/services/Addresses/Addresses.Test/Integration/OpenApiContractTests.cs`: las 9 operaciones, parámetros, encabezados, respuestas y ejemplos de [contracts/addresses-api.openapi.yaml](contracts/addresses-api.openapi.yaml); corregir las diferencias en `src/services/Addresses/Addresses.Api/Endpoints/`
- [X] T085 [P] Escribir la prueba de idiomas en `src/services/Addresses/Addresses.Test/Integration/LocalizationTests.cs`: cada texto existe en es-MX y en-US, y los errores 400, 404, 500 y 503 salen en el idioma pedido
- [X] T086 [P] Escribir la prueba de guardar y consultar en `src/services/Addresses/Addresses.Test/Integration/AddressRoundTripTests.cs` (SC-005): guarda direcciones con y sin datos opcionales, sobre calles existentes y nuevas, las consulta por su identificador y compara todos los campos
- [X] T087 Ejecutar todas las pruebas de `src/services/Addresses/Addresses.Test/` y `src/infrastructure/Gateway.Test/`, y revisar que el código cumple las convenciones de `CLAUDE.md`
- [ ] T088 Validar las consultas, los rechazos del alta, el acceso y las fallas de `specs/001-addresses/quickstart.md` (secciones 4 a 6, salvo las altas válidas) a través del Gateway, y comprobar que el Collector recibe la telemetría del Api y del Gateway sin datos de direcciones (FR-028). La navegación de país a calle en menos de 2 minutos (SC-002) la hace una persona que no conozca el API. Detener SQL Server solo con aprobación del usuario
- [ ] T089 Con aprobación explícita del usuario, validar las altas válidas en la base `erp` según `specs/001-addresses/quickstart.md` (sección 5) y repetir la revisión de la telemetría (FR-028): agrega registros reales que el API no puede borrar
- [ ] T090 Medir el tiempo de respuesta de cada endpoint según [quickstart.md](quickstart.md) (sección 7, SC-006) y sustituir en `specs/001-addresses/quickstart.md` los resultados de referencia de la implementación anterior. Las 20 altas requieren la misma aprobación que T089
- [ ] T091 Actualizar `specs/README.md` con el estado de la spec 001, indicando lo que quede pendiente de aprobación (depende de T088, T089 y T090)

---

## Phase 13: User Story 9 - Nombres en la consulta de una dirección (Priority: P1)

**Goal**: que `GET /api/v1/addresses/{id}` incluya los nombres de la calle principal, las calles A y B, la colonia y el tipo de asentamiento (spec, sesión 2026-12-11)

**Independent Test**: consultar una dirección de prueba con calle A y sin calle B, y comparar los nombres recibidos con los registrados

### Tests for User Story 9 (nombres)

- [X] T092 [P] [US9] Agregar a `src/services/Addresses/Addresses.Test/Integration/GetAddressByIdTests.cs` las pruebas de los nombres (CA16; calle A con nombre y B nula; calles A y B distintas de la principal) y del nombre vacío, sin error, cuando no existe el tipo de asentamiento, la calle A o la calle B (FR-019, FR-021)
- [X] T093 [P] [US9] Comprobar los nombres después de guardar, en calles existentes y nuevas, en `src/services/Addresses/Addresses.Test/Integration/AddressRoundTripTests.cs` (SC-005)
- [X] T094 [P] [US9] Comprobar en `src/services/Addresses/Addresses.Test/Integration/OpenApiContractTests.cs` que el esquema y el ejemplo de la dirección incluyen los cinco nombres (FR-023)

### Implementation for User Story 9 (nombres)

- [X] T095 [US9] Agregar los nombres a `src/services/Addresses/Addresses.Domain/Repositories/AddressHierarchy.cs` y obtenerlos en `GetHierarchyAsync` de `src/services/Addresses/Addresses.Infrastructure/Repositories/AddressRepository.cs` (R8), según data-model.md: `Street.Name`, `Settlement.Name` y `SettlementType.Name` (depende de T092 a T094)
- [X] T096 [US9] Agregar los nombres a `AddressDTO` y a su manejador en `src/services/Addresses/Addresses.Application/AddressManagement/GetAddressById/`, sin revisar el tipo de asentamiento ni las calles A y B (FR-021) (depende de T095)
- [X] T097 [US9] Actualizar el ejemplo de `src/services/Addresses/Addresses.Api/Endpoints/GetAddressByIdEndpoint.cs`, la descripción en los `.resx` de `src/services/Addresses/Addresses.Application/Resources/` y la de `specs/001-addresses/contracts/addresses.bruno.json` (depende de T096)
- [X] T098 [US9] Ejecutar todas las pruebas y comprobar la consulta a través del Gateway con direcciones existentes de `erp`, solo con lecturas (depende de T097)

**Checkpoint**: la consulta de una dirección incluye los nombres

---

## Phase 14: Base de desarrollo para pruebas manuales

**Purpose**: sustituir el secret `ConnectionStrings:AddressesContainer` por `ConnectionStrings:AddressesTest` y agregar un compose de pruebas (R13). T100 y el compose de pruebas se retiraron en la Phase 15

- [X] T099 Renombrar el secret a `ConnectionStrings:AddressesTest`, con el valor de `ConnectionStrings:Addresses`, y generar en `New-EnvFile.ps1` las variables `ADDRESSES_CONNECTION_STRING` y `ADDRESSES_TEST_CONNECTION_STRING`, cambiando `127.0.0.1` por `host.docker.internal`
- [X] T100 Crear `docker-compose.test.yml` en la raíz, registrarlo en `docker-compose.dcproj` y agregar la regla a `CLAUDE.md`
- [X] T101 Comprobar que el compose normal y el de pruebas levantan el Api conectado a la base, solo con lecturas

---

## Phase 15: Pruebas contra una base externa

**Purpose**: que las pruebas automáticas usen la base `erp-test` de `ConnectionStrings:AddressesTest` en lugar de un contenedor de SQL Server (R15)

- [X] T102 Apuntar `ConnectionStrings:AddressesTest` a `erp-test`; quitar `docker-compose.test.yml` y su variable de `New-EnvFile.ps1`
- [X] T103 Cambiar `src/services/Addresses/Addresses.Test/Integration/SqlServerFixture.cs` para crear y borrar el esquema en `erp-test`, con las comprobaciones del nombre, la base de desarrollo y la intercalación; quitar Testcontainers.MsSql de `Addresses.Test.csproj` y `Directory.Packages.props`
- [X] T104 Actualizar `CLAUDE.md`, la spec, el plan, R13, R15 y el quickstart
- [X] T105 Ejecutar todas las pruebas contra `erp-test` (depende de que el responsable cree la base)

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: sin dependencias
- **Foundational (Phase 2)**: depende de Setup y bloquea todas las historias
- **Historias (Phases 3 a 11)**: dependen de Foundational
- **Polish (Phase 12)**: depende de todas las historias
- **Nombres en HU9 (Phase 13)**: amplía la Phase 11; no depende de las tareas pendientes de Polish

### User Story Dependencies

```text
Setup → Foundational → US1 (MVP) → US2, US3, US4, US6, US7, US5 → US8
                     ↘ US9
Todas → Polish
```

- **US1**: crea `ICatalogRepository` y la búsqueda reutilizable que usan las demás consultas
- **US2 a US7**: dependen solo de US1 y se prueban por separado
- **US8**: usa `ICatalogRepository` de US1 para comprobar la localidad y el tipo; no necesita los endpoints de otras historias, pero quien la llama obtiene el tipo de asentamiento en US5
- **US9**: independiente; sus datos salen del entorno de pruebas

### Within Each User Story

- Las pruebas se escriben primero y deben fallar
- Después, interfaz de Domain, repositorio, Application y endpoint

### Parallel Opportunities

- **Foundational**: las ocho entidades (T006 a T013), T027 y T028
- **US1**: T030, T037 y T039
- **Consultas**: las pruebas T044, T048, T052, T056, T060 y T064. La implementación de cada historia modifica los mismos archivos de repositorio, así que esas tareas van una tras otra
- **US8**: las pruebas T068, T069 y T070, y T071
- **Polish**: T084, T085 y T086
- **Nombres en HU9**: las pruebas T092, T093 y T094

---

## Parallel Example: User Story 8

```bash
# Las pruebas de HU8, en paralelo:
Task: "Pruebas de altas válidas en src/services/Addresses/Addresses.Test/Integration/CreateAddressTests.cs"
Task: "Pruebas de rechazos en src/services/Addresses/Addresses.Test/Integration/CreateAddressValidationTests.cs"
Task: "Pruebas de idéntica y atomicidad en src/services/Addresses/Addresses.Test/Integration/CreateAddressConsistencyTests.cs"
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Completar Setup y Foundational
2. Completar US1, incluidos el Gateway y Docker Compose
3. **Detenerse y validar** países a través del Gateway

### Incremental Delivery

1. US1: recorrido completo con una consulta (MVP)
2. US2, US3, US4, US6 y US7: navegación de país a calle
3. US5: catálogo de tipos de asentamiento
4. US8 y US9: guardar y consultar direcciones
5. Polish: validación final

---

## Notes

- Hacer commits solo cuando el usuario lo pida
- No usar la base `erp` en las pruebas automáticas
- No escribir secrets en el código, la configuración ni los registros
