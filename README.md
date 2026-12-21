# Astropath

Juego de exploración del sistema solar para PC y Android. En Android, arrastra el dedo a izquierda o derecha para girar y hacia arriba o abajo para acelerar o frenar.

## Abrir el proyecto

1. Instala Unity **6000.6.3f1** y abre la carpeta del repositorio en Unity Hub. Para compilar el APK, instala también el módulo **Android Build Support**, junto con Android SDK, NDK y OpenJDK.
2. Importa **Breakable Asteroids**, **Detonator Explosion Framework**, **HiRezSpaceshipsCreatorFree** y **SpaceSkies Free** desde tus paquetes de Unity. Conserva las carpetas originales y sus archivos `.meta` para que se resuelvan las referencias a los modelos, materiales y sonidos.
3. Cierra el Editor después de importar Detonator. Desde la raíz del repositorio, aplica el parche de compatibilidad preparado para el paquete original con `git apply Support/Detonator-Unity6.patch`. Vuelve a abrir Unity y carga `Assets/_project/Scenes/Main.unity`.
4. Para generar un APK, activa el perfil Android en **File → Build Profiles**, desmarca **Export Project** y **Build App Bundle**, y pulsa **Build**.

La fuente ornamental Transcorner es opcional. Si dispones del archivo, colócalo en `Assets/_project/Resources/Fonts/Transcorner.ttf`. El juego utiliza una fuente alternativa si no está presente.

## Créditos gráficos

Mapas planetarios de [Solar System Scope](https://www.solarsystemscope.com/textures/), bajo [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Astropath los utiliza como texturas de sus planetas y satélites, con ajustes de importación de Unity.

Parte de las texturas planetarias y de satélites procede de [DeviantArt](https://www.deviantart.com/). La autoría y licencia dependen de cada recurso.

## Créditos musicales

- [Call To Adventure](https://www.scottbuckley.com.au/library/call-to-adventure/), de Scott Buckley, bajo [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Música de presentación y exploración.

## Fuentes astronómicas

- [NASA/JPL, parámetros físicos de satélites](https://ssd.jpl.nasa.gov/sats/phys_par/) y [elementos orbitales medios](https://ssd.jpl.nasa.gov/sats/elem/).
- [NASA Science, el sistema solar](https://science.nasa.gov/solar-system/) y [NASA NSSDC, datos de Plutón](https://nssdc.gsfc.nasa.gov/planetary/factsheet/plutofact.html).
- Disnomia: [Brown y Butler (2018), estimación del diámetro](https://arxiv.org/abs/1801.07221) y [Holler et al. (2021), órbita](https://arxiv.org/abs/2009.13733).

Las órbitas de los satélites están simplificadas para el juego y las fases iniciales son aproximadas.

Las formas de los pequeños satélites se aproximan mediante sus tres dimensiones físicas publicadas por NASA/NSSDC ([Marte](https://nssdc.gsfc.nasa.gov/planetary/factsheet/marsfact.html), [Júpiter](https://nssdc.gsfc.nasa.gov/planetary/factsheet/joviansatfact.html), [Saturno](https://nssdc.gsfc.nasa.gov/planetary/factsheet/saturniansatfact.html), [Neptuno](https://nssdc.gsfc.nasa.gov/planetary/factsheet/neptuniansatfact.html)). El relieve irregular es procedural y aproximado. Las dimensiones de Haumea siguen el modelo de la ocultación estelar de [Ortiz et al. (2017)](https://www.nature.com/articles/nature24051).
