# UniDesk

UniDesk es una barra lateral ligera, personalizable y limpia para el escritorio de Windows. Reúne hora y clima, monitorización de hardware, radar de modelos, accesos directos, tareas, notas rápidas y textos frecuentes en un espacio de trabajo cómodo.

<p align="center">
  <a href="README.md">简体中文</a> ·
  <a href="README.en-US.md">English</a> ·
  <a href="README.ja-JP.md">日本語</a> ·
  Español
</p>

![Imagen de presentación de UniDesk](images/unidesk-hero.png)

## ✨ Funciones principales

### Hora y clima

- Muestra la hora actual, la fecha y la información del calendario lunar.
- Muestra clima, temperatura, calidad del aire, humedad y ciudad.
- Incluye un calendario de escritorio para consultar fechas solares y lunares rápidamente.

### Monitor de hardware

- Muestra en tiempo real el uso de CPU, memoria y GPU.
- Muestra la temperatura de CPU / GPU.
- Muestra la velocidad de subida y descarga de red del equipo.
- La temperatura de GPU se obtiene, cuando es posible, desde los controladores y fuentes de monitorización disponibles. Si no está disponible, se muestra `--` de forma segura.

### Accesos directos

- Permite añadir aplicaciones, archivos y carpetas frecuentes.
- Permite arrastrar aplicaciones, archivos o carpetas desde el escritorio o el Explorador de archivos.
- Permite ordenar libremente los accesos directos.
- Permite personalizar cuántos accesos se muestran en el panel principal.

### Tareas

- Permite crear, editar, completar y eliminar tareas.
- Muestra hora límite y prioridad.
- Guarda los datos localmente para el seguimiento diario.

### Notas rápidas

- Permite gestionar varias notas.
- Incluye guardado automático, fijar, copiar y eliminar.
- Sirve para ideas rápidas, borradores, notas de reuniones y recordatorios.

### Textos rápidos

- Soporta historial del portapapeles.
- Soporta frases y textos frecuentes.
- Permite copiar con un clic.
- Incluye filtrado de contenido sensible para reducir el guardado accidental de códigos de verificación, contraseñas, tokens, cookies y textos similares.

### Radar de modelos

- Muestra el líder general y seis listas Top 5: General / Conocimiento / Backend / Estética / Frontend / Mantenibilidad. Cada categoría elige el nivel mejor puntuado de cada modelo antes de tomar los cinco primeros; las seis pestañas ocupan una fila.
- Los datos proceden de evaluaciones públicas de [ModelDial Radar](https://modeldial.com/radar) ([CC BY 4.0](https://modeldial.com/data-license)). UniDesk no recalcula puntuaciones ni costes. Los pesos v3, la selección de niveles y los empates siguen las reglas del publicador; se muestran duración, coste, fuente y nuevas evaluaciones, con enlaces a detalles oficiales y clasificaciones por categoría.
- Está desactivado de forma predeterminada y no realiza solicitudes de red mientras está desactivado. Mientras UniDesk se ejecuta y el módulo está activado, primero lee la caché local, comprueba actualizaciones como máximo una vez cada seis horas desde `https://modeldial.com/data/overview.json` y también permite actualizar manualmente.
- Es una referencia de decisión de solo lectura: UniDesk no ejecuta modelos, no realiza evaluaciones locales ni modifica la configuración de las herramientas de modelos. Los datos públicos no implican colaboración ni respaldo; el rendimiento real puede variar según la cuenta, la ruta y el endpoint.

### Gestión de módulos

- Permite mostrar u ocultar módulos.
- Permite ordenar módulos libremente.
- Ayuda a crear un panel de escritorio adaptado a tu forma de trabajar.

### Personalización

- Permite ajustar colores de tema, transparencia, ancho del panel, alto del panel y tamaño de fuente.
- Permite personalizar el título superior.
- Soporta mantener encima, bloquear, contraer, iniciar con Windows y configurar el número de accesos directos.
- Permite restaurar el diseño o la configuración predeterminada.

### Copia de seguridad y restauración

- Soporta copia de seguridad local.
- Permite restaurar tareas, notas rápidas, historial del portapapeles y textos frecuentes.
- Facilita recuperar datos habituales después de reinstalar Windows o cambiar de equipo.

## 🖼️ Vista previa

### Panel compacto

Al contraerse, UniDesk mantiene visibles la hora, el clima, el estado del hardware y la próxima tarea sin ocupar demasiado espacio en el escritorio.

![Panel compacto de UniDesk](images/unidesk-compact-dashboard.png)

### Funciones principales

![Resumen de funciones de UniDesk](images/unidesk-features.png)

### Radar de modelos

El líder general y las seis listas Top 5 conservan el modelo, nivel y puntuación. Los ajustes permiten elegir por separado la visibilidad expandida y compacta de hora/clima, hardware, radar y tareas; la altura compacta sigue el contenido visible.

![Presentación del radar de modelos de UniDesk](images/unidesk-model-radar.png)

La imagen usa el lote público del 30 de agosto de 2026; los resultados de la aplicación se actualizan con los datos de ModelDial Radar.

### Personalización

![Vista de personalización de UniDesk](images/unidesk-customization.png)

## 🚀 ¿Para quién es?

UniDesk está pensado para usuarios de Windows que quieren mantener el escritorio limpio, pero necesitan consultar información, abrir herramientas, registrar tareas y tomar notas rápidamente.

Casos de uso habituales:

- Trabajo diario de oficina
- Productividad personal
- Inicio rápido desde el escritorio
- Consulta del estado del sistema
- Tareas y notas ligeras
- Copia rápida de textos frecuentes

## 📦 Instalación

El punto oficial de distribución del instalador estable `v2.2.5` es la [GitHub Release v2.2.5](https://github.com/SuperDaddyV/UniDesk/releases/tag/v2.2.5). Esta versión exacta usa una excepción estable sin firma aprobada por separado. El instalador es `Authenticode: NotSigned`, por lo que Windows puede mostrar un aviso de SmartScreen o de una política empresarial. Descárgalo desde la Release oficial y verifica el SHA-256 publicado. El nombre del instalador es:

```powershell
UniDesk_Setup_2.2.5.exe
```

Se recomienda cerrar UniDesk antes de instalar o actualizar.

Haz doble clic en el instalador normalmente y aprueba la solicitud UAC de Windows; un usuario estándar debe proporcionar credenciales de administrador, sin necesidad de usar **Ejecutar como administrador**. La aplicación principal puede instalarse en una carpeta segura de cualquier unidad local y una actualización reutiliza de forma predeterminada la ubicación anterior. El servicio de hardware, la herramienta de reparación y el desinstalador permanecen en la carpeta protegida de Windows `Common Program Files\UniDesk`. No se aceptan rutas de red, raíces de unidad, rutas con puntos de análisis ni carpetas no vacías que no estén registradas como UniDesk.

El acceso directo del escritorio y la supervisión completa de hardware están seleccionados de forma predeterminada. El instalador muestra claramente que instalará el controlador compartido PawnIO y un servicio de Windows de solo lectura ejecutado como `LocalSystem`. `UniDesk.exe` se mantiene con permisos de usuario normal. La página final selecciona iniciar UniDesk de forma predeterminada y lo abre con la identidad del usuario normal original. Desmarcar la tarea omite la instalación si no existe un componente; durante una actualización se conserva y mantiene el componente existente que pertenece a UniDesk. Si el componente no está disponible, el clima, las notas, los accesos directos y las demás funciones básicas seguirán disponibles, pero métricas como la temperatura de la CPU pueden no mostrarse; Configuración permite exportar diagnósticos y reintentar la reparación.

Requisitos del sistema:

- Una versión compatible de Windows 11 x64
- Windows 10 Enterprise o IoT Enterprise LTSC 2021 o posterior en x64

El proyecto conserva la base de compatibilidad de API de Windows 10 versión 1903. LTSC 2019 queda por debajo de esa base y las versiones de consumo sin soporte tampoco forman parte del soporte oficial.

## 🛠️ Compilar desde el código fuente

Requisitos:

- .NET 10 SDK
- Un entorno de desarrollo compatible con Windows 11 o Windows 10 LTSC
- Visual Studio 2022, JetBrains Rider u otro entorno compatible con .NET / WPF
- Inno Setup 6, solo necesario para crear el instalador

Compilar y ejecutar:

```powershell
git clone https://github.com/SuperDaddyV/UniDesk.git
cd UniDesk

dotnet restore UniDesk.sln
dotnet build UniDesk.sln -c Release
dotnet run --project UniDesk\UniDesk.csproj
```

Crear un candidato local sin firmar desde un árbol de trabajo limpio:

```powershell
.\scripts\Build-Release.ps1 -Version 2.2.5
```

El script publica la aplicación, el servicio de hardware y la herramienta de reparación en un directorio nuevo con versión, y compila el instalador únicamente desde esas entradas. Un artefacto `v2.2.5` sin firmar creado desde un árbol limpio debe superar `Test-UnsignedReleaseReadiness.ps1`, la matriz manual aplicable y la aprobación final del propietario del proyecto antes de publicarse. El flujo de SignPath se conserva para futuras versiones firmadas y nunca crea una GitHub Release automáticamente.

## 🧰 Tecnología

| Tecnología | Uso |
| --- | --- |
| .NET 10 LTS | Entorno de ejecución de la aplicación |
| WPF | Interfaz de escritorio para Windows |
| SQLite | Almacenamiento local |
| CommunityToolkit.Mvvm | Ayudas para UI y enlace de datos |
| LibreHardwareMonitorLib | Lectura de información de hardware |
| Hardcodet.NotifyIcon.Wpf | Soporte para bandeja del sistema |
| Inno Setup | Instalador para Windows |

## 🔐 Datos y privacidad

UniDesk prioriza el almacenamiento local. Los datos de usuario, como configuración, accesos directos, tareas, notas rápidas, textos rápidos y caché de iconos, se guardan en el equipo local.

El historial del portapapeles incluye filtrado de contenido sensible para reducir el guardado accidental de códigos de verificación, contraseñas, tokens, cookies y textos similares. Esta función reduce riesgos, pero no debe considerarse una garantía absoluta de seguridad. Si trabajas con contenido muy sensible, considera desactivar el historial del portapapeles o limpiarlo con frecuencia.

## Code signing policy

Los paquetes públicos siguen la [política de firma de código](CODE_SIGNING_POLICY.md) y la [política de privacidad](PRIVACY.md). `v2.2.5` usa una excepción aprobada para esta versión exacta: debe proceder de la revisión pública exacta, recibir aprobación manual, superar las comprobaciones completas de carga y SHA-256, e indicar claramente `Authenticode: NotSigned` y que Windows puede mostrar un aviso de SmartScreen o de una política empresarial.

Free code signing provided by SignPath.io, certificate by SignPath Foundation.

## 🆕 Novedades

Las versiones recientes incluyen:

- Renovación de ligereza y consumo: suspensión automática al ocultar en bandeja o bloquear sesión, reposo inactivo de 15 s y tuberías sin truncamiento en el servicio de hardware, y retirada de la fuente embebida de 32.3 MB (instalador reducido a ~111 MB).
- Radar de modelos ModelDial v3 con cambio entre tableros Código / Ejecución, actualización ligera con `ETag / HTTP 304`, caché compacta, insignia «Nuevo» tras el nombre del modelo y pie en una sola línea.
- Cristal esmerilado DWM nativo con esquinas redondeadas en Windows 11 (con interruptor en vivo en Apariencia), bordes especulares diagonales, barras de desplazamiento translúcidas, cifras tabulares y barras de carga de `2px`.
- Mejoras de productividad en todos los módulos: navegación por teclado en Búsqueda global, alta rápida con Enter y alertas de vencimiento en Tareas, notas no modales, acciones al pasar el ratón en Textos rápidos, accesos `http(s)://`, ajuste a bordes y cambio de ancho lateral.
- La instalación / actualización / desinstalación manual del artefacto final, varios monitores / DPI físicos y la elevación de hardware siguen sin verificar; véase la [matriz](docs/release-test-matrix-2.2.5.md).
- Gestión de módulos con mostrar / ocultar y ordenación.
- Arrastrar para añadir accesos directos y ordenación libre.
- Notas rápidas con varias notas, guardado automático, fijar y copiar.
- Textos rápidos con historial del portapapeles, textos frecuentes y filtrado de contenido sensible.
- Mejor diseño del monitor de hardware para CPU, memoria, GPU, temperatura y velocidad RX / TX.
- Mejor lectura de temperatura de GPU en más entornos de hardware y controladores.
- Mejoras en la personalización y el desplazamiento del panel principal.

## 📌 Próximos pasos

- Más temas predefinidos.
- Información de hardware más completa.
- Opciones de extensión de módulos más flexibles.
- Mejor experiencia de instalación y actualización.

## 🙏 Créditos

UniDesk está desarrollado sobre [Happyeveryweek/LumiDesk](https://github.com/Happyeveryweek/LumiDesk). Gracias al autor original por la idea, la base y la experiencia de widget de escritorio.

## 📄 Licencia

Este proyecto está publicado bajo la [MIT License](LICENSE). Las dependencias, los textos de licencia y las fuentes incluidas en el instalador autocontenido se detallan en [Third-party notices](THIRD-PARTY-NOTICES.md).
