# APR Studio Email Sender

Aplicación de escritorio Windows para enviar correos individuales y campañas personalizadas desde Excel.

## Principios de producto

- Instalación independiente por cliente.
- Identidad visual APR Studio.
- Configuración SMTP y datos locales por instalación.
- Flujo sencillo: preparar destinatarios, redactar, revisar y enviar.
- Envíos individuales y campañas masivas sobre el mismo motor.

## Estado de desarrollo

### Primera estabilización
- [x] Migración del proyecto a .NET 10 para Windows.
- [x] Sustitución de EPPlus por ClosedXML.
- [x] Sustitución de System.Net.Mail.SmtpClient por MailKit.
- [x] Corrección del orden de parámetros SMTP en los dos flujos.
- [x] Envío asíncrono y copia opcional.
- [x] Ignorar artefactos de compilación y configuración local.

### Siguientes etapas

La interfaz inicial ya se ha simplificado a tres áreas: Redactar, Configuración y Actividad. El modo de envío se elige dentro de Redactar.
- [ ] Separar interfaz, aplicación e infraestructura en proyectos.
- [x] Guardar la contraseña SMTP protegida con DPAPI por usuario de Windows.
- [x] Incorporar modo de envío individual y campaña Excel en una experiencia unificada.
- [x] Validar destinatario individual y copia antes del envío; filtrar duplicados y correos no válidos del Excel.
- [ ] Añadir previsualización visual del HTML y mostrar filas excluidas antes de confirmar.
- [ ] Persistir campañas e historial en SQLite.
- [x] Añadir cancelación de campañas y mostrar errores SMTP.
- [ ] Definir límites de envío configurables según el proveedor SMTP.
- [ ] Preparar instalador, licencia por cliente, firma y documentación.

## Formato inicial del Excel

La primera hoja debe contener encabezados en la primera fila:
- Columna A: email
- Columna B: nombre

Las filas sin correo, direcciones no válidas y duplicados se omiten en esta primera implementación. La siguiente iteración mostrará estos registros al usuario antes de iniciar la campaña.

## Seguridad

No introducir credenciales reales en el repositorio. Las credenciales SMTP se protegen mediante DPAPI en el perfil del usuario de Windows. La aceptación SMTP de un mensaje no garantiza su entrega final en la bandeja de entrada. La aceptación SMTP de un mensaje no garantiza su entrega final en la bandeja de entrada.
