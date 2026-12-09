# Guía de desarrollo

## Trabajar desde el flujo real

1. Abrí la ruta y el componente afectado, sus llamadas, las entidades y la configuración EF. Buscá una operación vecina antes de incorporar un servicio, helper o consulta nuevos.
2. Definí el comportamiento esperado con ejemplos, incluidos datos previos y estados inválidos. Identificá las reglas comerciales o fiscales que necesitan una decisión del responsable.
3. Conservá la separación entre estado de pantalla, operación y persistencia. Usá servicios existentes para mutaciones de múltiples entidades y mantené juntas las escrituras que forman una operación. Tratá concurrencia, reintentos y doble clic cuando puedan alterar el resultado.
4. Preferí nombres y estilo del módulo. El proyecto usa nombres de negocio en español y C# con tipos anulables. Mantené mensajes orientados a la acción. Para decisiones de estilo sin precedente, consultá las [convenciones de C# de Microsoft](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/inside-a-program/coding-conventions).
5. Mantené consultas de lectura acotadas y ejecutables en SQL Server. Considerá `AsNoTracking` y proyección cuando no haga falta editar entidades. Justificá nuevos índices con la consulta real. [Modelo y migraciones](database.md).

## Diagnóstico, refactorización y revisión

- Reproducí con datos ficticios y anotá entrada, estado, resultado y error observado. Determiná si la falla nace en UI, persistencia, regla o integración antes de corregirla.
- Capturá un caso de regresión cuando la cobertura no lo contenga. Para refactorizar, preservá contratos, estados, datos históricos y límites transaccionales. Si un cambio de comportamiento es intencional, reflejalo en la prueba y en las reglas correspondientes.
- Revisá el diff por cambios no relacionados, llamadas asíncronas superpuestas, consultas que materialicen de más, fugas de datos, validación y errores recuperables. Revisá la autorización del lado servidor cuando la tarea toque caja, configuración o emisión.
- Guardá configuración sensible por ambiente. En los diagnósticos usá identificadores ficticios y mensajes depurados. Protegé certificados y claves según [ARCA](arca-integration.md).
- Antes de entregar, registrá el resultado de compilación y las pruebas dirigidas, el entorno usado y los problemas preexistentes. [Pruebas](testing.md).
