# Código para PS Vita

El instalador incorpora dos rutinas de Estudio Cases, compiladas para ARM. Puedes verificar su origen sin disponer del juego. El proceso de verificación funciona en un directorio temporal y no sustituye los recursos de la distribución.

## Reproducir la compilación

Necesitas Python 3.9 o posterior y VitaSDK con los binarios de ARM en la carpeta `bin`. La versión comprobada de `arm-vita-eabi-gcc` es la 15.2.0. Define `VITASDK` con la ruta de instalación de tu SDK y ejecuta el siguiente comando desde la raíz del proyecto.

```sh
python arm/verificar.py
```

El script compila, enlaza y compara cada byte de las dos rutinas con los recursos de `vpk/`. Una versión diferente del compilador puede generar instrucciones distintas. La verificación falla si el resultado cambia.

| Recurso | Bytes | Función |
| --- | ---: | --- |
| `menu.ec` | 8 130 | Presentación, doble búfer, menú, preferencias, perfiles de mando y selección de los archivos de audio |
| `botones.ec` | 3 280 | Adaptación de los indicadores del mando durante la partida |

## Datos locales

`face.h` solo fija el espacio necesario al enlazar. Las matrices vacías quedan fuera de los recursos distribuidos. El instalador calcula las métricas y los píxeles de los glifos desde los datos que aporta el usuario. En `glue.s` y `label.s` las instrucciones que se desplazan se dejan en blanco para recuperarlas directamente de la copia local.

`datos.h` identifica las posiciones y tamaños de la variante de voces con enemigos originales. `rt_data.h` contiene tamaños, identificadores de comprobación y coordenadas de botones. El instalador necesita la versión exacta de los archivos ya que estas posiciones son específicas de esa edición.
