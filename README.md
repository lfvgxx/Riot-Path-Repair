# Riot Path Repair

Una herramienta ligera para Windows que permite detectar y reparar rutas de instalación incorrectas de **League of Legends** y **Teamfight Tactics**.

Riot Path Repair nace para solucionar problemas de rutas de instalación que pueden aparecer al trasladar o compartir instalaciones de los juegos entre diferentes equipos.

En lugar de reinstalar los juegos o modificar manualmente los archivos de configuración, la herramienta permite seleccionar las carpetas de instalación, analizar las rutas y aplicar las correcciones necesarias de forma segura.

## Características

- **Selección manual de carpetas:** Permite seleccionar las carpetas de instalación de ambos juegos.
- **Validación de instalaciones:** Comprueba que los directorios seleccionados existan y tengan la estructura esperada.
- **Detección de carpeta raíz:** Identifica automáticamente el directorio común de instalación de Riot Games.
- **Análisis de rutas:** Compara las rutas seleccionadas con las almacenadas en los archivos de configuración.
- **Vista previa de cambios:** Permite revisar las modificaciones antes de aplicarlas.
- **Copias de seguridad automáticas:** Crea respaldos antes de modificar los archivos de configuración.
- **Edición segura de YAML:** Actualiza únicamente las propiedades de las rutas necesarias.
- **Verificación posterior:** Comprueba que las nuevas rutas se hayan escrito correctamente.
- **Restauración automática:** Intenta recuperar los archivos originales si ocurre un error durante la reparación.
- **Interfaz oscura:** Diseño minimalista desarrollado con Windows Forms.

## Juegos compatibles

- League of Legends
- Teamfight Tactics

Ambos juegos deben encontrarse dentro de una misma carpeta principal.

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
3. Pulsa **Analyze Paths**.
4. Revisa las rutas detectadas y el directorio raíz.
5. Examina los cambios propuestos.
6. Confirma la reparación.
7. La aplicación crea una copia de seguridad y actualiza los archivos.
8. Finalmente, verifica las rutas modificadas.

Si ocurre algún error durante el proceso, la aplicación intenta restaurar los archivos originales.

## Copias de seguridad

Los respaldos se almacenan en:

```text
C:\ProgramData\Riot Games\Metadata\RiotPathRepair_Backups\
```

Cada reparación genera una carpeta independiente con fecha y hora, que contiene los archivos originales.

Las copias de seguridad existentes no se sobrescriben.

## Requisitos

- Windows 10 o Windows 11.
- .NET Framework 4.8.
- Archivos de League of Legends y Teamfight Tactics.

No requiere paquetes NuGet ni bibliotecas de terceros.

## Compilar desde el código fuente

Clona el repositorio:

```bash
git clone https://github.com/lfvgxx/RiotPathRepair.git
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

**Importante:** Se recomienda cerrar Riot Client y los juegos antes de realizar una reparación.

## Aviso legal

Riot Path Repair es un proyecto independiente de la comunidad y no está afiliado, respaldado ni asociado oficialmente con Riot Games.

League of Legends, Teamfight Tactics y Riot Games son marcas registradas de Riot Games, Inc.

El uso de esta herramienta es responsabilidad del usuario.

## Licencia

Este proyecto todavía no tiene una licencia definida.
