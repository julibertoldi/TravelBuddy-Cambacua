# Diagrama de clases

Entidades del dominio de TravelBuddy. `IdentityUser` pertenece al módulo Identity de ABP
y se referencia por identificador (`UsuarioId`, `UserId`), sin navegación directa.

```mermaid
classDiagram
    direction LR

    class Destination {
        +Guid Id
        +string Name
        +string Description
        +string Region
        +string Country
        +decimal Price
        +string ImageUrl
        +bool IsAvailable
        +int? GeoDbCityId
        +int Population
        +double Latitude
        +double Longitude
        +DateTime LastUpdated
        +int ViewCount
    }

    class Favorite {
        +Guid UsuarioId
        +Guid DestinoId
        +GetKeys() object[]
    }

    class Calificacion {
        +Guid Id
        +Guid DestinoId
        +Guid UsuarioId
        +int Estrellas
        +string Titulo
        +string Comentario
        +string PalabrasClave
        +SetEstrellas(int)
        +SetTitulo(string)
        +SetComentario(string)
        +SetPalabrasClave(string)
    }

    class Experiencia {
        +Guid Id
        +Guid DestinoId
        +Guid UsuarioId
        +string Titulo
        +string Contenido
        +ExperienciaValoracion Valoracion
        +string PalabrasClave
        +SetTitulo(string)
        +SetContenido(string)
        +SetValoracion(ExperienciaValoracion)
        +SetPalabrasClave(string)
    }

    class Notification {
        +Guid Id
        +Guid UserId
        +string Title
        +string Message
        +bool IsRead
        +MarkAsRead()
    }

    class ExperienciaValoracion {
        <<enumeration>>
        Mala
        Regular
        Buena
        MuyBuena
        Excelente
    }

    class IdentityUser {
        <<ABP Identity>>
        +Guid Id
        +string UserName
        +string Email
    }

    IdentityUser "1" --> "*" Favorite : UsuarioId
    IdentityUser "1" --> "*" Calificacion : UsuarioId
    IdentityUser "1" --> "*" Experiencia : UsuarioId
    IdentityUser "1" --> "*" Notification : UserId
    Destination "1" --> "*" Favorite : DestinoId
    Destination "1" --> "*" Calificacion : DestinoId
    Destination "1" --> "*" Experiencia : DestinoId
    Experiencia --> ExperienciaValoracion
```

## Invariantes en el dominio

| Entidad | Regla |
|---|---|
| Calificacion | Estrellas entre 1 y 5; título obligatorio (máx. 200); comentario obligatorio (máx. 2000); palabras clave máx. 200 |
| Experiencia | Título obligatorio (máx. 200); contenido obligatorio (máx. 2000); valoración definida en el enum; palabras clave máx. 200 |
| Favorite | Clave compuesta (UsuarioId, DestinoId) |
| Notification | Se crea como no leída; `MarkAsRead` la marca como leída |