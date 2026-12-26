# Instalador 1.1.0 · Notas técnicas

El objetivo es producir la misma edición identificada como `RE4GC0001` para las tres regiones compatibles de GameCube. La aplicación de base es la adaptación de Catchuru Preto 1.0.2, compilación `7c3ad2fe`. La versión del instalador es independiente de la versión del port.

## Portada del instalador

La interfaz utiliza el logotipo PNG de Estudio Cases, la imagen panorámica de su edición de PS4 y el rótulo del port de Vita. La composición se incluye en el EXE. La portada se muestra también sin conexión y no cambia la presentación del juego.

## Qué se obtiene de cada fuente

1. El programa abre los dos discos en modo de lectura, identifica el número y la región, comprueba los 1.459.978.240 bytes de cada imagen y compara sus SHA-256 con [discs.txt](../assets/discs.txt). Mantiene abiertos los archivos durante la generación.
2. Los parches `.ecp` contienen instrucciones de copia, relleno y diferencias binarias sobre bloques de los discos. Las tres ediciones tienen referencias propias. Se leen de ambos discos 623.836.624 bytes de tramos coincidentes para el paquete principal, además de las referencias empleadas al aplicar diferencias. Los elementos específicos de la adaptación, como el ejecutable ARM, las conversiones de vídeo, los idiomas y las texturas de Vita, requieren las diferencias de la publicación.
3. `Aplicacion.ecp` permite preparar la aplicación en memoria. El instalador comprueba el SHA-256 de la base reconstruida, compone el menú, añade la presentación, aplica las rutinas ARM y empaqueta el VPK. Generar solo la aplicación no requiere descargar los datos.
4. `Datos-A.ecp` y `Datos-B.ecp` generan `data.pak`. `Recursos.ecp` completa los datos auxiliares. `Castellano.ecvoz` aplica diferencias a la base ya generada. Reutiliza el vídeo del port y proporciona los cambios de audio. Los cinco archivos adicionales del doblaje incluyen `eces.pak`, su geometría y los tres bancos auxiliares de idioma.
5. Cada archivo temporal se verifica antes de recibir su nombre definitivo. Las rutas, los tamaños y los SHA-256 se fijan en los manifiestos [patches.txt](../assets/patches.txt) y [files.txt](../assets/files.txt), integrados en el EXE. El lector de parches no admite rutas de destino suministradas por una descarga.

## Compilación en Windows

Las fuentes usan C# 5 y WPF con .NET Framework 4.8 de 64 bits. Desde la raíz del proyecto, en PowerShell, ejecuta el siguiente comando.

```powershell
.\build.ps1
```

El resultado se guarda en `dist\EstudioCases-RE4-Vita.exe`. La versión 1.1.0 reutiliza los [cinco parches publicados con 1.0.0](https://github.com/EstudioCases/RE4-PS-Vita-EstudioCases/releases/tag/v1.0.0). El instalador sigue utilizando sus mismas huellas SHA-256. Los dos módulos ARM se incluyen en `vpk`. Puedes [recompilarlos por separado con VitaSDK](../arm/README.md).

El EXE publicado no tiene firma Authenticode. Comprueba su SHA-256 con `Get-FileHash` y compáralo con `SHA256SUMS.txt` en la publicación. Los resultados de compilar el instalador en otro equipo pueden tener una huella diferente por los metadatos de compilación.

## Validación de una carpeta generada

```powershell
.\tests\Verificar.ps1 -Carpeta 'D:\Juegos\RE4 - Estudio Cases'
```

Para una instalación parcial, añade `-Modo Datos` o `-Modo VPK`. La prueba lee los archivos sin modificarlos.

| Resultado | Bytes | SHA-256 |
| --- | ---: | --- |
| VPK | 42.627.460 | `f745dd40e5dfce42740398e1acd6dcdf58d12c5aad6d7ed043d2bd968a769468` |
| data.pak | 3.040.116.736 | `e2a8c03fba1e20cd9a54c7e0e40f8eb846aca5cb50d67ddf1f3bb48f81d06b81` |
| eces.pak | 3.798.046.720 | `9216ac6c85274a79b12f55efcd6935e398d952ec435f3b5455d765943e0eaf30` |

## Cobertura y límites

- Se probaron tres parejas de discos originales de revisión 0. Cada una generó los 36 archivos con los mismos tamaños y huellas.
- El audio del juego utiliza dos variantes. Se adaptaron 121 de los 130 vídeos, incluidos dos avances con mezcla específica que pueden conservar restos de las voces originales. No se realizó una partida completa en cada región.
- La transferencia se probó en un destino local simulado, incluida la conservación de archivos idénticos y la actualización de los componentes conocidos de la burbuja. La detección automática del instalador queda pendiente de prueba con una consola física.
- La transferencia está limitada a dispositivos USB que se identifiquen como PS Vita de Sony y presenten las carpetas esperadas de ux0. Un lector de tarjetas o una unidad no reconocida requieren copia manual.
- La actualización conserva el identificador de la burbuja. Si el instalador detecta un archivo incompatible, no lo reemplaza. Los archivos que sí vaya a sustituir se respaldan antes. La copia de los tres componentes de la aplicación termina con el ejecutable. Una interrupción física puede dejar archivos temporales o una actualización parcial.
- Para volver a una edición anterior, utiliza tu VPK anterior y tu respaldo de la misma versión. Conserva `ux0:data/re4gc/card`, `estudiocases.cfg` y las partidas del sistema.
