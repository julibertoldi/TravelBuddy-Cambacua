# Diagrama de arquitectura

```mermaid
flowchart TB
    subgraph Cliente
        NG[Angular + LeptonX]
    end

    subgraph Servidor["Backend ABP (.NET 9)"]
        HOST[HttpApi.Host<br/>Auth Server OpenIddict]
        API[HttpApi<br/>Controllers]
        APP[Application<br/>AppServices]
        CON[Application.Contracts<br/>DTOs e interfaces]
        DOM[Domain<br/>Entidades, reglas, seed]
        SHA[Domain.Shared<br/>Enums, constantes]
        EF[EntityFrameworkCore<br/>DbContext, migraciones]
        MIG[DbMigrator]
    end

    DB[(SQL Server)]

    subgraph Externos
        GEO[GeoDB Cities]
        TM[Ticketmaster]
        WIKI[Wikipedia / Wikidata]
        SMTP[SMTP Mailtrap]
    end

    NG -->|HTTPS + token| HOST
    HOST --> API
    API --> APP
    APP --> CON
    APP --> DOM
    DOM --> SHA
    APP --> EF
    EF --> DB
    MIG --> EF
    APP --> GEO
    APP --> TM
    APP --> WIKI
    APP --> SMTP
```

## Dependencias entre capas

- **Domain.Shared:** sin dependencias; lo usan todas las capas.
- **Domain:** entidades y reglas de negocio; depende solo de Domain.Shared.
- **Application.Contracts:** DTOs e interfaces de los servicios.
- **Application:** casos de uso; usa el dominio, los repositorios y los servicios externos.
- **EntityFrameworkCore:** implementa los repositorios sobre SQL Server.
- **HttpApi / HttpApi.Host:** exponen los servicios por HTTP y autentican.
- **DbMigrator:** aplica migraciones y carga los datos iniciales.