# Biosfera Hub

**Un centro de control local para entender y cuidar tu PC.** Biosfera Hub es un proyecto de código abierto creado por **PatoModzX / Empresa ModzX**. Su prioridad es que cada función explique qué va a cambiar, limite su alcance y permita volver atrás cuando sea posible.

> **Estado:** prototipo inicial `0.1.0`. No es todavía un optimizador integral ni una versión lista para producción. Las funciones de IA, limpieza de archivos, ajustes avanzados y modo de juego aún no están implementadas.

## Qué incluye esta versión

- Panel local con lecturas de CPU, memoria y espacio de la unidad del sistema.
- Diagnóstico local orientativo con explicaciones para CPU, memoria, almacenamiento, inicio y perfiles; no muestra una puntuación artificial ni aplica arreglos por su cuenta.
- Inventario de perfiles locales de Chrome, Edge y Firefox. Solo detecta y permite abrir carpetas; no borra ni altera perfiles.
- Revisión de elementos de inicio de la cuenta actual de Windows. El usuario confirma cada operación y Biosfera guarda la información necesaria para restaurar entradas del Registro o accesos directos de la carpeta Inicio.
- Acceso a la página de almacenamiento de Windows, donde el usuario revisa las opciones del sistema antes de eliminar archivos.
- Introducción vectorial nativa: tres esferas rebotan y se reúnen para formar la biosfera; después aparecen iconos orbitales y el nombre. Dura unos 4,4 segundos y se puede omitir.
- Bitácora local de acciones. Las funciones básicas no requieren cuenta, proveedor de IA ni conexión a una API.

La administración de inicio se limita a `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` y a la carpeta Inicio del usuario. No requiere elevar privilegios ni modifica servicios, tareas programadas, políticas de equipo o cuentas de otras personas. Biosfera no ofrece todavía una función de limpieza automática.

## Privacidad y seguridad

El diseño actual procesa localmente las métricas y el inventario. No se envían telemetría, perfiles de navegador ni claves a un servidor. La pantalla de IA es informativa: no hay ningún modelo local ni proveedor externo conectado en esta versión.

Antes de desactivar un elemento de inicio, la aplicación solicita confirmación. Las copias locales se guardan en `%LOCALAPPDATA%\BiosferaHub`; se conserva el tipo de dato del Registro y se comprueba que una restauración no sobrescriba una entrada o archivo creado posteriormente. La bitácora es auxiliar y un error al escribirla no debe revertir ni eliminar una copia de seguridad. Aun así, toda modificación del sistema conlleva riesgo: revisa el nombre y el alcance antes de confirmar y conserva copias de tus datos importantes.

## Requisitos y compatibilidad

La aplicación usa **.NET 10** y **Avalonia 12.2.1**. Este proyecto no declara compatibilidad con Windows XP ni con sistemas obsoletos. El soporte depende de la versión de .NET, Avalonia y de cada función del sistema operativo; consulta la [matriz oficial de plataformas de Avalonia](https://docs.avaloniaui.net/docs/supported-platforms) y la [política de soporte de .NET](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core).

La compilación del prototipo se comprobó en el entorno Linux de desarrollo. Eso **no equivale** a una prueba visual o funcional en una PC Windows. La automatización de GitHub Actions compilará en Windows y Linux; las publicaciones Windows x64/ARM64 se generarán en Actions cuando se ejecute el flujo. La gestión de inicio y el acceso a Configuración son específicos de Windows; fuera de Windows, el administrador de inicio informa que esa capacidad no está disponible.

## Compilar desde el código fuente

Instala el SDK de .NET 10 y ejecuta:

```sh
dotnet restore BiosferaHub.sln
dotnet build BiosferaHub.sln -c Release
dotnet run --project src/BiosferaHub/BiosferaHub.csproj
```

La CI pública también comprueba la compilación en Linux y Windows. Todavía no hay pruebas automatizadas de integración con el Registro de Windows ni una batería de rendimiento.

## Diseño y principios

Biosfera Hub busca una identidad propia inspirada en ecosistemas y herramientas de escritorio claras: verdes naturales, superficies cálidas, acentos moderados y animaciones breves. La referencia visual de Quantum Linux compartida durante el desarrollo se usa solo para extraer ideas generales de composición, controles rápidos y transiciones. Biosfera no reutiliza sus logotipos, marca, código ni recursos.

La intro nativa adapta la idea aportada por PatoModzX de pequeñas esferas que rebotan y se reúnen para formar una biosfera, con iconos orbitales antes de mostrar la marca. No copia la lámpara ni la identidad de Pixar. El archivo HTML recibido genera sonido mediante Web Audio y está programado para once segundos; para evitar audio irregular y una espera larga, esta versión usa una animación nativa silenciosa y ligera. La evaluación queda documentada en [`docs/trailer-review.md`](docs/trailer-review.md).

Principios de implementación:

1. **Privilegios mínimos:** operar solo en el ámbito del usuario cuando sea suficiente.
2. **Vista previa y consentimiento:** explicar el alcance y confirmar acciones que modifican el sistema.
3. **Reversibilidad:** guardar lo necesario para restaurar y evitar sobrescribir cambios posteriores.
4. **Honestidad:** distinguir una función disponible de una idea futura y no prometer mejoras de rendimiento sin mediciones reproducibles.
5. **Modularidad:** separar interfaz, monitorización, inventario y operaciones específicas de cada sistema.

## Hoja de ruta

La dirección prevista, sujeta a revisión y pruebas, es añadir diagnósticos entendibles, recomendaciones revisables, opciones de optimización por navegador sin pérdida de datos, perfiles reversibles y herramientas opcionales de asistencia local. Un modo de juego solo se considerará si puede explicarse y medirse en equipos reales. La integración con APIs de IA será opcional, posterior y con consentimiento explícito. Ninguno de esos puntos debe interpretarse como disponible hoy.

## Arquitectura

- `src/BiosferaHub/MainWindow.axaml`: interfaz y composición visual.
- `src/BiosferaHub/ViewModels`: estado de presentación y coordinación de comandos.
- `src/BiosferaHub/Services`: monitorización local, diagnóstico, inventario de navegadores, almacenamiento, bitácora y gestor de inicio.
- `src/BiosferaHub/Models`: datos presentados por la interfaz.

## Autoría, licencia y contribuciones

La implementación original de este repositorio se publica bajo MIT con aviso de copyright **© 2026 PatoModzX / Empresa ModzX**. La licencia permite usar, modificar y redistribuir el código de acuerdo con sus términos; no significa que los derechos de autor se transfieran a otras personas. Consulta [`LICENSE`](LICENSE).

Quienes contribuyan conservan los derechos sobre sus aportaciones y, al enviar cambios, las ofrecen bajo la licencia MIT del proyecto. Se reconocerá su autoría en el historial y en las notas de versión cuando corresponda. No se atribuyen de antemano a PatoModzX derechos sobre contribuciones futuras de terceros. Consulta [`CONTRIBUTING.md`](CONTRIBUTING.md).

Los paquetes y recursos de terceros mantienen sus propias licencias. Consulta [`docs/research-and-sources.md`](docs/research-and-sources.md) para las referencias de diseño, [`docs/design-inspiration.md`](docs/design-inspiration.md) para el análisis del video de Quantum Linux y [`docs/intro-video-prompt.md`](docs/intro-video-prompt.md) para el prompt creativo.
