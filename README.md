# TravelBuddy

Plataforma web de búsqueda y seguimiento de destinos turísticos.
Trabajo Práctico Final de la asignatura Desarrollo de Software,
Universidad Tecnológica Nacional, Facultad Regional Concepción del Uruguay, 2025.

## 1. Descripción

TravelBuddy permite a los usuarios buscar ciudades mediante la API externa GeoDB Cities,
guardarlas en una lista personal de seguimiento, calificarlas, registrar experiencias de
viaje y recibir notificaciones sobre cambios en los destinos y eventos próximos
(API de Ticketmaster). El administrador dispone de un panel de métricas de uso, de
monitoreo de la API externa y de auditoría de acciones críticas.

## 2. Tecnologías

| Capa | Tecnología |
|---|---|
| Backend | ASP.NET Core sobre .NET 9, ABP Framework 9.3.2 |
| Persistencia | Entity Framework Core, SQL Server |
| Frontend | Angular, tema LeptonX |
| Servicios externos | GeoDB Cities, Ticketmaster, Wikipedia (imágenes) |

## 3. Arquitectura

La solución sigue la arquitectura en capas propuesta por ABP, orientada a Domain-Driven
Design: Domain.Shared, Domain, Application.Contracts, Application, EntityFrameworkCore,
HttpApi, HttpApi.Host y DbMigrator. La lógica de negocio reside en el dominio y en los
servicios de aplicación; el acceso a datos se realiza mediante repositorios. El detalle se
encuentra en `docs/documento-tecnico.md`.

## 4. Instalación y ejecución

Requisitos previos: SDK de .NET 9, Node.js, SQL Server y un certificado de
desarrollo HTTPS (`dotnet dev-certs https --trust`).

1. Configurar la cadena de conexión en los archivos `appsettings.json` de
   `src/TravelBuddy.HttpApi.Host` y `src/TravelBuddy.DbMigrator`.
2. Ejecutar el DbMigrator, paso obligatorio que crea la base de datos, aplica las
   migraciones y carga los datos iniciales:
   `cd src/TravelBuddy.DbMigrator && dotnet run`
3. Iniciar la API: `cd src/TravelBuddy.HttpApi.Host && dotnet run`
   (https://localhost:44388).
4. Iniciar el frontend: `cd angular && npm install && npm start`
   (http://localhost:4200).

Usuario administrador inicial: `admin` / `1q2w3E*`.

Cuando una actualización del repositorio incluya migraciones nuevas, debe volver a
ejecutarse el DbMigrator. El script `docs/sql/TravelBuddy_schema.sql` contiene el esquema
completo, pero no los datos iniciales.

## 5. Configuración de servicios externos

Las claves de GeoDB y Ticketmaster no se incluyen en el repositorio. Para desarrollo,
configurá tus claves localmente con User Secrets, desde la raíz del repositorio:

```bash
dotnet user-secrets set "GeoDb:ApiKey" "TU_CLAVE_GEODB" --project src/TravelBuddy.HttpApi.Host/TravelBuddy.HttpApi.Host.csproj
dotnet user-secrets set "Ticketmaster:ApiKey" "TU_CLAVE_TICKETMASTER" --project src/TravelBuddy.HttpApi.Host/TravelBuddy.HttpApi.Host.csproj
```

Reemplazá los valores de ejemplo por tus claves. No las agregues a archivos versionados
ni compartas la salida de `dotnet user-secrets list`. En producción, configurá
`GeoDb__ApiKey` y `Ticketmaster__ApiKey` como variables de entorno o mediante el gestor
de secretos de la plataforma. El plan de GeoDB admite una consulta por segundo; ante el
código 429 la aplicación informa al usuario. El envío de correos utiliza un servidor
SMTP de pruebas (Mailtrap).

## 6. Roles

El sistema define el rol Administrador (`admin`) y el rol Usuario (`Usuario`), asignado por
defecto a las cuentas nuevas. Las funciones administrativas están protegidas por el
permiso `TravelBuddy.Admin` en el backend y por guards de ruta en el frontend.

## 7. Decisiones de diseño

El documento de requerimientos y las condiciones de aprobación presentan algunas
contradicciones. Se adoptaron las condiciones de aprobación como criterio prevaleciente,
conservando del documento original todo lo que no se oponía a ellas:

- El registro de usuarios está habilitado mediante el setting
  `Abp.Account.IsSelfRegistrationEnabled`; el administrador también puede crear usuarios.
- El usuario puede modificar nombre, apellido, correo, foto y preferencias. El nombre de
  usuario no es modificable.
- Las calificaciones y las experiencias son públicas por destino. Cada usuario registra una
  sola calificación por destino y solo el autor puede editarla o eliminarla.
- El filtro por región utiliza el código de región de GeoDB mediante un selector
  dependiente del país.
- Las imágenes de los destinos se obtienen de Wikipedia solo si el identificador de Wikidata
  coincide con el de GeoDB; en caso contrario se muestra una imagen genérica.
- La foto de perfil se almacena en el sistema (BlobStoring), en formato JPEG, PNG o WebP,
  con un máximo de 2 MiB.
- Al eliminar una cuenta se conservan los registros asociados (favoritos y calificaciones).

## 8. Pruebas

```
dotnet test test/TravelBuddy.Domain.Tests
dotnet test test/TravelBuddy.Application.Tests
```

Algunas pruebas de integración dependen de GeoDB o de una instancia local de SQL Server y
pueden fallar si ese entorno no está configurado.

## 9. Limitaciones

- La exportación de métricas se realiza únicamente en formato CSV.
- Algunos archivos del proxy de Angular fueron modificados manualmente; al regenerarlo debe
  revisarse la diferencia antes de aceptarla.

## 10. Documentación

- [Documento técnico](documento-tecnico.md)
- [Manual de usuario](manual-usuario.md)
- [UML de clases](uml/clases.md)
- [UML de arquitectura](uml/arquitectura.md)
- [Script SQL](sql/TravelBuddy_schema.sql)

## 11. Autores

- Aldecoa, Ludmila.
- Bertoldi, Juliana.
- Rey, Florencia.
- Scheffer, Catalina.