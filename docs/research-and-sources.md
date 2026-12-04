# Investigación y fuentes

Biosfera Hub se diseñó como implementación propia. Los proyectos siguientes se revisaron como referencias públicas de modularidad, selección de acciones, reversibilidad, explicaciones y alcance de utilidades; no se incorporó código de esos repositorios en el prototipo.

- Microsoft PowerToys: https://github.com/microsoft/PowerToys
- Chris Titus Tech WinUtil: https://github.com/ChrisTitusTech/winutil
- Optimizer: https://github.com/hellzerg/optimizer
- Sophia Script for Windows: https://github.com/farag2/Sophia-Script-for-Windows
- Win11Debloat: https://github.com/Raphire/Win11Debloat

Antes de adaptar código, recursos o fragmentos de cualquiera de estos proyectos, hay que revisar la licencia y los avisos del archivo concreto. Una licencia de repositorio no cubre automáticamente dependencias, marcas, contenido multimedia ni recursos externos.

## Fuentes de plataforma y soporte

- Avalonia, plataformas y versiones: https://docs.avaloniaui.net/docs/supported-platforms
- Microsoft .NET, política de soporte: https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core
- Paquete NuGet Avalonia 12.2.1: https://www.nuget.org/packages/Avalonia/12.2.1
- Repositorio y releases de Avalonia: https://github.com/AvaloniaUI/Avalonia/releases

La app usa Avalonia 12.2.1 y .NET 10 (`net10.0`). El SDK de desarrollo empleado al crear el prototipo fue .NET 10.0.404. El hecho de que .NET y Avalonia publiquen matrices de soporte no sustituye a probar Biosfera Hub en cada versión concreta de Windows, distribución de Linux, arquitectura y hardware.

## Criterio de implementación

La inspiración se tradujo en una aplicación centrada en inventario local, explicaciones, consentimiento y cambios reversibles. La interfaz no reclama ser un sustituto de Windows ni un sistema operativo. Las promesas de mejora de rendimiento se mantendrán fuera de la documentación hasta contar con mediciones reproducibles.
