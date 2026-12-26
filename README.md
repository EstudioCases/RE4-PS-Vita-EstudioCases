# Resident Evil 4 para PS Vita · Estudio Cases

**Doblaje en castellano en las cinemáticas, la radio y durante la partida.** Elige las voces de los ganados, activa o desactiva los subtítulos y juega con el esquema de mando que prefieras.

**[Descargar el instalador para Windows x64](https://github.com/EstudioCases/RE4-PS-Vita-EstudioCases/releases/latest/download/EstudioCases-RE4-Vita.exe)** · [Instalador 1.1.0](https://github.com/EstudioCases/RE4-PS-Vita-EstudioCases/releases/tag/v1.1.0) · [Parches sin conexión](https://github.com/EstudioCases/RE4-PS-Vita-EstudioCases/releases/tag/v1.0.0) · [Guía técnica](docs/tecnica.md)

![Instalador de Estudio Cases con selección de los dos discos de GameCube](docs/instalador.png)

**¿Ya tienes la versión anterior?** El instalador 1.1.0 estrena una portada panorámica y marca cada disco al reconocerlo. Los datos y el VPK son idénticos a los de la versión 1.0.0. Puedes conservar los parches descargados y seguir jugando sin reinstalar nada en la Vita.

## Antes de empezar

Necesitas **los dos discos de tu copia original de GameCube**, sin modificar, en formato ISO o GCM. Ambos deben ser de la misma región y de la revisión 0. No necesitas la edición de PS2, un VPK previo ni el SDK de Vita. Los parches incorporan las adaptaciones para la versión 1.0.2 del port de Catchuru Preto.

| Región | Identificador | Tamaño por disco |
| --- | --- | ---: |
| Europa, incluida España | G4BP08 | 1.459.978.240 bytes |
| América | G4BE08 | 1.459.978.240 bytes |
| Japón | G4BJ08 | 1.459.978.240 bytes |

El instalador comprueba el SHA-256 completo de cada imagen en tu PC. Puedes consultar [las seis huellas compatibles](assets/discs.txt). Un archivo RVZ, una imagen recortada o una edición modificada no pasan esta comprobación. Cambiar la extensión no convierte la imagen.

Usa Windows 10 u 11 de 64 bits con .NET Framework 4.8. Para la instalación completa, reserva **12 GB libres en el PC** además de los discos, y **8,5 GB en ux0** para una instalación nueva. La consola debe estar preparada para ejecutar homebrew, con VitaShell y los requisitos gráficos del port, incluida `libshacccg.suprx` si tu sistema la necesita. El instalador no modifica el sistema ni instala complementos.

## Instalación

1. Descarga y abre [EstudioCases-RE4-Vita.exe](https://github.com/EstudioCases/RE4-PS-Vita-EstudioCases/releases/latest/download/EstudioCases-RE4-Vita.exe). Basta con el EXE. Las descargas de código fuente son para desarrollo.
2. Selecciona o arrastra los dos discos, en cualquier orden. Confirma que utilizas tu propia copia y pulsa **Continuar**.
3. En una instalación nueva deja marcadas **Datos y doblaje** y **Aplicación VPK**. Elige una carpeta del PC. Los archivos se guardan en `RE4 - Estudio Cases`.
4. Si quieres copiarlo directamente a la consola, sigue el apartado USB. Si prefieres hacerlo después, pulsa **Generar archivos**.
5. Espera al mensaje de verificación. El programa descarga desde GitHub los parches que necesite. Tus discos se leen en local y no se envían a ningún servidor.

| Selección | Descarga máxima | Resultado |
| --- | ---: | --- |
| Datos y VPK | 3,42 GB | Instalación completa de 7,89 GB |
| Solo datos | 3,39 GB | 35 archivos para usar con el VPK de esta edición |
| Solo VPK | 33 MB | Aplicación de 42,6 MB para actualizar una instalación compatible |

### Transferencia con VitaShell por USB

Cierra el juego y conserva una copia de las partidas antes de actualizar. Selecciona el almacenamiento correspondiente a **ux0** en VitaShell, activa el USB y conecta la consola. En el instalador marca **Transferir también a PS Vita por USB**. Comprueba la unidad detectada y pulsa **Generar y transferir**.

- **Primera instalación.** Cuando termine, expulsa la unidad en Windows, sal del modo USB y abre `ux0:VPK/RE4_Vita_EstudioCases_v1.0.2.vpk` en VitaShell. Confirma la instalación para crear la burbuja.
- **Actualización.** Si seleccionaste el VPK y se reconoce la burbuja compatible `RE4GC0001`, se respaldan los archivos que van a cambiar en `Respaldo-Vita-…`, dentro de la carpeta de salida del PC. El instalador verifica los datos y actualiza la aplicación. Conserva la burbuja anterior. Si detecta una edición incompatible, se detiene.
- **Copia manual.** Copia solo las carpetas `data` y `VPK` de la salida a la raíz de `ux0`. Deben quedar juntos `ux0:data/re4gc/data.pak` y `ux0:data/re4gc/eces.pak`. Confirma el VPK en VitaShell. La carpeta `Parches` se queda en el PC.

Se omiten archivos idénticos y se conservan las partidas y los ajustes. No desconectes la consola durante la transferencia. Si el programa no identifica una Vita, puedes completar la generación en el PC desmarcando USB.

## Dentro del juego

Elige **Español** en el selector de idioma del port para los textos. El sonido se elige por separado en el menú de Estudio Cases. En futuros arranques pulsa **SELECT** durante el logo. También puedes abrir el selector manteniendo **L + R** en Opciones desde el título o la pausa.

| Opción | Valores |
| --- | --- |
| Audio | Castellano o inglés |
| Zombis | Doblados u originales, disponible al elegir castellano |
| Subtítulos | Activados o desactivados |
| Mando | PS3, japonés o del juego |

Usa la cruceta para elegir y cambiar valores. En el selector, **×** guarda y **○** cancela. Si cambias el audio, las voces de los enemigos o el mando desde la partida, guarda y vuelve a abrir el juego. El ajuste de subtítulos se aplica al siguiente diálogo compatible. Se conservan la radio, los textos interactivos, las pistas y los textos integrados en la imagen.

En el perfil PS3, **□** sirve para actuar y disparar, **×** para correr y recargar, **R** para apuntar, **L** para el cuchillo, **○** para las órdenes a Ashley y **△** para el mapa. START abre el inventario y SELECT abre Opciones.

## Descarga interrumpida o instalación sin conexión

Vuelve a elegir la misma carpeta para reutilizar los archivos verificados y reanudar las descargas compatibles. También puedes obtener los [parches de la versión 1.0.0](https://github.com/EstudioCases/RE4-PS-Vita-EstudioCases/releases/tag/v1.0.0) y colocarlos junto al EXE. Para una instalación completa son los cuatro archivos `.ecp` y `Castellano.ecvoz`. Para generar solo la aplicación basta con `Aplicacion.ecp` y ambos discos.

## Créditos y uso

Resident Evil 4 pertenece a sus titulares. Port para PS Vita de **Catchuru Preto**, versión 1.0.2. Doblaje, integración, menú, adaptaciones de mando e instalador de **Estudio Cases**. Proyecto independiente, sin afiliación oficial con Capcom, Nintendo ni Sony Interactive Entertainment.

Se publican el instalador, sus fuentes y parches de diferencias. Los parches incluyen adaptaciones específicas del port y del doblaje. Utiliza únicamente copias y materiales que estés autorizado a usar. La comprobación de los discos acredita compatibilidad técnica. No otorga derechos de redistribución sobre el juego ni sobre el resultado. No compartas imágenes de disco, archivos generados ni partidas en las incidencias.

[Comunicar un problema](https://github.com/EstudioCases/RE4-PS-Vita-EstudioCases/issues) · Indica región, sistema y paso en el que se produjo el fallo.
