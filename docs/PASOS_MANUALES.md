# Pasos manuales — Brecha AR

## 0. Paquetes y configuración Android

1. Abre el proyecto `T:\proyectos\FinalRV` con Unity 6.6.8f1 y espera a que termine la importación.
2. Ejecuta **Brecha AR > 0. Instalar paquetes y configurar Android**. El proyecto inicial no declaraba AR Foundation ni ARCore; las carpetas locales encontradas en `T:\proyectos\RA\Library\PackageCache` son ambas versión **6.6.2**. El menú las agrega sin solicitar una descarga explícita.
3. Espera la resolución de paquetes y la recompilación. En Package Manager confirma AR Foundation, ARCore XR Plugin y XR Plug-in Management; en Console revisa manualmente que no queden errores rojos.
4. En **Edit > Project Settings > XR Plug-in Management > Android**, comprueba que ARCore esté marcado y **Initialize XR on Startup** activado. El menú intenta configurarlos mediante `XRPackageMetadataStore`; si no pudo encontrarlos, actívalos aquí.
5. Comprueba en **Player > Android**: orientación Portrait, IL2CPP, ARM64, API mínima 24, Auto Graphics API desactivado y OpenGLES3 como única API, compañía `INACAP`, producto `BrechaAR` e identificador `com.inacap.brechaar`.

Si el menú informa que no encuentra una carpeta o archivo local, no agregues una dependencia de registro ni descargues una versión distinta. Obtén el paquete offline correcto (6.6.2) y déjalo como carpeta con `package.json` o `.tgz` bajo `T:\proyectos\RA`; vuelve a ejecutar el menú. Si el agregado local falla, revisa el mensaje de Package Manager en Console y conserva el manifest actual hasta resolverlo.

## Escena y referencias AR

1. Espera a que Unity termine de recompilar después de instalar los paquetes.
2. Abre la escena disponible, `Assets/Scenes/SampleScene.unity`.
3. Ejecuta primero **Brecha AR > Aplicar materiales a los modelos**.
4. Ejecuta después **Brecha AR > Construir escena**. El menú crea o completa la configuración en la escena abierta y la guarda. Si el nombre final debe ser `EscenaJuego`, usa **File > Save As** y guárdala como `Assets/Scenes/EscenaJuego.unity`.
5. Los pósters `PosterPortal.jpg` y `PosterEstacion.jpg` ya fueron creados en `Assets/Targets` con formato A4 horizontal, 2970 × 2100 píxeles y alta resolución.
6. Crea una **XR Reference Image Library** en Project (clic derecho) > **Create > XR > Reference Image Library**.
7. Añade los pósters y asigna los nombres exactos `PosterPortal` y `PosterEstacion`.
8. Activa tamaño físico y establece **0.297 m de ancho × 0.210 m de alto** (A4 horizontal).
9. Arrastra la librería al único **AR Tracked Image Manager** de `XR Origin`. Deja vacío **Tracked Image Prefab**.
10. Revisa la jerarquía creada: `AR Session`; `XR Origin > Camera Offset > Main Camera > Arma > PuntoFogonazo`; `GameSystems`; `Canvas`; y `EventSystem` con **Input System UI Input Module**. `Main Camera` debe tener el tag `MainCamera`.
11. Revisa que `GameSystems` tenga `GameManager`, `PortalPlacer`, `RechargeStation`, `PlayerWeapon`, `DamageFlash` y `AudioSource`.
12. La escena de partida usa `GameManager`, `PortalPlacer`, `RechargeStation`, `EnemySpawner`, `Enemy`, `PlayerWeapon`, `PortalCore` y `DamageFlash`.

## Modelos, audio y efectos

1. `Aplicar materiales a los modelos` crea los materiales de `Assets/Materials/Brecha` y intenta asignarlos a los archivos OBJ importados.
2. `Construir escena` crea los prefabs `Assets/Prefabs/Portal.prefab`, `Explorador.prefab` y `DronPlatillo.prefab`, reemplazando los marcadores provisionales por los modelos OBJ incluidos.
3. En **Prefab Mode**, ajusta solo si hace falta: portal aproximadamente 1 m de alto, núcleo aproximadamente 0.4 m y colliders de explorador/dron cubriendo el modelo.
4. Conserva la capa `Enemigos` en enemigos y núcleo. El arma debe mantener como capas objetivo `Enemigos`.
5. `Construir escena` asigna `Disparo.wav` al `AudioSource` de `GameSystems` y `PortalZumbido.wav` como bucle al portal.
6. Asigna manualmente los demás sonidos a sus eventos o crea campos/AudioSources según el comportamiento de los scripts:
   `Impacto.wav`, `ExplosionEnemigo.wav`, `Dano.wav`, `Recarga.wav`, `Victoria.wav` y `Derrota.wav`.
7. `PuntoFogonazo` incluye un `ParticleSystem` provisional. Puedes reemplazarlo por un efecto real de disparo y ajustar su posición.
8. Si el menú indica que TextMeshPro no está disponible, instala/importa TextMeshPro y sus **TMP Essential Resources**, y vuelve a ejecutar **Construir escena** para usar textos TMP.

## Assets agregados desde BrechaAR_Assets.zip

1. Se copiaron a `Assets/Models/Brecha` los OBJ de portal, núcleo, explorador, dron, arma y celda de energía. Todos usan eje Y hacia arriba y frente +Z.
2. Ejecuta primero **Brecha AR > Aplicar materiales a los modelos** y luego **Brecha AR > Construir escena**. El constructor reemplaza los marcadores provisionales por estos modelos y asigna el arma a la cámara.
3. Se copiaron los WAV a `Assets/Audio`. `Construir escena` asigna `Disparo.wav` al arma y `PortalZumbido.wav` como bucle al portal. Revisa y asigna manualmente los demás clips a los eventos que tenga cada script: `Impacto`, `ExplosionEnemigo`, `Dano`, `Recarga`, `Victoria` y `Derrota`.
4. Se copiaron `Mira.png` y `BotonDisparar.png` a `Assets/UI`. El constructor los importa como sprites y los usa en HUD y botón. Si vuelves a configurarlos manualmente, usa **Texture Type: Sprite (2D and UI)**.
5. Revisa `PuntoFogonazo` como hijo del arma en `(0, 0.004, 0.2)` y `PuntoSalida` en el portal a Z `0.1` con el eje Z azul hacia afuera.
6. El archivo `CeldaEnergia.obj` puede colocarse como decoración sobre el póster de la estación. El constructor no crea ni asigna ese objeto automáticamente.
7. En el importador OBJ conserva **Scale Factor = 1** si los tamaños no coinciden. No edites manualmente archivos `.meta` ni archivos bajo `Library` o `Temp`.

## Compilar e instalar en Android

1. Revisa la escena abierta y asigna la Reference Image Library al único `ARTrackedImageManager`.
2. Ejecuta **Build Settings** o **File > Build Profiles** y selecciona Android.
3. Añade `EscenaJuego.unity` a **Scenes in Build** y colócala en primer lugar. Si todavía la scene se llama `SampleScene`, guarda una copia como `Assets/Scenes/EscenaJuego.unity` y agrega esa ruta.
4. Revisa **XR Plug-in Management > Android** y los Player Settings configurados por el menú.
5. Conecta un dispositivo Android compatible con ARCore; activa las opciones de desarrollador y depuración USB si corresponde.
6. Selecciona **Build** o **Build And Run**, elige una carpeta de salida fuera de `Assets`, y prueba el reconocimiento de ambos pósters en buena iluminación y a su tamaño impreso.
7. Si Unity reporta que el dispositivo no admite ARCore, revisa la lista de dispositivos compatibles de Google y los requisitos de instalación de Google Play Services for AR.
