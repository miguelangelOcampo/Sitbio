# Registro de cambios

Formato basado en [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/) y versionado semántico (`vMAJOR.MINOR.PATCH`, DOC-06 12).

## [1.4.0] - 2026-12-08

Notificaciones de asignación para el Técnico de Mantenimiento (AC-03) en la campana, además del túnel para usar la aplicación desde otros equipos y el ícono del ejecutable. Incluye todo lo de la versión 1.3.0.

### Agregado
- Notificaciones de asignación para el Técnico de Mantenimiento (AC-03): `GET /api/v1/ordenes/mis-novedades?desde=` y campana con el número de órdenes nuevas; «Ver orden» abre UI-012 y la campana se actualiza cada 30 segundos mientras la sesión está abierta.
- `scripts/tunel.ps1`: usar la aplicación desde otros equipos sin servidor en la nube. Levanta PostgreSQL y MongoDB, inicia la API en modo Production con la configuración de los user-secrets o de las variables de entorno (sin mostrarla ni escribirla en archivos) y la publica con un túnel rápido de Cloudflare; la dirección se escribe en el asistente del instalador. Requiere `cloudflared` (#65).
- Ícono de SITBIO en el ejecutable, el acceso directo, el menú Inicio y el instalador (#66).

### Cambiado
- La API toma la IP real de `X-Forwarded-For` solo cuando la petición llega del propio equipo, para que detrás del túnel el límite de intentos de inicio de sesión y la bitácora vean a cada usuario por separado (#65).
- Versión del producto 1.4.0 (`Directory.Build.props`).

## [1.3.0] - 2026-11-21

Exportación a PDF con gráficos, planes como el prototipo con aviso por correo, notificaciones de los tiquetes propios, panel lateral del tiquete, tema de Windows y foto de perfil. Incluye todo lo de la versión 1.2.0.

### Agregado
- «Exportar PDF» en Reportes e indicadores (HU-026) y en Analítica (HU-009): `POST /api/v1/reportes/indicadores.pdf` y `POST /api/v1/reportes/analitica.pdf` arman el PDF con QuestPDF con el encabezado de la institución, el periodo, los gráficos capturados por el cliente, las tablas y «Cómo leerlo», y registran EXPORTAR en la bitácora.
- Selector «Gráfico / Tabla de datos» en Analítica, con la tabla por equipo (placa, tipo, grupo y ejes elegidos).
- Vista de planes como el prototipo (HU-028): cuatro tarjetas con precio y capacidad; «Elegir este plan» o «Pedir cotización» abre el formulario con el plan marcado.
- Aviso por correo de cada solicitud de servicio al proveedor (RF-029, ADR-012): SMTP con MailKit en segundo plano con un reintento; configuración `Smtp:*` y `Proveedor:CorreoSolicitudes` solo en user-secrets o variables de entorno. Servicio `smtp4dev` en `docker-compose.yml` para probarlo en local.
- Notificaciones de los tiquetes propios (HU-017): `GET /api/v1/tiquetes/mis-cambios?desde=` y campana para quien reporta, con el punto de no leídos.
- Foto de perfil del usuario (HU-011): migración V011 (`usuario.foto_ruta`), `PUT`, `GET` y `DELETE /api/v1/usuarios/me/foto`; «Cambiar foto» y «Quitar foto» en Mi perfil y la foto en el avatar de la barra superior, el menú de la cuenta y el pie del menú.
- Tema «Sistema» (valor por defecto) que sigue el modo claro u oscuro de Windows y cambia en vivo.

### Cambiado
- Versión del producto 1.3.0 (`Directory.Build.props`).
- «Mis tiquetes» y «Seguimiento» muestran la lista a la izquierda y el panel del tiquete a la derecha: pasos Recibido, Asignado, En ejecución y Cerrado, equipo, falla, reportante, técnico, orden e historial.
- La ventana principal abre maximizada.
- La etiqueta de los gráficos se muestra en la capa superior de la ventana y ya no se corta en los bordes.
- La revisión y el guardado de las dos versiones de una foto son comunes a la foto del equipo y a la de perfil.

### Corregido
- El «Estado del parque» del PDF de indicadores salía sin el número central ni la leyenda.

### Pendiente
- CP-037 Prueba de rendimiento con 5 000 equipos y 20 usuarios concurrentes (k6).

## [1.2.0] - 2026-11-20

Gráficos en Reportes y en el Panel, analítica de 2 a 6 grupos que el Ingeniero biomédico recalcula desde la aplicación, y mejoras de usabilidad y de paridad visual con el prototipo. Incluye todo lo de la versión 1.1.1.

### Agregado
- Componente de gráficos del cliente (línea, área, barras, dispersión y arco) con eje, cuadrícula suave, leyenda y una etiqueta al pasar el mouse con el valor, la serie y la fecha.
- Reportes e indicadores (HU-026) con gráficos: cada indicador con su mini gráfico, «Mantenimientos por mes» (preventivos y correctivos) para 3, 6 o 12 meses, «Estado del parque» y «Fuera de servicio» con la lista de equipos que abre su hoja de vida.
- El lote de analítica (HU-008) calcula de 2 a 6 grupos, guarda la inercia de cada uno y nombra los grupos según su centroide (por ejemplo, «Alto costo y muchas fallas»).
- Recálculo de la analítica bajo demanda: `POST /api/v1/analitica/agrupamiento` (solo AC-02) ejecuta el lote de la institución en segundo plano y responde 202; `GET` devuelve el estado y la fecha del último cálculo.
- Pantalla de Analítica con «Número de grupos», «Eje horizontal» y «Eje vertical» (fallas por año, costo, tiempo de atención y disponibilidad), ejes con unidades, leyenda con el nombre de cada grupo, botón «Recalcular» y «Exportar resultado».
- Calendario en todos los campos de fecha, con formato dd/mm/aaaa y escritura manual (F4 o Alt + ↓ lo abren).
- Placas, series, códigos de orden y tiquete, registro INVIMA y datos de la hoja de vida se pueden seleccionar y copiar.
- Búsqueda incremental del equipo en Exportación: sugerencias desde 2 caracteres por placa, serie o nombre, con flechas y Enter para elegir.
- Panel de inicio como el prototipo: indicadores con ícono y mini gráfico, actividad reciente con un ícono por tipo de evento y «Atención requerida» con la prioridad marcada con un punto de color.
- Punto de aviso en el riel: Gestión cuando hay alertas de vencimiento sin revisar y Solicitudes cuando hay tiquetes sin técnico.
- «Atención requerida» en Mantenimientos, con las mismas tarjetas de alerta del centro de alertas.

### Cambiado
- Versión del producto 1.2.0 (`Directory.Build.props`).
- Las tablas que abren un detalle (Equipos, Bandeja y Seguimiento) se ven clicables: fondo al pasar el mouse, cursor de mano, chevron «›» y un solo clic o Enter para abrir.
- La vista previa de la hoja de vida muestra la fotografía del equipo (o el ícono del tipo), como el PDF.
- Las alertas de vencimiento usan el diseño del prototipo: ícono del tipo, prioridad, tiempo relativo, título, detalle y las acciones «Ver detalle» y «Descartar».
- Los estados vacíos tienen una ilustración; los indicadores del Panel entran escalonados y los gráficos crecen desde su base. Con «Reducir animaciones» de Windows todo aparece quieto.
- Los avisos de «Atención requerida» cuentan en singular cuando hay uno («1 orden por aprobar»).

### Corregido
- La pestaña Mantenimientos de la hoja de vida mostraba una barra roja con solo el ícono cuando el equipo no tenía plan, órdenes ni calibraciones.

### Pendiente
- CP-037 Prueba de rendimiento con 5 000 equipos y 20 usuarios concurrentes (k6).

## [1.1.1] - 2026-11-19

Corrige los hallazgos de operación de la v1.1.0 y agrega el historial de intervenciones. Incluye todo lo de la versión 1.1.0.

### Agregado
- HU-005 Historial de intervenciones (`GET /api/v1/intervenciones`): consulta paginada de las intervenciones de la institución, de la más reciente a la más antigua, con filtros por equipo, tipo de equipo, técnico, tipo de mantenimiento y fechas, y totales del filtro (cantidad, correctivas y preventivas, costo total y tiempo promedio). La consultan AC-01, AC-02, AC-03, AC-05 y AC-07, con aislamiento entre instituciones.
- Pantalla «Historial de intervenciones» en el menú Gestión: indicadores, filtros con fechas dd/mm/aaaa, páginas de 20, la intervención en solo lectura (AC-01, AC-02, AC-03 y AC-07) y acceso a la hoja de vida del equipo. Ya no aparece como «Disponible en una próxima versión».
- Acciones «Reportar falla» y «Hoja de vida PDF» en la hoja de vida del equipo (UI-006).
- Filtro por tipo de equipo y búsqueda por nombre o modelo en Equipos biomédicos (UI-005).
- `scripts/analitica.ps1` y `scripts/analitica.sh` para ejecutar el lote de analítica (HU-008, HU-009) con las credenciales del `.env`.
- Barra superior como en el prototipo: miga con el módulo y la pantalla («Solo lectura» para Gerente, Directiva y Ente regulador), búsqueda global, campana del centro de alertas, avatar con las iniciales y menú de la cuenta (Mi perfil, Preferencias, Cambiar contraseña y Cerrar sesión) y acción principal del rol («Registrar equipo», «Reportar falla» o «Usuarios»), que se oculta en su propia pantalla. «Registrar equipo» abre directamente el formulario de registro.
- Íconos en las opciones del submenú, en los botones principales, en los enlaces de acción y en los ítems de menú.
- Animaciones cortas al cambiar de pantalla y al abrir diálogos y menús (180 ms), y esqueleto de carga en las tablas mientras se consulta. No se anima nada si Windows tiene «Reducir animaciones» o alto contraste.

### Cambiado
- Versión del producto 1.1.1 (`Directory.Build.props`). El pie del menú ahora toma la versión del ensamblado («SITBIO v1.1.1») en vez de un texto fijo.
- La interfaz ya no muestra los códigos de la documentación (RF, HU, MSG, UI) en títulos, avisos ni guías de rol.
- «Analítica» (UI-023) muestra un aviso informativo con el comando del lote cuando todavía no hay resultados.
- El pie del panel muestra el nombre del usuario y su rol; «Mi perfil» y «Preferencias» pasan al menú del avatar, y la campana de alertas pasa del riel a la barra superior.

### Corregido
- La descripción de la falla se ve en la bandeja de tiquetes, en la orden y en la intervención (HU-004).
- La hoja de vida en PDF incluye la fotografía del equipo (versión de 512 px) junto a los datos técnicos; si el archivo falta o está dañado, el PDF sale sin ella (HU-027, RF-031).
- La rueda del mouse desplaza la página aunque el puntero esté sobre una tabla.
- El cliente se cerraba al abrir «Mantenimientos» por una recursión en el texto de un registro (`FilaPlan`).

### Pendiente
- CP-037 Prueba de rendimiento con 5 000 equipos y 20 usuarios concurrentes (k6).
- Filtro por técnico en la pantalla del historial: la API ya lo admite, pero la sesión del cliente todavía no guarda el id del usuario.

## [1.1.0] - 2026-11-18

Completa las 28 historias del DOC-04 e iguala el cliente WPF con el prototipo v0.24. Incluye todo lo de la versión 1.0.0.

### Agregado
- HU-015 Documentos adjuntos del equipo (API-EQ-DOC): el Ingeniero Biomédico adjunta PDF, JPG o PNG de hasta 10 MB a la hoja de vida, todos los roles que la consultan los descargan y el Ingeniero los desactiva sin borrar el archivo; el tamaño cuenta en el almacenamiento del plan (RN-009, MSG-019). Pestaña «Documentos» en UI-006. Migración V010 (CP-019).
- RF-031 Fotografía del equipo (API-EQ-FOTO): el cliente reduce la imagen a 128 y 512 px y no se guarda el original; miniatura en la lista de equipos y en la hoja de vida, con la preferencia «Fotografía» o «Ícono del tipo» (CP-035).
- HU-016 Importación masiva de equipos (UI-008): plantilla en Excel o CSV, vista previa con errores por fila (RN-001, RN-010), importación de las filas válidas sin superar el plan y MSG-015 con informe descargable (CP-020).
- Panel de inicio por rol (UI-003): saludo, indicadores, actividad de mantenimiento, «Atención requerida» y equipos recientes.
- Búsqueda global de equipos, tiquetes y órdenes (Ctrl + K) con resultados por rol (`GET /api/v1/busqueda`).
- Perfil y Preferencias: datos de la cuenta, cambio de contraseña y tema claro u oscuro.
- Pestaña «Mantenimientos» en la hoja de vida: plan preventivo vigente, órdenes y calibraciones del equipo.
- Íconos por tipo de equipo (monitor, bomba de infusión, desfibrilador, ventilador, electrocardiógrafo, autoclave, balanza, estetoscopio, tensiómetro y genérico).
- Instalador del cliente con Inno Setup (`installer/SITBIO.iss`, `scripts/instalador.ps1`), con `SITBIO_API_URL` configurable (RNF-011, DT-013).
- Semilla de demostración «Hospital Demo SITBIO» con seis meses de operación simulada (`scripts/semilla-demo.sh`).
- Prueba de restauración automatizada en un DEP-QA desechable (`scripts/prueba-restauracion.sh`), con su registro en la Tabla 33 del DOC-09.
- Documentación: DOC-07 con los valores medidos de la v1.1.0, DOC-08 con capturas del cliente y los procedimientos PRU-20 a PRU-24, DOC-09 con el instalador, la restauración y el registro de despliegues; matriz con las 28 historias en `docs/pruebas/`.

### Cambiado
- Versión del producto 1.1.0 (`Directory.Build.props`) y etiqueta «SITBIO v1.1» en el riel.
- Ajustes visuales de paridad con el prototipo v0.24: tarjetas de «Atención requerida» con ícono y prioridad, criticidad en tarjetas en Reportar falla, columnas de acciones que ya no recortan los botones y textos de Analítica y Exportación.
- Las opciones del menú de versiones futuras muestran «Disponible en una próxima versión» en lugar de «Pantalla en construcción».
- `scripts/regresion.sh` corre los proyectos de prueba uno a la vez y termina con error si alguno falla.

### Corregido
- La prueba de asignaciones simultáneas repite la verificación de estado de `GestionOrdenes` y ya no falla con carga.

### Pendiente
- CP-037 Prueba de rendimiento con 5 000 equipos y 20 usuarios concurrentes (k6).
- Instalación y recorrido del cliente en Windows 10 y 11 con el instalador (RNF-011).

## [1.0.0] - 2026-11-16

Cierre del MVP. Incluye todo lo de la versión 0.2.0.

### Agregado
- HU-006 Campos dinámicos por tipo de equipo (UI-018): versiones publicadas por el Ingeniero en `configuracion_campos` (MongoDB); el Administrador y el Técnico consultan (CP-009, CP-010).
- HU-003 y HU-018 Reporte de fallas (UI-009): tiquete `TQT-######` consecutivo por institución, criticidad con ayuda y MSG-006; una falla crítica deja el equipo «Fuera de servicio» en la misma transacción (RN-005) (CP-006, CP-022).
- HU-017 Seguimiento de tiquetes por código e historial (UI-010); el Personal Clínico ve solo los suyos (CP-021).
- HU-004 Asignación de órdenes (UI-011): bandeja por criticidad y panel de técnicos activos con su carga (RN-003) (CP-007).
- HU-005 Ejecución de la orden (UI-012, UI-013): iniciar, pausar y registrar la intervención en MongoDB con los campos dinámicos de la versión activa; si MongoDB falla la orden no cambia (RT-002) (CP-008).
- HU-021 Cierre y aprobación con firma (UI-014), con las pantallas Mis órdenes UI-012 e Intervención UI-013: la orden y su intervención quedan inalterables (RN-004); RN-007 bloquea el cierre «Operativo» con calibración vencida (CP-025).
- HU-014 Estado operativo y baja lógica del equipo: `PATCH /equipos/{id}/estado`, historial de estados y reversión de la baja por el Ingeniero (RN-009) (CP-018).
- HU-019 y HU-020 Planes preventivos y alertas (UI-015, UI-016): órdenes preventivas generadas al consultar las alertas y avance del plan al aprobarlas (CP-023, CP-024).
- HU-022 Calibraciones y vigencia (UI-017): próximo vencimiento según la periodicidad (RN-010) (CP-026).
- HU-023 Línea de tiempo del equipo en la pestaña «Historial» de la hoja de vida (CP-027).
- HU-007 y HU-027 Reportes (UI-022): historial de órdenes en PDF (QuestPDF) y Excel (ClosedXML) y hoja de vida en PDF, en menos de 10 s con 1 000 registros (RNF-007) (CP-013, CP-031).
- HU-026 Tablero de indicadores (UI-021): cumplimiento preventivo, MTTR, MTBF, costo por equipo y equipos fuera de servicio (CP-030).
- HU-008 y HU-009 Analítica (UI-023): lote en Python con métricas y K-Means que escribe en `resultados_analitica`; vista con dispersión por grupo y resumen (CP-011, CP-012).
- HU-028 Planes y solicitud de servicio desde el inicio de sesión, y cambio de plan para el Administrador (CP-032).
- Regresión final: `scripts/regresion.sh` con PostgreSQL y MongoDB en Docker, prueba transversal de aislamiento entre instituciones (CP-036) e informe en `docs/pruebas/regresion.md`.
- Documentación final: DOC-03 a DOC-06 actualizados, DOC-07 Plan de calidad, manuales DOC-08 y DOC-09, y diagramas (C4, secuencias, despliegue, modelos de datos, clases, flujos y QA) con sus fuentes; matriz de trazabilidad y Go/No-Go en `docs/pruebas/`.

### Corregido
- Las fechas de los reportes se convierten a UTC antes de consultar PostgreSQL.
- Las pruebas de endpoints de reportes ya no dependen de cadenas de conexión (CI sin bases).

### Pendiente (fuera de esta versión)
- Mejoras futuras: HU-015 Documentos adjuntos y fotografía, HU-016 Importación masiva (CP-019, CP-020, CP-035).
- CP-037 Prueba de rendimiento con 5 000 equipos y 20 usuarios concurrentes.

## [0.2.0] - 2026-11-12

Cierre del Sprint 3. Incluye todo lo anterior a esta versión.

### Agregado
- Estructura del repositorio según el DOC-06 (Anexo A).
- Solución `SITBIO.sln` con los proyectos Desktop, Api, Application, Domain e Infrastructure y sus pruebas.
- Módulo `analytics` en Python con pruebas en pytest.
- Scripts de base de datos 01 (PostgreSQL) y 02 (MongoDB), migración V002 (DT-009 y DT-010) y entorno con Docker Compose.
- Pipeline de integración continua en GitHub Actions.
- Documentación del proyecto (DOC-01 a DOC-06) y ADR-001 a ADR-010.
- Estilos «clínico editorial» del cliente WPF: secciones abiertas, franja de indicadores, tabla abierta y estados con punto.
- Persistencia multi-tenant (RN-008, SEC-003): `SitbioDbContext` con filtro global por tenant y bloqueo de escrituras de otra institución; repositorio base de MongoDB que agrega `tenant_id` a toda consulta, conteo, actualización e inserción.
- Pruebas de aislamiento entre dos tenants contra PostgreSQL y MongoDB reales (se omiten si no hay base disponible).
- Manejo de errores de la API con Problem Details (400, 401, 403, 404, 409, 429, 503 y 500 genérico), `traceId`, `correlationId` y cabecera `X-Correlation-ID`; rutas bajo `/api/v1`.
- Laboratorio de las guías NoSQL S2–S3: modelo documental y decisiones, semilla reproducible de MongoDB con verificador (`seeds/mongo`), consultas de referencia y CRUD con resultados esperados.
- HU-001 Inicio de sesión:
  - `POST /api/v1/auth/login` con JWT de 30 minutos (claims `sub`, `tenant_id`, `rol` y `jti`, sin datos personales), registro de la sesión en `sesion_token` y BCrypt de costo 12 (ADR-003).
  - Bloqueo de la cuenta al quinto intento fallido consecutivo (RN-006) y límite de 10 intentos por minuto por IP (429).
  - `IContextoUsuario` a partir de los claims del token; el tenant del inicio de sesión lo deduce el servidor a partir del correo (ADR-011).
  - Cliente WPF: pantalla UI-001 con MSG-001, MSG-002 y MSG-011, tema claro y oscuro, y menú «riel con nombres y panel agrupado» según el rol (AC-01 a AC-07); el token se adjunta a cada solicitud.
  - Pruebas de los criterios CA-HU-001-01 a CA-HU-001-03 (CP-001 a CP-003); trazabilidad en `docs/pruebas/trazabilidad.md`.
- HU-011 Gestión de usuarios y roles:
  - `/api/v1/usuarios` solo para el Administrador del Sistema (AC-01, RN-002): listar con paginación, consultar, crear, editar, desactivar, reactivar, desbloquear (RN-006) y emitir una contraseña temporal (RF-012). La contraseña temporal se devuelve una sola vez y se guarda solo su hash BCrypt.
  - Límite del plan (RN-009): con el cupo de usuarios de gestión lleno no se crean ni se reactivan cuentas AC-01, AC-02, AC-03, AC-05 ni AC-06, ni se cambia una cuenta AC-04 o AC-07 a un rol de gestión (409 con el texto de MSG-019). El Personal Clínico (AC-04) y el ente regulador (AC-07) no cuentan.
  - Cliente WPF: pantalla UI-004 Usuarios y roles con indicadores, filtros, tabla abierta, menú de acciones por fila, panel lateral para crear o editar, confirmación al desactivar y diálogo que muestra la contraseña temporal una sola vez; pestaña «Roles y permisos» con la guía de cada rol y la matriz de permisos. El marco de la sesión ya muestra la pantalla de cada opción del menú.
  - Pruebas de los criterios CA-HU-011-01 a CA-HU-011-03 (CP-015) contra la API y PostgreSQL reales, incluido el desbloqueo que cierra el pendiente de CP-003.
- HU-012 Control de sesión y cierre por inactividad:
  - `POST /api/v1/auth/refresh` entrega un token nuevo (otro `jti`) y revoca el anterior; `POST /api/v1/auth/logout` revoca el token con el motivo `voluntario` o `inactividad`, que queda en `sesion_token`.
  - Todo token revocado se rechaza con 401 en cualquier ruta: la API comprueba el `jti` contra `sesion_token` en cada solicitud. Si la cuenta se desactiva o se bloquea durante la sesión, la renovación se rechaza y la sesión se cierra.
  - Cliente WPF: a los 30 minutos sin actividad la sesión se cierra, el token se revoca y se muestra MSG-003 sobre la ventana, sin dejar ver los datos; el token se renueva solo cuando faltan menos de 5 minutos y el usuario está activo; «Cerrar sesión» pide confirmación; un 401 de la API termina la sesión.
  - Pruebas de los criterios CA-HU-012-01 y CA-HU-012-02 (CP-016) contra la API y PostgreSQL reales.
- HU-010 Auditoría de acceso y denegación de permisos:
  - Bitácora de auditoría en MongoDB (`bitacora_auditoria`), solo de inserción: inicios de sesión correctos y fallidos (con el motivo), cierres de sesión y respuestas 403 con método, ruta y rol, siempre con el usuario, la hora del servidor y la IP de origen.
  - `GET /api/v1/bitacora` para el Administrador del Sistema (AC-01) y el Ente Regulador / Auditor (AC-07), con filtros por usuario, fechas y acción, paginado y con el nombre del usuario.
  - Si MongoDB no responde, la operación auditada no se interrumpe: el fallo queda en el log del servidor.
  - Cliente WPF: pantalla UI-024 Bitácora de auditoría, de solo lectura, con indicadores de eventos, accesos denegados e inicios fallidos, filtros por usuario, acción y fechas, y paginación de 50 eventos.
  - Pruebas de los criterios CA-HU-010-01 a CA-HU-010-03 (CP-014) contra la API, PostgreSQL y MongoDB reales, con el validador de la colección.
- HU-002 Registro de hoja de vida biomédica y placa única:
  - `/api/v1/equipos` (API-EQ-LIST, API-EQ): listar con filtros por placa, serie, estado, clase de riesgo y calibración, y paginado; consultar la hoja de vida; registrar y editar solo para el Ingeniero Biomédico (AC-02). Consultan AC-01, AC-02, AC-03, AC-04, AC-05 y AC-07; la Directiva Institucional (AC-06) no.
  - Placa de inventario y número de serie únicos por institución (RN-001): un duplicado responde 409 `RN-001` indicando el campo.
  - Límite de equipos activos del plan (RN-009): con el cupo lleno no se registran equipos (409 con el consumo del plan, MSG-019); la consulta y la edición siguen funcionando y los equipos dados de baja no cuentan.
  - Información regulatoria (RF-030, RN-010): autorización INVIMA (registro sanitario o permiso de comercialización) con número y vigencia, clase de riesgo (I, IIa, IIb, III) y si requiere calibración, con periodicidad de 1 a 60 meses. El tipo de equipo propone los valores; si el equipo difiere, queda en la bitácora. Aviso, sin bloqueo, cuando la autorización está vencida o le faltan 180 días o menos.
  - Plan preventivo (RF-019, CA-HU-002-06): al registrar se crea con la periodicidad y el último preventivo; el próximo es último + periodicidad, ajustable. Si ya pasó, el plan nace vencido (RF-020); si no se conoce el último, se indica el próximo, que no puede haber pasado. Al editar se reprograma el mismo plan. No se pide técnico responsable.
  - `GET /api/v1/catalogos/{tipo}` (API-CAT) de solo consulta para AC-01 y AC-02: `tipos-equipo` (con sus valores regulatorios por defecto), `ubicaciones` y `proveedores`. La gestión de los catálogos llega con HU-025.
  - Cliente WPF: UI-005 Equipos biomédicos (indicadores, búsqueda por serie, filtros por estado, clase y calibración, tabla abierta con los avisos de mantenimiento y de registro, paginación); UI-006 hoja de vida (resumen, información técnica y aviso de la autorización); UI-007 formulario de registro y edición en panel lateral, con la clase y la calibración propuestas por el tipo, el próximo preventivo calculado y los avisos de diferencia con el tipo, de vencimiento y de preventivo atrasado.
  - Pruebas de los criterios CA-HU-002-01 a CA-HU-002-06 (CP-004 y CP-005) contra la API y PostgreSQL reales.
- HU-013 Restablecimiento de contraseña con clave temporal:
  - El Administrador del Sistema (AC-01) emite una clave temporal; quien inicia sesión con ella debe cambiarla antes de continuar (RF-012). Mientras no la cambie, la API solo atiende cambiar la contraseña, renovar y cerrar sesión; cualquier otra ruta responde 403 con MSG-004.
  - `PUT /api/v1/auth/password`: la nueva contraseña debe tener al menos 10 caracteres, mayúscula y minúscula, un número y un símbolo, y no puede contener el nombre, el apellido ni el correo. La API aplica las mismas reglas que muestra el cliente y responde 400 con las reglas incumplidas.
  - Al cambiarla se revocan las demás sesiones abiertas del usuario y el cambio queda en la bitácora (obligatorio o voluntario).
  - Cliente WPF: pantalla UI-002 de cambio de contraseña con las reglas marcadas mientras se escribe; se abre sola al entrar con una clave temporal y también desde el menú de la sesión.
- HU-024 Configuración de la institución:
  - `GET`/`PUT /api/v1/tenant/actual` (API-TEN) solo para el Administrador del Sistema (AC-01): nombre, NIT y días de anticipación de las alertas de vencimiento (7 a 90). El plan, su vigencia y sus límites solo se consultan; los fija el proveedor del servicio.
  - Consumo del plan (RN-009): usuarios de gestión, equipos activos y almacenamiento, con aviso desde el 80 % y aviso de límite alcanzado.
  - Cliente WPF: UI-019 Configuración › «Mi institución», con los datos editables y el plan con sus medidores.
  - Pruebas de los criterios CA-HU-024-01 a CA-HU-024-03 (CP-027) contra la API y PostgreSQL reales. El uso de los días de anticipación en el cálculo de las alertas se prueba con HU-020.
- HU-025 Catálogos maestros:
  - `/api/v1/catalogos/{tipo}` (API-CAT) para `tipos-equipo`, `ubicaciones`, `proveedores` y `tipos-falla`: listar (con activos e inactivos), consultar por id, crear y editar. El Ingeniero Biomédico (AC-02) gestiona los cuatro; el Administrador del Sistema (AC-01) solo las ubicaciones y consulta los demás.
  - Los valores no se borran: se inactivan y los registros que ya los usan los conservan. Un nombre repetido (o, en proveedores, un NIT repetido) responde 409 `CAT-001`.
  - Los tipos de equipo guardan la clase de riesgo y la calibración que se proponen al registrar un equipo (RF-030).
  - Crear y editar quedan en la bitácora con los campos que cambiaron, sin los datos de contacto del proveedor.
  - Cliente WPF: UI-019 Configuración pasa a tener pestañas; «Catálogos» (UI-020) muestra los catálogos con sus activos y una tabla abierta para agregar, activar o inactivar valores. En «Tipos de equipo», AC-02 edita la clase de riesgo y la calibración por defecto. El Ingeniero Biomédico entra a Configuración solo a Catálogos.
  - Pruebas de los criterios CA-HU-025-01 a CA-HU-025-03 (CP-028) contra la API y PostgreSQL reales.

### Cambiado
- DOC-01 actualizado con el plan Consultorio y el nuevo almacenamiento de los planes (Tabla 4: Consultorio 3/300/5 GB, Clínica 7/1.000/25 GB, Hospital 14/3.000/100 GB, Red de Salud a la medida).
- DOC-01 a DOC-06, el diagrama de casos de uso y el mapa de navegación (DIA-IA-01) sincronizados con el ajuste de roles del 01/11/2026: AC-05 pasa a ser «Gerente de Tecnología Biomédica»; los campos dinámicos y los catálogos técnicos los gestiona AC-02, y las ubicaciones, AC-01 y AC-02.
- DOC-01 y DOC-03 a DOC-06 sincronizados con el ajuste del 04/11/2026: información regulatoria del equipo (RF-030, RN-010: autorización INVIMA con número y vigencia, clase de riesgo y calibración independiente de la clase) y fotografía opcional del equipo (RF-031, con HU-015). El DOC-02 no cambia.
- Base de datos (cada base local debe aplicar las migraciones nuevas; ver `database/README.md`):
  - V003: plan Consultorio y nuevo almacenamiento de los planes Clínica (25 GB) y Hospital (100 GB) (RN-009).
  - V004: columna `rol.codigo` (AC-01 a AC-07), nombres de roles según el DOC-01 y rol AC-07; la aplicación identifica los roles por código.
  - V005: correo único en todo el sistema, sin distinguir mayúsculas (ADR-011).
  - V006: el AC-05 se llama «Gerente de Tecnología Biomédica»; descripciones de AC-01 (ubicaciones) y AC-02 (campos dinámicos y catálogos técnicos) según el ajuste de roles del 01/11/2026.
  - V007 (MongoDB): el validador de `bitacora_auditoria` acepta las acciones `ACCESO_DENEGADO` y `CIERRE_SESION`. Docker la aplica al crear el contenedor; en una base ya creada se ejecuta con `mongosh` (comando en `database/README.md`).
  - V008: información regulatoria del equipo (RF-030, RN-010) en `equipo_biomedico`, valores por defecto en `tipo_equipo`, `plan_preventivo.ultima_ejecucion` y `equipo_biomedico.foto_documento_id` (RF-031, para HU-015).
  - V009: catálogo `tipo_falla` por institución (HU-025).
- `CodigosRol.DirectorBiomedico` pasa a llamarse `CodigosRol.GerenteBiomedico` (el código AC-05 no cambia).
- `GET /api/v1/catalogos/{tipo}` acepta también `tipos-falla`, y en proveedores devuelve el NIT y el tipo.
- Versión de la solución: 0.2.0 (`Directory.Build.props`).

### Seguridad
- La clave JWT se configura solo con User Secrets o con la variable `Jwt__Clave`; sin una clave válida la API arranca y rechaza todo token.
- El inicio de sesión responde igual a un correo inexistente que a una contraseña errada, y no revela si una cuenta está bloqueada (MSG-002 genérico).
- Gestión de usuarios: un correo usado en otra institución responde 409 `USR-001` sin revelar a cuál pertenece; un usuario de otra institución responde 404 (SEC-003); el Administrador no puede desactivar su propia cuenta ni quitarse el rol (409 `USR-002`).
- Sesiones (HU-012): un token revocado por cierre de sesión, inactividad o renovación no vuelve a servir aunque su firma y su vigencia sean válidas; un `jti` de otra institución o sin sesión registrada responde 401.
- Bitácora (HU-010): el detalle de cada evento nunca lleva correo, contraseña ni token (Ley 1581 de 2012); cada institución solo consulta sus propios eventos (RN-008) y la API no ofrece forma de modificarlos ni borrarlos.
- Equipos (HU-002): un equipo de otra institución responde 404 al consultarlo o editarlo (SEC-003); la placa y la serie solo se comparan dentro de la institución; registrar y editar se validan en la API (403 para cualquier rol distinto de AC-02), no solo ocultando el botón en WPF.
- Contraseñas (HU-013): la clave temporal solo sirve para cambiarla (403 MSG-004 en cualquier otra ruta, validado en la API); al cambiar la contraseña se cierran las demás sesiones del usuario, y ni la contraseña ni el correo van a la bitácora.
- Institución (HU-024): el Administrador solo consulta y edita su propio tenant (no hay ruta por id) y no puede cambiar el plan ni sus límites; otros roles reciben 403.
- Catálogos (HU-025): cada institución solo ve y edita sus elementos (404 para los de otra); los permisos por rol se validan en la API (403), no solo en la interfaz; no hay `DELETE`.
