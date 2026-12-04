# Contribuir a Biosfera Hub

Gracias por considerar una contribución. El proyecto está en una etapa temprana; antes de implementar una función grande, abre un issue para acordar alcance, riesgos y comportamiento esperado.

## Guía

- Explica el problema que resuelve y cómo reproducirlo.
- Mantén los cambios pequeños y modulares; separa interfaz y operaciones del sistema.
- Para cambios que alteren Windows, documenta alcance, consentimiento, respaldo, restauración y posibles fallos. No añadas cambios de sistema silenciosos, elevación de privilegios innecesaria ni borrados automáticos.
- No agregues telemetría, claves o proveedores externos sin una decisión explícita de privacidad.
- No incluyas código, marcas, imágenes, música ni otros recursos de terceros sin permiso y licencia compatible. Añade avisos y atribución cuando corresponda.
- Ejecuta `dotnet build BiosferaHub.sln -c Release` antes de abrir un pull request. Incluye pruebas cuando el cambio lo permita y declara qué no pudiste verificar.

## Derechos y licencia de las contribuciones

La persona contribuyente conserva el copyright de su propio trabajo. Al enviar un pull request, acepta que la contribución se distribuya como parte de Biosfera Hub bajo la licencia MIT del repositorio y autoriza su inclusión y redistribución conforme a esa licencia. El historial de Git y las notas de versión servirán para atribuir contribuciones; no se presume que PatoModzX o Empresa ModzX sean titulares de aportaciones ajenas.

Al proponer un cambio, confirma que tienes derecho a compartirlo y que no infringe derechos de terceros. No se requiere ceder la titularidad del copyright.
