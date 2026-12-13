# APR Studio Email Sender

Aplicación de escritorio Windows para que cada empresa gestione sus propias campañas de email marketing utilizando su lista de contactos y sus diseños HTML.

## Objetivo del producto

Una asesoría, una chatarrería o cualquier pequeña empresa instala su propia copia de APR Studio Email Sender y puede:

1. Preparar su campaña con una plantilla HTML propia, diseñada por la empresa o por su proveedor de marketing.
2. Cargar un Excel con los contactos de la campaña.
3. Revisar el contenido y los destinatarios antes del envío.
4. Enviar un mensaje individualizado a cada contacto desde su propia cuenta SMTP.
5. Consultar el resultado y el historial de sus campañas.

APR Studio proporciona el programa. Cada empresa conserva el control de sus plantillas, contactos, cuenta de correo y campañas. Las instalaciones y sus datos son independientes.

## Principios de producto

- Instalación independiente por cliente.
- Identidad visual APR Studio, sin imponer una identidad visual a los correos enviados.
- Cada empresa utiliza sus propias plantillas HTML.
- Configuración SMTP, contactos, plantillas e historial separados por instalación/usuario.
- Flujo sencillo: cargar HTML, importar Excel, revisar, probar y enviar.
- Envío individual y campañas por lotes sobre el mismo motor.
- Personalización opcional mediante campos como `{{nombre}}`.

## Estado de desarrollo

### Primera estabilización
- [x] Migración del proyecto a .NET 10 para Windows.
- [x] Sustitución de EPPlus por ClosedXML.
- [x] Sustitución de System.Net.Mail.SmtpClient por MailKit.
- [x] Corrección del orden de parámetros SMTP en los dos flujos.
- [x] Envío asíncrono y copia opcional.
- [x] Ignorar artefactos de compilación y configuración local.
- [x] Guardar la contraseña SMTP protegida con DPAPI por usuario de Windows.
- [x] Interfaz inicial unificada para correo individual y campaña Excel.
- [x] Importar una plantilla HTML propia desde un archivo .html o .htm.
- [x] Sustituir opcionalmente `{{nombre}}` con el nombre de cada contacto.
- [x] Validar destinatario individual y copia; filtrar duplicados y correos no válidos del Excel.
- [x] Añadir cancelación de campañas y mostrar errores SMTP.

### Siguientes etapas
- [x] Previsualización visual de la plantilla HTML con WebView2.
- [x] Actualización de la vista previa mientras se edita el HTML.
- [x] Alternar entre tamaño de escritorio y móvil.
- [ ] Permitir imágenes y recursos de la plantilla (URLs públicas o recursos incrustados) y comprobar que se visualizan correctamente.
- [ ] Mostrar una vista previa de los contactos importados y las filas excluidas antes de confirmar.
- [ ] Permitir asociar columnas adicionales del Excel a variables de la plantilla.
- [ ] Guardar plantillas favoritas para reutilizarlas en campañas futuras.
- [ ] Persistir campañas e historial de cada destinatario en SQLite.
- [ ] Definir límites de envío configurables según el proveedor SMTP.
- [ ] Separar interfaz, aplicación e infraestructura en proyectos.
- [ ] Preparar instalador independiente por cliente, licencia, firma y documentación.

## Formato inicial del Excel

La primera hoja debe contener encabezados en la primera fila:
- Columna A: email
- Columna B: nombre

Las filas sin correo, direcciones no válidas y duplicados se omiten en esta primera implementación. La siguiente iteración mostrará estos registros al usuario antes de iniciar la campaña.

## Plantillas HTML

La empresa puede seleccionar un archivo HTML propio. El contenido se envía como cuerpo HTML del correo; no se fuerza ninguna plantilla ni diseño de APR Studio sobre el mensaje. La variable opcional `{{nombre}}` se reemplaza con el nombre de la fila correspondiente del Excel.

En esta primera versión, las imágenes y otros recursos de la plantilla deberían utilizar URLs accesibles públicamente o estar incrustados en el propio HTML. La gestión automática de carpetas de recursos se abordará en una iteración posterior.

## Seguridad y entregabilidad

No introducir credenciales reales en el repositorio. Las credenciales SMTP se protegen mediante DPAPI en el perfil del usuario de Windows. La aceptación SMTP de un mensaje no garantiza su entrega final en la bandeja de entrada. Las campañas deben enviarse únicamente a contactos que hayan autorizado recibir comunicaciones y respetando la normativa aplicable.
