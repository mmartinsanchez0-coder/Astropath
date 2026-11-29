# Astropath

Juego de exploración del sistema solar para PC y Android. En Android, inclina el móvil para girar y arrastra hacia arriba o hacia abajo sobre la consola de la cabina para acelerar o frenar.

## Abrir el proyecto

1. Instala Unity **6000.6.3f1** y abre la carpeta del repositorio en Unity Hub. Para compilar el APK, instala también el módulo **Android Build Support**, junto con Android SDK, NDK y OpenJDK.
2. Importa **Breakable Asteroids**, **Detonator Explosion Framework**, **HiRezSpaceshipsCreatorFree** y **SpaceSkies Free** desde tus paquetes de Unity. Conserva las carpetas originales y sus archivos `.meta` para que se resuelvan las referencias a los modelos, materiales y sonidos.
3. Cierra el Editor después de importar Detonator. Desde la raíz del repositorio, aplica el parche de compatibilidad preparado para el paquete original con `git apply Support/Detonator-Unity6.patch`. Vuelve a abrir Unity y carga `Assets/_project/Scenes/Main.unity`.
4. Para generar un APK, activa el perfil Android en **File → Build Profiles**, desmarca **Export Project** y **Build App Bundle**, y pulsa **Build**.

La fuente ornamental Transcorner es opcional. Si dispones del archivo, colócalo en `Assets/_project/Resources/Fonts/Transcorner.ttf`. El juego utiliza una fuente alternativa si no está presente.

## Créditos gráficos

Mapas planetarios de [Solar System Scope](https://www.solarsystemscope.com/textures/), bajo [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Astropath los utiliza como texturas de sus planetas y satélites, con ajustes de importación de Unity.
