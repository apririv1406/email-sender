# Despliegue de APRStudio Email Sender

## Publicación para Windows x64

El proyecto incluye el perfil `Windows-x64`, que genera una publicación autocontenida. El equipo del cliente no necesita tener instalado .NET 10 Desktop Runtime ni el SDK.

Desde la carpeta del proyecto, ejecutar:

```powershell
dotnet publish .\EnvioCorreoMasivo.csproj -c Release -p:PublishProfile=Windows-x64
```

La carpeta resultante es:

```
bin\Release\net10.0-windows\win-x64\publish\
```

Hay que distribuir **la carpeta completa**, no únicamente `APRStudio.EmailSender.exe`.

## Dependencia de WebView2

La aplicación utiliza Microsoft Edge WebView2 para mostrar la previsualización HTML. El runtime de WebView2 es independiente del runtime de .NET y debe estar instalado en el equipo de destino.

Antes de entregar la aplicación, comprobar que el equipo tiene instalado el **Microsoft Edge WebView2 Runtime (Evergreen)**. Si no está instalado, incluir en el paquete de instalación el instalador oficial Evergreen o su bootstrapper.

## Paquete automático de CI

Cada push a `main` ejecuta la compilación y genera el artefacto `EmailSender-win-x64` en GitHub Actions. Se puede descargar desde la ejecución correspondiente, en la sección **Artifacts**.

El artefacto contiene la publicación autocontenida de la aplicación. No incluye el instalador de WebView2.

## Antes de entregar a un cliente

- Probar el arranque en un Windows limpio o máquina virtual.
- Comprobar la presencia/instalación de WebView2 Runtime.
- Configurar y probar el SMTP real del cliente.
- Distribuir la carpeta completa de publicación o integrarla en un instalador (por ejemplo, Inno Setup).
