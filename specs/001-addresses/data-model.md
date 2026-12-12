# Data Model: Addresses (API de Direcciones)

**Plan**: [plan.md](plan.md) | **Spec**: [spec.md](spec.md) | **Tablas**: [Anexo A de la spec](spec.md#anexo-a-estructura-de-las-tablas-existentes)

Las tablas ya existen en el esquema `addresses`: no se generan migraciones. Las entidades son clases `partial`, en singular y con propiedades de navegación `virtual`.

## Relaciones

```text
Country 1 ── * City 1 ── * Municipality 1 ── * Locality 1 ── * Settlement 1 ── * Street 1 ── * Address
                                                SettlementType 1 ── * Settlement
Address * ── 0..1 Street (StreetA)
Address * ── 0..1 Street (StreetB)
```

Solo `City → Country` tiene llave foránea en la base. Las demás se declaran en el modelo de EF Core, que las necesita para ordenar las inserciones.

## Entidades

### Country (tabla `Country`)

| Propiedad | Tipo | Obligatoria | Restricción |
| :--- | :--- | :--- | :--- |
| `Id` | `int` | Sí | Llave; no la genera la base |
| `Code` | `int` | Sí | — |
| `Iso2`, `Iso3` | `string?` | No | Máximo 5 |
| `Name` | `string` | Sí | — |
| `ZipCodeRegex`, `SatRegistrationRegex` | `string?` | No | — |
| `Region` | `string?` | No | Máximo 120 |
| `CoatOfArms`, `Flag` | `string?` | No | — |
| `Cities` | `ICollection<City>` | — | Navegación |

### City (tabla `City`; representa un **estado**)

| Propiedad | Tipo | Obligatoria | Restricción |
| :--- | :--- | :--- | :--- |
| `CountryId` | `int` | Sí | → `Country.Id` |
| `Id` | `long` | Sí | Llave solo en el modelo; no la genera la base |
| `Code` | `int` | Sí | — |
| `Iso` | `string?` | No | Máximo 10 |
| `Name` | `string` | Sí | — |
| `CoatOfArms` | `string?` | No | — |
| `Country`, `Municipalities` | `Country`, `ICollection<Municipality>` | — | Navegación |

La entidad conserva el nombre de la tabla; el contrato público usa `state` (`/api/v1/addresses/states`, `state_id`).

### Municipality (tabla `Municipality`)

| Propiedad | Tipo | Obligatoria | Restricción |
| :--- | :--- | :--- | :--- |
| `CityId` | `long` | Sí | → `City.Id` |
| `Id` | `long` | Sí | Llave, identidad |
| `Code` | `int` | Sí | — |
| `Iso` | `string?` | No | Máximo 10 |
| `Name` | `string` | Sí | — |
| `City`, `Localities` | `City`, `ICollection<Locality>` | — | Navegación |

### Locality (tabla `Locality`)

| Propiedad | Tipo | Obligatoria | Restricción |
| :--- | :--- | :--- | :--- |
| `MunicipalityId` | `long` | Sí | → `Municipality.Id` |
| `Id` | `long` | Sí | Llave, identidad |
| `Code` | `int` | Sí | — |
| `Name` | `string` | Sí | — |
| `IsUrban` | `bool` | Sí | — |
| `Latitude`, `Longitude` | `decimal?` | No | Precisión 16, escala 8 |
| `Municipality`, `Settlements` | `Municipality`, `ICollection<Settlement>` | — | Navegación |

### SettlementType (tabla `SettlementType`)

| Propiedad | Tipo | Obligatoria | Restricción |
| :--- | :--- | :--- | :--- |
| `Id` | `int` | Sí | Llave, identidad |
| `Name` | `string` | Sí | — |
| `Settlements` | `ICollection<Settlement>` | — | Navegación |

### Settlement (tabla `Settlement`)

| Propiedad | Tipo | Obligatoria | Restricción |
| :--- | :--- | :--- | :--- |
| `SettlementTypeId` | `int` | Sí | → `SettlementType.Id` |
| `LocalityId` | `long` | Sí | → `Locality.Id` |
| `Id` | `long` | Sí | Llave, identidad |
| `Code` | `int?` | No | Nulo en las colonias creadas por el alta |
| `Name` | `string` | Sí | — |
| `ZipCode` | `string?` | No | Máximo 20 |
| `SettlementType`, `Locality`, `Streets` | `SettlementType`, `Locality`, `ICollection<Street>` | — | Navegación |

**Identidad en el alta**: nombre, localidad y código postal para la calle principal; nombre y localidad para las calles A y B. La base no impone unicidad y ya hay repetidas: se usa la de `Id` menor.

### Street (tabla `Street`)

| Propiedad | Tipo | Obligatoria | Restricción |
| :--- | :--- | :--- | :--- |
| `SettlementId` | `long` | Sí | → `Settlement.Id` |
| `Id` | `long` | Sí | Llave, identidad |
| `Name` | `string` | Sí | — |
| `Settlement` | `Settlement` | — | Navegación |

**Identidad en el alta**: nombre y `SettlementId`. La impone la aplicación, no la base.

### Address (tabla `Addresses`)

| Propiedad | Tipo | Obligatoria | Restricción |
| :--- | :--- | :--- | :--- |
| `StreetId` | `long` | Sí | → `Street.Id` |
| `StreetAId`, `StreetBId` | `long?` | No | → `Street.Id` |
| `Id` | `long` | Sí | Llave, identidad |
| `ZipCode` | `string?` | No | Máximo 15 |
| `InternalNumber`, `ExternalNumber` | `string?` | No | Máximo 10 |
| `Indications` | `string?` | No | Sin límite |
| `Street`, `StreetA`, `StreetB` | `Street`, `Street?`, `Street?` | — | Navegación |

## Modelo de lectura

`AddressHierarchy` (Domain): resultado de la consulta con uniones externas (R8). Contiene la `Address`, los identificadores de cada nivel y estos nombres, todos opcionales:

| Propiedad | Campo de la respuesta | Origen | Nulo indica |
| :--- | :--- | :--- | :--- |
| `StreetName` | `street_name` | `Street.Name` de `Address.StreetId` | Datos inconsistentes |
| `StreetAName` | `street_a_name` | `Street.Name` de `Address.StreetAId` | Sin calle A, o calle A inexistente; no se revisa (FR-021) |
| `StreetBName` | `street_b_name` | `Street.Name` de `Address.StreetBId` | Sin calle B, o calle B inexistente; no se revisa (FR-021) |
| `SettlementName` | `settlement_name` | `Settlement.Name` de la calle principal | Datos inconsistentes |
| `SettlementTypeName` | `settlement_type_name` | `SettlementType.Name` de esa colonia | Que el tipo no existe; no se revisa (FR-021) |

Un identificador de nivel nulo también indica datos inconsistentes (FR-021).

## Interfaces de Domain

| Interfaz | Operaciones |
| :--- | :--- |
| `ICatalogRepository` | Buscar países, estados, municipios, localidades, colonias y calles por nombre y padre, paginados y con total; listar tipos de asentamiento; comprobar si existe una localidad o un tipo de asentamiento |
| `IAddressRepository` | Buscar la colonia por nombre, localidad y código postal, o solo por nombre y localidad; buscar la calle por nombre y colonia; buscar candidatas a dirección idéntica; obtener la jerarquía de una dirección; agregar una dirección |

## Validaciones

### Consultas de lista

| Dato | Regla | Requisito |
| :--- | :--- | :--- |
| `page` | Entero ≥ 1; por defecto 1 | FR-003 |
| `page_size` | Entero de 1 a 100; por defecto 10 | FR-003 |
| Identificador padre | Obligatorio, numérico y dentro del rango de su tipo (`int` para el país, `long` para los demás) | FR-007 |
| `name` | Opcional; sin espacios en los extremos; vacío equivale a no enviarlo | FR-006 |

### Alta

| Dato | Regla | Requisito |
| :--- | :--- | :--- |
| `street` | Obligatoria | FR-010 |
| `street_a`, `street_b` | Opcionales e independientes; completas si se envían | FR-010 |
| `name`, `settlement_name` de cada calle | Obligatorios; no pueden ser solo espacios | FR-010 |
| `settlement_type_id`, `locality_id` de cada calle | Obligatorios y existentes | FR-010, FR-011 |
| `zip_code` | Máximo 15 | FR-012 |
| `internal_number`, `external_number` | Máximo 10 | FR-012 |

Los textos se recortan antes de validar su longitud, y los opcionales vacíos se guardan como nulos.

## Flujo del alta

1. Validar toda la petición. Si hay errores, responder 400 con todos.
2. Resolver las calles en orden: principal, A y B. Para cada una, buscar primero en la base (identificador menor, FR-014) y después entre lo creado en esta petición; si no existe, crearla en memoria.
3. Si las calles enviadas ya existían, buscar una dirección idéntica. Si la hay, responder 200 con su identificador, sin guardar.
4. En un solo método y dentro de una transacción, insertar las colonias y calles nuevas y la dirección. Si algo falla, se revierte todo. Responder 201 con el identificador nuevo.

Si en el paso 2 se crea una colonia o calle, no puede haber una dirección idéntica y se pasa al paso 4.
