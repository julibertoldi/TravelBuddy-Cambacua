# Documento técnico — TravelBuddy

## 1. Introducción

TravelBuddy es una aplicación web para buscar ciudades mediante GeoDB Cities, guardarlas en
una lista de seguimiento, calificarlas, registrar experiencias y recibir notificaciones.
Se desarrolló sobre ABP Framework 9.3.2 (.NET 9) con Entity Framework Core, SQL Server y
un frontend Angular.

## 2. Arquitectura

Se adoptó la arquitectura en capas de ABP, orientada a Domain-Driven Design.
El diagrama figura en `docs/uml/arquitectura.md`.

| Capa | Responsabilidad |
| --- | --- |
| Domain.Shared | Enumeraciones, constantes y extensiones de entidades compartidas |
| Domain | Entidades, reglas de negocio y datos iniciales (seed) |
| Application.Contracts | DTOs e interfaces de los servicios de aplicación |
| Application | Casos de uso, integración con servicios externos |
| EntityFrameworkCore | Contexto, mapeos, migraciones y repositorios |
| HttpApi / HttpApi.Host | Exposición HTTP, autenticación (OpenIddict) y configuración |
| DbMigrator | Migraciones y carga de datos iniciales |

Herramientas de ABP utilizadas: aplicación modular, repositorios genéricos, Unit of Work,
servicios de aplicación con API generada, sistema de permisos, módulos de Identity,
Account, Audit Logging, BlobStoring, Background Jobs y Setting Management.

## 3. Diseño del dominio

El modelo se describe en `docs/uml/clases.md`.

- **Calificacion** y **Experiencia** encapsulan sus invariantes: propiedades con setter
  privado y métodos `Set*` que validan (estrellas de 1 a 5, textos obligatorios con
  longitud máxima, valoración definida).
- **Favorite** usa una clave compuesta (usuario, destino).
- **Destination** actúa como catálogo compartido; los datos importados se almacenan para no
  depender solo de la API externa e incluyen la fecha de última actualización.
- **Notification** registra los avisos por usuario con estado de lectura.
- Los usuarios provienen del módulo Identity y las entidades los referencian por
  identificador.

Las entidades `Calificacion` y `Experiencia` protegen sus
invariantes, mientras que `Destination` y `Notification` exponen propiedades mutables y
delegan el control en los servicios de aplicación.

## 4. Servicios de aplicación

| Servicio | Función |
| --- | --- |
| DestinationAppService | Búsqueda en GeoDB, detalle, regiones, importación, registro de métricas |
| FavoriteAppService | Alta, baja y consulta de la lista personal |
| CalificacionAppService | Calificaciones con promedio por destino; una por usuario y destino |
| ExperienciaAppService | Experiencias con filtros por categoría y palabras clave |
| NotificationAppService | Avisos, lectura y preferencias |
| UserProfileAppService | Perfil, foto, cambio y baja de cuenta, perfil público |
| StatisticsAppService / AdminAppService | Métricas, bitácora de API, auditoría |

Servicios de infraestructura: `GeoDbCitySearchService` (con caché de regiones y manejo de
límite de consultas), `WikipediaCityImageProvider` (validación por Wikidata) y el
procesamiento periódico de notificaciones mediante un worker en segundo plano.

## 5. Seguridad

- **Autenticación:** usuario y contraseña con ABP Identity y OpenIddict. Las contraseñas se
  almacenan con hash.
- **Autorización:** control por roles y permisos (`TravelBuddy.Admin`,
  `TravelBuddy.Admin.Metrics`); los servicios administrativos llevan `[Authorize]` y el
  frontend usa guards de ruta como apoyo visual.
- **Validación de entrada:** atributos de validación en los DTO e invariantes en el
  dominio. Entity Framework parametriza las consultas, por lo que no se emplea SQL manual.
- **XSS:** Angular escapa el contenido por defecto; se verificó con entradas de prueba.
- **CSRF:** el frontend envía el token en el encabezado `Authorization`; las páginas MVC
  del servidor de autenticación usan antiforgery de ABP.
- **Archivos subidos:** foto de perfil con validación de extensión, tipo, firma del archivo
  y tamaño máximo de 2 MiB; nombre de blob aleatorio.
- **Registro de intentos fallidos de inicio de sesión:** mediante los registros de
  seguridad de Identity, visibles en el panel de administración.

## 6. Auditoría y monitoreo

- **Auditoría:** historial de entidades para `Favorite` y `Calificacion`, acciones de
  usuarios y roles mediante los registros de ABP, e inicios de sesión fallidos. El panel de
  administración las consolida en un listado de acciones críticas.
- **Monitoreo:** cada búsqueda se registra en `SearchLogs` y cada llamada externa en
  `ApiCallLog` (endpoint, estado, tiempo y error). El panel muestra totales, destinos más
  consultados, tiempo promedio y errores, con exportación a CSV.

## 7. Pruebas

| Proyecto | Alcance |
| --- | --- |
| TravelBuddy.Domain.Tests | Invariantes de las entidades y extensiones de usuario |
| TravelBuddy.Application.Tests | Servicios de aplicación (usuarios, destinos, favoritos, calificaciones, experiencias, notificaciones, estadísticas) con servicios externos simulados |

Limitación: algunas pruebas de integración requieren GeoDB real o SQL Server local y pueden
fallar sin esa configuración.

## 8. Cumplimiento de consigna y Resolucion

### Backend

| Ítem | Cumplimiento |
| --- | --- |
| 1.1–1.6 Usuarios, perfil, contraseña, baja, perfil público | UserProfileAppService, TravelBuddyAccountAppService |
| 3.1–3.3, 3.5 Búsqueda, filtros, detalle y guardado | DestinationAppService, GeoDbCitySearchService |
| 4.1–4.6 Experiencias | ExperienciaAppService |
| 5.1–5.5 Calificaciones | CalificacionAppService |
| 6.1–6.3 Favoritos | FavoriteAppService |
| 7.2, 7.4 Notificaciones, leída | NotificationAppService |
| 8.1 Métricas de la API externa | StatisticsAppService |

### Frontend

| Ítem | Cumplimiento |
| --- | --- |
| 1.1–1.6 Usuarios | user-profile.component, public-user-profile.component |
| 3.1–3.5 Destinos | cities.component |
| 5.1–5.5 Calificaciones | reviews.component |

### Decisiones y cambios

| Tema | Requerimientos originales | Condiciones de aprobación | Decisión |
| --- | --- | --- | --- |
| Registro | Solo el administrador crea usuarios | Registrar un nuevo usuario | Registro habilitado; el administrador también crea usuarios |
| Perfil | Sin edición de correo | Editar correo | Correo editable; nombre de usuario inmodificable |
| Baja de cuenta | Solo el administrador elimina | Eliminar la propia cuenta | Ambas, con contraseña de confirmación |
| Calificaciones | Privadas | Promedio y comentarios por destino | Públicas, una por usuario y destino |
| Experiencias | No contempladas | Crear, listar las de otros, filtrar y buscar | Entidad separada y pública |
| Región | Opcional | Filtrar por región | Selector por código de región |

## 9. Limitaciones

- Exportación de métricas solo en CSV.
- Al eliminar una cuenta se conservan sus favoritos y calificaciones.