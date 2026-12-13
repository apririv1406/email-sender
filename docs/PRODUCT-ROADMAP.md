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
- [ ] Separar interfaz, aplicación e infraestructura en proyectos.
- [ ] Eliminar el almacenamiento de contraseñas en texto plano y migrar a DPAPI/Credential Manager.
- [ ] Incorporar modo de envío individual y campaña masiva en una experiencia unificada.
- [ ] Añadir previsualización, validación visible y detección de duplicados antes del envío.
- [ ] Persistir campañas e historial en SQLite.
- [ ] Añadir cancelación, límites configurables y errores SMTP detallados.
- [ ] Preparar instalador, licencia por cliente, firma y documentación.

## Formato inicial del Excel

La primera hoja debe contener encabezados en la primera fila:
- Columna A: email
- Columna B: nombre

Las filas sin correo, direcciones no válidas y duplicados se omiten en esta primera implementación. La siguiente iteración mostrará estos registros al usuario antes de iniciar la campaña.

## Seguridad

No introducir credenciales reales en el repositorio. Antes de distribuir a clientes se debe completar la migración de credenciales a almacenamiento protegido de Windows. La aceptación SMTP de un mensaje no garantiza su entrega final en la bandeja de entrada.
