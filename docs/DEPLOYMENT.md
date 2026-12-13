# Despliegue de APRStudio Email Sender

## Instalador de Windows

Cada push a `main` genera automáticamente el instalador:

`APRStudio-EmailSender-Setup.exe`

Se descarga desde la ejecución correspondiente de GitHub Actions, en **Artifacts → APRStudio-EmailSender-Setup**.

El asistente de instalación permite:
- Instalar en Archivos de programa.
- Crear acceso directo en el menú Inicio y, opcionalmente, en el escritorio.
- Instalar el Microsoft Edge WebView2 Runtime si no está presente.
- Iniciar la aplicación al finalizar.
- Desinstalarla posteriormente desde Configuración de Windows.

La aplicación se publica autocontenida: el cliente no necesita instalar .NET 10. El instalador comprueba WebView2 mediante las claves de registro documentadas por Microsoft. Si falta, ejecuta el bootstrapper oficial en modo silencioso. **La instalación inicial de WebView2 requiere conexión a Internet**; el propio instalador de APRStudio se genera con ese bootstrapper incluido.

## Publicación manual

El proyecto incluye el perfil `Windows-x64`:

```powershell
dotnet publish .\EnvioCorreoMasivo.csproj -c Release -p:PublishProfile=Windows-x64
```

La carpeta resultante es:

```
bin\Release\net10.0-windows\win-x64\publish\
```

Hay que distribuir la carpeta completa, no únicamente el ejecutable.

## Dependencia de WebView2

La aplicación utiliza Microsoft Edge WebView2 para mostrar la previsualización HTML. Windows 11 normalmente ya incluye Evergreen WebView2 Runtime, pero en otros equipos puede faltar. El instalador lo detecta y lo instala cuando es necesario. El runtime se mantiene actualizado de forma independiente por Microsoft.

## Servicio de licencias

Antes de distribuir una versión comercial, despliega el servicio descrito en [licensing/README.md](../licensing/README.md). La aplicación requiere una licencia activa en su primer arranque; el Worker y la base de datos D1 deben estar configurados previamente. El panel de administración estará disponible en `/admin` del Worker.

## Comprobaciones antes de entregar a un cliente

- Probar la instalación y desinstalación en un Windows limpio o máquina virtual.
- Comprobar el primer arranque y la previsualización HTML.
- Configurar y probar el SMTP real del cliente.
- Verificar el envío de prueba y los límites del proveedor SMTP.
