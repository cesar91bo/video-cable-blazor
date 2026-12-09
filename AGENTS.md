# Video Cable

El repositorio usa .NET 10, Blazor Web App con Interactive Server, EF Core 10 y SQL Server. La referencia de versiones son los `.csproj` y la solución es `VideoCable.slnx`.

## Antes de cambiar código

- Seguí el flujo desde la página Razor hasta el servicio, la entidad y su configuración de EF Core. Confirmá que las tablas, propiedades y métodos existen antes de usarlos.
- Reutilizá lógica y convenciones del módulo. Mantené la solución simple, evitá duplicar reglas o servicios y agregá dependencias solo si hay una necesidad concreta.
- Conservá las reglas de negocio y los contratos existentes. Pedí una definición al responsable cuando un cambio implique elegir o modificar una regla comercial o fiscal.
- Generá una migración solo cuando el cambio de modelo la requiera. Revisá su SQL, el tratamiento de datos existentes y los índices afectados.
- Usá una base separada y datos de prueba para desarrollo. El arranque de la aplicación aplica migraciones y escribe datos. Confirmá el destino antes de iniciarla. Los cambios en producción y la emisión real requieren autorización explícita.
- Mantené cadenas de conexión, contraseñas, PFX/P12, claves privadas y Token/Sign fuera de Git, del chat, de los ejemplos y de los logs. Usá datos ficticios en diagnósticos de cobranza y facturación.

## Verificación y entrega

- Compilá `VideoCable.slnx` y ejecutá las comprobaciones del módulo afectado según [Pruebas](docs/testing.md). Para flujos Razor, verificá también el recorrido desde la pantalla. Para datos, cubrí registros existentes y reintentos cuando correspondan.
- Informá qué archivos cambiaste y por qué, qué verificaste y qué quedó pendiente. Separá fallas preexistentes de las causadas por el cambio.

## Referencias del repositorio

- [Arquitectura](docs/architecture.md) y [guía de desarrollo](docs/development-guidelines.md).
- [Modelo de datos y migraciones](docs/database.md) y [reglas de negocio](docs/business-rules.md).
- [ARCA](docs/arca-integration.md), [prioridades](docs/roadmap.md) y [plan de skills](docs/codex-skills.md).
