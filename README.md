# ReNombra v1.2.1 — Renombrar archivos por lote (Windows)

Programa para Windows 10/11 que renombra muchos archivos a la vez, con vista
previa antes de aplicar. Nada se renombra sin que lo veas primero en la lista.

**Creado por Nous Logic — nouslogic.xyz**

Página del proyecto: https://utilidades.nouslogic.xyz/renombraviva

## Descargar

**[Descargar ReNombra v1.2.1 para Windows](https://github.com/AngelRM1/re-nombra/releases/download/v1.2.1/ReNombra-v1.2.1.zip)**
(ZIP con `ReNombra.exe`, un solo archivo, sin instalación ni .NET instalado).

Como el exe no lleva firma digital, Windows SmartScreen puede mostrar un
aviso al abrirlo la primera vez: pulsa **Más información** →
**Ejecutar de todas formas**.

## Lo que hace

### 1. Archivos

Agrega archivos (botón, carpeta completa o arrastrando archivos/carpetas a
la lista). Puedes subir/bajar archivos en la lista: el orden es el orden del
incremento.

### 2. Nombre base — de dónde sale el nombre

- **Texto que escribo:** el nombre nuevo que escribas.
- **Nombre original del archivo:** se conserva el nombre que ya tiene cada
  archivo y solo se le agrega el incremento y lo demás.
- **Archivo de texto importado:** un archivo `.txt` con un nombre por línea;
  la línea 1 es para el primer archivo de la lista, la 2 para el segundo, etc.
- **Metadatos del archivo (EXIF / MP3):** fotos por su fecha EXIF, música por
  artista y título de la etiqueta MP3, o automático según el tipo de archivo.
  Si un archivo no tiene metadatos, se omite y la columna Estado lo dice.
- **Fecha del archivo:** agrega la fecha de creación o de modificación, en
  formato `AAAA-MM-DD`, `AAAAMMDD`, `DD-MM-AAAA` o `AAAA-MM-DD_HHmmss`,
  antes o después del nombre.

### 3. Incremento y separador

- **Separador:** guion `-`, guion bajo `_`, punto `.` o sin nada.
- **Incremento:** numérico (1, 2, 3…), número romano (I, II, III…) o
  abecedario (A, B, C… Z, AA, AB…), con **valor inicial** y **paso**
  (de cuánto en cuánto). El romano va de I a MMMCMXCIX (1–3999); el
  abecedario acepta como inicio cualquier letra o letras (C, AA…).
- **Ceros a la izquierda** (solo numérico): con 3 dígitos, `Foto-001.jpg`.
  También puedes escribir el inicio con ceros y la cadena crece sola:
  empieza en `000` → `000, 001, 002…`; empieza en `007` → `007, 008, 009, 010…`.
- **Minúsculas** (romano/abecedario): `foto-iii.jpg`, `foto-aa.jpg`.
- **Texto después del consecutivo:** texto que va después del número, unido
  con el separador. Con base `Foto`, separador `-` y texto `Final`:
  `Foto-1-Final.jpg`, `Foto-2-Final.jpg`. (El sufijo de la sección 4 sigue
  pegado directo, sin separador, para cosas como `Foto-1 (copia).jpg`.)

### 4. Editar el nombre

- **Buscar y reemplazar:** cambia una palabra en todos los nombres a la vez
  (ej. `IMG` → `Foto`), con opción de distinguir mayúsculas y minúsculas.
- **Prefijo y sufijo:** texto al inicio o al final del nombre.
- **Mayúsculas:** todo en mayúsculas, todo en minúsculas, o Primera Letra De
  Cada Palabra.
- **Limpieza:** quitar espacios dobles, quitar acentos (`Canción` → `Cancion`,
  `ñ` → `n`), cambiar espacios por guiones, quitar caracteres raros (se
  conservan letras, números, espacio, `- _ . ( ) [ ]`).
- **Extensión:** conservar la original, pasarla a minúsculas o a mayúsculas,
  cambiarla por otra (ej. `.jpg` → `.png`) o quitarla. Solo cambia el nombre,
  **no convierte el contenido del archivo**: si cambias o quitas la extensión,
  el programa te avisa antes de aplicar.

### 5. ¿Qué hacer?

- **Renombrar los archivos originales**, en su misma carpeta.
- **Hacer una copia y renombrar las copias**, sin tocar los originales:
  en una **carpeta automática** junto a los archivos
  (`Renombrados_AAAA-MM-DD_HHmmss`) o en una **carpeta que tú elijas**.

### 6. Perfiles e historial

- **Perfiles:** guarda el patrón completo (todos los ajustes) con un nombre
  y reutilízalo después. Se guardan en `%AppData%\ReNombra\perfiles`.
- **Historial:** cada operación queda registrada (últimas 20) y se puede
  deshacer desde el botón **Historial…** aunque cierres el programa. El
  botón **Deshacer último cambio** revierte la última operación de la sesión.

## Barra de progreso y avisos durante el proceso

Debajo de las configuraciones hay una **barra de progreso** que muestra el
avance archivo por archivo (`Procesando 3 de 20: Foto-3-Final.jpg`) y un botón
**Detener proceso**.

Mientras se procesan los archivos:

- Si intentas **cerrar el programa**, te avisa de que se detendrá todo y te
  pide confirmación. Los archivos ya procesados quedan como están y el resto
  no se procesa.
- Si **cambias una configuración**, te avisa igual y te pregunta si detienes
  todo el proceso. Si dices que no, el proceso sigue con el patrón original.
- Lo ya procesado queda guardado en el Historial, así que se puede deshacer
  aunque el proceso se haya detenido a la mitad.

## Orden en que se arma el nombre

Origen de la base → buscar y reemplazar → fecha del archivo → prefijo y
sufijo → consecutivo → texto después del consecutivo → mayúsculas y limpieza
(sobre el texto, no sobre el consecutivo) → extensión. La vista previa
muestra el resultado exacto.

## Ejemplos

| Ajustes | Resultado |
|---|---|
| Nombre `Foto`, `-`, numérico desde 1 | `Foto-1.jpg`, `Foto-2.jpg` |
| Buscar `IMG` → `Foto`, prefijo `MX-`, numérico desde 5, paso 5, 3 dígitos | `MX-Foto_005.jpg`, `MX-Foto_010.jpg` |
| Nombre `Capítulo`, `.`, romano desde I | `Capítulo.I.pdf`, `Capítulo.II.pdf` |
| Mantener original, `-`, abecedario desde C | `Mis vacaciones-C.jpg`, `Mis vacaciones-D.jpg` |
| Metadatos automático, `-`, numérico desde 1 (foto con EXIF 2026-01-15) | `2026-01-15-1.jpg` |
| Metadatos automático, `-`, numérico desde 1 (MP3 con etiqueta) | `El Artista - Mi Canción-1.mp3` |
| Fecha de modificación después, formato `AAAA-MM-DD` | `Foto-2026-12-10-1.jpg` |
| Quitar acentos + espacios a guiones, nombre original | `Mi-Cancion-1.jpg` |
| Extensión a minúsculas | `Foto-1.jpg` (antes `Foto-1.JPG`) |
| Texto después del consecutivo `Final` | `Foto-1-Final.jpg`, `Foto-2-Final.jpg` |
| Empieza en `000` | `Foto-000.jpg`, `Foto-001.jpg`, `Foto-002.jpg` |
| Empieza en `007` | `Foto-007.jpg`, `Foto-008.jpg`, `Foto-009.jpg`, `Foto-010.jpg` |
| Quitar extensión | `Foto-1` (antes `Foto-1.jpg`) |

## Reglas honestas

- Nunca sobrescribe: si el nombre destino ya existe, ese archivo se omite y
  queda registrado en el registro de abajo.
- Si dos archivos del lote terminarían con el mismo nombre, el segundo se
  omite (la columna Estado lo dice antes de aplicar).
- El romano solo existe del 1 al 3999; si el incremento se pasa, esos archivos
  se omiten y se avisa.
- EXIF solo se lee de fotos JPEG (`.jpg`, `.jpeg`, `.tif`, `.tiff`); las
  etiquetas solo de MP3 (ID3v2 o ID3v1). PNG y otros formatos no dan fecha EXIF.
- Cambiar la extensión no convierte el archivo: solo cambia su nombre.
- Todo es local: no se sube ningún dato a ningún sitio. No pide permisos de
  administrador. Perfiles e historial viven en `%AppData%\ReNombra`.

## Instalar y probar en tu PC

1. Descomprime `ReNombra-v1.2.1.zip` y abre `ReNombra.exe` (un solo
   archivo, no necesita instalación ni .NET instalado).
2. Copia 3–4 archivos de prueba a una carpeta aparte y agrégalos.
3. Prueba: nombre `Prueba`, separador `-`, numérico desde 1 → la vista previa
   debe mostrar `Prueba-1`, `Prueba-2`… Pulsa **Renombrar archivos** y
   comprueba que quedaron así.
4. Prueba **buscar y reemplazar**: busca `Prueba`, reemplaza por `Foto`.
5. Prueba **"Hacer una copia"** con carpeta automática: los originales deben
   quedar intactos y las copias en `Renombrados_…`. Marca **"Elegir
   carpeta"**: el campo de ruta y el botón **Examinar** deben verse completos
   en la misma fila.
6. Prueba **metadatos**: agrega una foto tomada con el celular y elige
   "Metadatos del archivo" → el nombre debe ser su fecha EXIF. Agrega un MP3
   con artista y título → debe quedar `Artista - Título`.
7. Prueba **perfiles**: arma un patrón, guárdalo con un nombre, cambia los
   ajustes y vuelve a elegir el perfil: los ajustes deben volver.
8. Prueba **historial**: renombra algo, cierra el programa, ábrelo y pulsa
   **Historial…** → **Deshacer seleccionado**: el archivo debe volver a su
   nombre original.
9. Pulsa **Deshacer último cambio** y comprueba que vuelve todo atrás.
10. Prueba el **texto después del consecutivo**: escribe `Final` en la
    sección 3 → debe quedar `Foto-1-Final.jpg`.
11. Prueba los **ceros**: en "Empieza en" escribe `000` → la vista previa
    debe mostrar `Foto-000`, `Foto-001`, `Foto-002`…
12. Prueba la **barra de progreso**: renombra muchos archivos (o copias
    grandes) y mira el avance debajo de las configuraciones. Durante el
    proceso, intenta cerrar la ventana: debe avisarte de que se detendrá
    todo. Cambia también una configuración durante el proceso: debe
    avisarte igual. El botón **Detener proceso** para todo a la mitad y lo
    ya hecho se puede deshacer desde el Historial.

## Compilar

Requisitos: .NET 8 SDK.

```powershell
cd src
dotnet publish -r win-x64 -c Release -o ../publish
```

O en Linux con el SDK en `~/dotnet`:

```bash
./src/build.sh
```

La salida es un solo archivo: `publish/ReNombra.exe` (autocontenido).

## Verificación de la lógica (hecha en 2026-12-14)

La lógica (`src/Renamer.cs` y `src/MetadataReader.cs`) y los almacenes
(`src/Profiles.cs`, `src/History.cs`) se probaron con 79 casos en consola y
todos pasaron: romanos, abecedario, mayúsculas, limpieza, buscar y
reemplazar, fechas, pipeline completa, texto después del consecutivo,
consecutivo que empieza con ceros (`000` → `000, 001, 002…`, crece a `1000`
sin romperse), quitar extensión, EXIF real de un JPEG, ID3v2 e ID3v1
reales de MP3, perfiles (guardar/cargar/borrar) y deshacer del historial
para renombrado y para copia. Lo que solo se puede verificar en tu PC real:
la ventana, la barra de progreso en vivo, los avisos al cerrar o cambiar una
configuración durante el proceso, el arrastrar y soltar, y el
renombrado/copia sobre archivos reales.

## Historial

- **v1.2.1 (2026-12-14):** el proyecto se llama **ReNombra** (antes
  RenombraViva, nombre elegido por Rodríguez). Título, exe y carpeta de
  datos actualizados; los perfiles y el historial de `%AppData%\RenombraViva`
  se copian solos a `%AppData%\ReNombra` la primera vez que se abre.
- **v1.2.0 (2026-12-14):** texto después del consecutivo (unido con el
  separador, ej. `Foto-1-Final.jpg`); el consecutivo numérico puede empezar
  con ceros escritos (`000` → `000, 001, 002…`; `007` → `007, 008, 009,
  010…`); la extensión también se puede quitar (cambiarla ya se podía desde
  v1.1.0, sección 4); barra de progreso debajo de las configuraciones con
  botón Detener proceso; si cierras el programa o cambias una configuración
  durante el proceso, avisa de que se detendrá todo y pide confirmación (lo
  ya procesado queda en el Historial y se puede deshacer).
- **v1.1.0 (2026-12-10):** los 10 puntos: buscar y reemplazar, prefijo y
  sufijo, mayúsculas/minúsculas, limpieza de nombres, fecha del archivo,
  metadatos EXIF/ID3, importar nombres desde .txt, perfiles guardados,
  historial con deshacer entre sesiones, cambiar extensión en lote. Ventana
  reorganizada en 6 secciones y logo dentro de la ventana.
- **v1.0.2 (2026-12-10):** corregido el campo Examinar oculto: en v1.0.1 el
  panel de las opciones de destino tapaba el campo de ruta y el botón
  Examinar (solo se asomaba su borde derecho); ahora campo y botón viven
  dentro del panel, en la fila de "Elegir carpeta:". Logo integrado en la
  ventana, a la izquierda del título.
- **v1.0.1 (2026-12-10):** corregido el fallo de la sección "¿Qué hacer?":
  las radios de destino estaban en el mismo contenedor que
  Renombrar/Copiar, así que WinForms las trataba como un solo grupo y al
  elegir destino se desmarcaba "Hacer una copia" y se deshabilitaba todo.
  Ahora van en su propio panel y cada grupo es independiente. Nuevo icono:
  hoja con A → B en teal.
- **v1.0.0 (2026-12-09):** primera versión. Nombre nuevo o mantener el
  original, separador (`.`, `-`, `_`, sin nada), incremento numérico/romano/
  abecedario con inicio y paso, renombrar originales o copiar a carpeta
  automática o elegida, vista previa, deshacer.
