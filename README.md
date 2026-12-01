# Riot Path Repair

Una herramienta ligera para Windows que permite detectar y reparar rutas de instalación incorrectas de **League of Legends** y **Teamfight Tactics**.

Riot Path Repair nace para solucionar problemas de rutas de instalación que pueden aparecer al trasladar o compartir instalaciones de los juegos entre diferentes equipos.

En lugar de reinstalar los juegos o modificar manualmente los archivos de configuración, la herramienta permite seleccionar las carpetas de instalación, analizar las rutas y aplicar las correcciones necesarias de forma segura.

## Características

- **Selección de carpetas:** Con el botón Examinar, arrastrando y soltando la carpeta, o pegando la ruta con Ctrl+V.
- **Validación de instalaciones:** Comprueba que los directorios seleccionados existan y tengan la estructura esperada.
- **Detección de carpeta raíz:** Identifica automáticamente el directorio común de instalación de Riot Games.
- **Análisis de rutas:** Compara las rutas seleccionadas con las almacenadas en los archivos de configuración.
- **Vista previa de cambios:** Permite revisar las modificaciones antes de aplicarlas.
- **Copias de seguridad automáticas:** Crea respaldos antes de modificar los archivos de configuración y conserva las últimas 10.
- **Restaurar copia:** Desde Ajustes puedes restaurar la última copia, abrir la carpeta de copias o abrir el registro de errores.
- **Edición segura de YAML:** Actualiza únicamente las propiedades de las rutas necesarias, solo en los archivos que lo necesitan, y los escribe de forma atómica (archivo temporal + reemplazo).
- **Verificación posterior:** Comprueba que las nuevas rutas se hayan escrito correctamente.
- **Restauración automática:** Intenta recuperar los archivos originales si ocurre un error durante la reparación.
- **Protección:** Avisa si hay un juego en marcha, cierra el Riot Client en segundo plano sin congelar la ventana y permite reiniciar como administrador si faltan permisos.
- **Interfaz oscura:** Diseño minimalista desarrollado con Windows Forms.

## Juegos compatibles

- League of Legends
- Teamfight Tactics

Solo se admite la línea de parches `live` (PBE y otras no están soportadas). Ambos juegos deben encontrarse dentro de una misma carpeta principal y en la misma unidad.

### Estructura esperada

```text
Riot Games/
│
├── League of Legends/
│   ├── LeagueClient.exe
│   └── ...
│
└── Teamfight Tactics/
    └── Live/
        └── ...
```

La aplicación utiliza esta estructura para identificar el directorio raíz compartido.

## ¿Cómo funciona?

Riot Path Repair trabaja con dos archivos de configuración de Riot Games ubicados en:

```text
C:\ProgramData\Riot Games\Metadata\
```

Los archivos utilizados son:

```text
league_of_legends.live\
└── league_of_legends.live.product_settings.yaml

teamfighttactics.live\
└── teamfighttactics.live.product_settings.yaml
```

La aplicación analiza y actualiza las siguientes propiedades:

- `product_install_full_path`
- `product_install_root`

El resto de las propiedades de configuración se conserva.

### Proceso de reparación

1. Selecciona la carpeta de League of Legends (la que contiene `LeagueClient.exe`).
2. Selecciona la carpeta `Live` de Teamfight Tactics.
3. El análisis empieza solo al elegir las dos carpetas.
4. Revisa las rutas detectadas y el directorio raíz.
5. Pulsa **Vista previa** para examinar los cambios propuestos.
6. Pulsa **Reparar instalación** y confirma.
7. La aplicación cierra el Riot Client, crea una copia de seguridad y actualiza los archivos.
8. Finalmente, verifica las rutas modificadas.

Si ocurre algún error durante el proceso, la aplicación intenta restaurar los archivos originales.

## Copias de seguridad

Los respaldos se almacenan en:

```text
%LocalAppData%\RiotPathRepair\Backups\
```

Cada reparación genera una carpeta independiente con fecha y hora, que contiene los archivos originales.

Las copias existentes no se sobrescriben y se guardan fuera de las carpetas de Riot, así que una reparación o desinstalación de Riot no las borra. Se conservan las últimas 10. Los errores se registran en `%LocalAppData%\RiotPathRepair\RiotPathRepair.log`.

## Requisitos

- Windows 10 (1903 o posterior) o Windows 11.
- .NET Framework 4.8.
- Archivos de League of Legends y Teamfight Tactics.

No requiere paquetes NuGet ni bibliotecas de terceros.

## Compilar desde el código fuente

Clona el repositorio:

```bash
git clone https://github.com/lfvgxx/Riot-Path-Repair.git
```

Abre `RiotPathRepair.sln` con Visual Studio y compila el proyecto utilizando la configuración Release.

También puedes ejecutar:

```text
build.bat
```

El ejecutable generado se encontrará en:

```text
bin/RiotPathRepair.exe
```

## Tecnologías utilizadas

- C#
- Windows Forms (WinForms)
- .NET Framework 4.8
- Componentes de interfaz personalizados.
- Herramientas nativas de .NET para gestión de archivos y configuraciones.

## Seguridad

Riot Path Repair está diseñado para minimizar las modificaciones sobre los archivos de configuración existentes.

- No modifica los archivos del juego.
- No elimina archivos del juego.
- No reinstala los juegos.
- Solo actualiza las propiedades de las rutas especificadas.
- Crea copias de seguridad antes de realizar modificaciones.
- Verifica los cambios después de aplicarlos.

**Importante:** Cierra los juegos antes de reparar. La aplicación cierra el Riot Client por ti y te avisa si detecta un juego en marcha.

## Verificar la descarga

El ejecutable no está firmado digitalmente, por lo que SmartScreen o algunos antivirus pueden mostrar un aviso. El código fuente es público. Puedes comprobar la integridad con:

```text
certutil -hashfile RiotPathRepair.exe SHA256
```

## Aviso legal

Riot Path Repair es un proyecto independiente de la comunidad y no está afiliado, respaldado ni asociado oficialmente con Riot Games.

League of Legends, Teamfight Tactics y Riot Games son marcas registradas de Riot Games, Inc.

El uso de esta herramienta es responsabilidad del usuario.

Desarrollado por **lfvgxx**.

## Licencia

Distribuido bajo la licencia [MIT](LICENSE). © 2026 lfvgxx.
