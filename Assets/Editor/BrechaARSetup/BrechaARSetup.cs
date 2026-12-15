using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.XR.CoreUtils;
using UnityEngine.XR.ARFoundation;

public static class BrechaARSetup
{
    private const string EnemigosLayer = "Enemigos";
    private const string PortalPath = "Assets/Prefabs/Portal.prefab";
    private const string ExploradorPath = "Assets/Prefabs/Explorador.prefab";
    private const string DronPath = "Assets/Prefabs/DronPlatillo.prefab";
    private static bool tmpUnavailableWarned;

    [MenuItem("Brecha AR/Construir escena")]
    public static void ConstruirEscena()
    {
        int layer = AsegurarCapaEnemigos();
        if (layer < 0) return;

        AsegurarCarpeta("Assets/Targets");
        AsegurarCarpeta("Assets/Prefabs");
        GameObject exploradorPrefab = CrearPrefabEnemigo(ExploradorPath, "Explorador", PrimitiveType.Capsule, 2, 0.35f, 10, layer);
        GameObject dronPrefab = CrearPrefabEnemigo(DronPath, "DronPlatillo", PrimitiveType.Sphere, 1, 0.6f, 15, layer);
        GameObject portalPrefab = CrearPrefabPortal(PortalPath, layer);

        XROrigin origin = AsegurarOrigenAR(out Camera camara);
        ARTrackedImageManager imageManager = AsegurarImageManager(origin);
        Canvas canvas = AsegurarCanvas();
        EventSystem eventSystem = AsegurarEventSystem();
        GameObject arma = AsegurarArma(camara.transform);
        Transform puntoFogonazo = AsegurarHijo(arma.transform, "PuntoFogonazo");
        ParticleSystem efectoFogonazo = AsegurarEfectoFogonazo(puntoFogonazo);
        GameObject systems = AsegurarObjetoRaiz("GameSystems");
        AudioSource audioSource = AsegurarComponente<AudioSource>(systems);
        GameManager manager = AsegurarComponente<GameManager>(systems);
        PortalPlacer portalPlacer = AsegurarComponente<PortalPlacer>(systems);
        RechargeStation estacion = AsegurarComponente<RechargeStation>(systems);
        PlayerWeapon weapon = AsegurarComponente<PlayerWeapon>(systems);
        DamageFlash damageFlash = AsegurarComponente<DamageFlash>(systems);

        ConfigurarPrefabs(exploradorPrefab, dronPrefab, portalPrefab);
        Image destelloUI = ConstruirUI(canvas.transform, weapon, manager);
        if (destelloUI == null)
        {
            Debug.LogError("Brecha AR: no se pudo crear el HUD. Revisa Console y vuelve a ejecutar Construir escena.", systems);
            return;
        }
        ConfigurarScripts(imageManager, camara, puntoFogonazo, efectoFogonazo, audioSource, manager, portalPlacer, estacion, weapon, damageFlash, portalPrefab, destelloUI);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Scene activeScene = SceneManager.GetActiveScene();
        if (!string.IsNullOrEmpty(activeScene.path))
            EditorSceneManager.SaveScene(activeScene);

        EditorUtility.SetDirty(origin);
        EditorUtility.SetDirty(imageManager);
        EditorUtility.SetDirty(eventSystem);
        AssetDatabase.SaveAssets();
        Debug.Log("Brecha AR: escena y prefabs configurados. Revisa la jerarquía y asigna la Reference Image Library.", systems);
    }

    private static int AsegurarCapaEnemigos()
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");

        for (int i = 8; i < layers.arraySize; i++)
            if (layers.GetArrayElementAtIndex(i).stringValue == EnemigosLayer)
                return i;

        for (int i = 8; i < layers.arraySize; i++)
        {
            SerializedProperty layer = layers.GetArrayElementAtIndex(i);
            if (!string.IsNullOrEmpty(layer.stringValue)) continue;
            layer.stringValue = EnemigosLayer;
            tagManager.ApplyModifiedProperties();
            return i;
        }

        Debug.LogError("No hay capas de usuario disponibles para crear la capa Enemigos.");
        return -1;
    }

    private static XROrigin AsegurarOrigenAR(out Camera camara)
    {
        XROrigin origin = UnityEngine.Object.FindFirstObjectByType<XROrigin>();
        if (origin == null)
        {
            GameObject originObject = new GameObject("XR Origin (Mobile AR)");
            origin = originObject.AddComponent<XROrigin>();
        }

        Transform offset = origin.transform.Find("Camera Offset");
        if (offset == null)
        {
            GameObject offsetObject = new GameObject("Camera Offset");
            offset = offsetObject.transform;
            offset.SetParent(origin.transform, false);
        }

        camara = Camera.main;
        if (camara == null)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            camara = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
        }

        camara.gameObject.name = "Main Camera";
        camara.tag = "MainCamera";
        camara.transform.SetParent(offset, false);
        camara.transform.localPosition = Vector3.zero;
        camara.transform.localRotation = Quaternion.identity;
        camara.nearClipPlane = 0.1f;
        origin.Camera = camara;
        origin.CameraFloorOffsetObject = offset.gameObject;

        AsegurarComponente<ARCameraManager>(camara.gameObject);
        AsegurarComponente<ARCameraBackground>(camara.gameObject);

        if (UnityEngine.Object.FindFirstObjectByType<ARSession>() == null)
            new GameObject("AR Session").AddComponent<ARSession>();

        return origin;
    }

    private static ARTrackedImageManager AsegurarImageManager(XROrigin origin)
    {
        ARTrackedImageManager[] existentes = UnityEngine.Object.FindObjectsByType<ARTrackedImageManager>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        ARTrackedImageManager manager = origin.GetComponent<ARTrackedImageManager>();
        if (manager == null && existentes.Length > 0)
        {
            manager = existentes[0];
            manager.transform.SetParent(origin.transform, false);
            manager.gameObject.name = origin.gameObject.name;
        }
        if (manager == null) manager = origin.gameObject.AddComponent<ARTrackedImageManager>();

        foreach (ARTrackedImageManager extra in existentes)
            if (extra != null && extra != manager)
                UnityEngine.Object.DestroyImmediate(extra);

        SerializedObject serialized = new SerializedObject(manager);
        serialized.Update();
        SerializedProperty library = serialized.FindProperty("m_SerializedLibrary");
        if (library == null)
        {
            Debug.LogError("AR Tracked Image Manager no expone el campo Serialized Library.");
            return manager;
        }

        if (library.objectReferenceValue == null)
        {
            string[] libraries = AssetDatabase.FindAssets("t:XRReferenceImageLibrary", new[] { "Assets" });
            if (libraries.Length == 1)
            {
                string libraryPath = AssetDatabase.GUIDToAssetPath(libraries[0]);
                library.objectReferenceValue = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(libraryPath);
            }
            else if (libraries.Length > 1)
            {
                Debug.LogWarning("Hay varias Reference Image Library; asígnala manualmente al AR Tracked Image Manager.");
            }
        }

        SerializedProperty trackedPrefab = serialized.FindProperty("m_TrackedImagePrefab");
        if (trackedPrefab != null) trackedPrefab.objectReferenceValue = null;
        serialized.ApplyModifiedProperties();
        return manager;
    }

    private static GameObject AsegurarArma(Transform camera)
    {
        Transform arma = camera.Find("Arma");
        if (arma == null)
        {
            GameObject objectArma = new GameObject("Arma");
            arma = objectArma.transform;
            arma.SetParent(camera, false);
        }

        arma.localPosition = new Vector3(0.12f, -0.12f, 0.3f);
        arma.localRotation = Quaternion.identity;
        arma.localScale = Vector3.one;
        Transform punto = arma.Find("PuntoFogonazo");
        if (punto == null)
        {
            GameObject puntoObject = new GameObject("PuntoFogonazo");
            punto = puntoObject.transform;
            punto.SetParent(arma, false);
        }
        punto.localPosition = new Vector3(0f, 0.004f, 0.2f);
        foreach (Collider collider in arma.GetComponentsInChildren<Collider>(true))
            UnityEngine.Object.DestroyImmediate(collider);
        CargarModeloHijo(arma, "ModeloArma", "Assets/Models/Brecha/Arma.obj");
        return arma.gameObject;
    }

    private static Transform AsegurarHijo(Transform padre, string nombre)
    {
        if (padre == null) return null;
        Transform hijo = padre.Find(nombre);
        if (hijo != null) return hijo;
        GameObject objeto = new GameObject(nombre);
        objeto.transform.SetParent(padre, false);
        return objeto.transform;
    }

    private static void CargarModeloHijo(Transform padre, string nombreHijo, string ruta)
    {
        if (padre == null) return;
        Transform existente = padre.Find(nombreHijo);
        if (existente != null)
            UnityEngine.Object.DestroyImmediate(existente.gameObject);

        GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (modelo == null) return;

        GameObject instancia = PrefabUtility.InstantiatePrefab(modelo, padre) as GameObject;
        if (instancia == null) instancia = UnityEngine.Object.Instantiate(modelo, padre);
        instancia.name = nombreHijo;
        instancia.transform.SetParent(padre, false);
        instancia.transform.localPosition = Vector3.zero;
        instancia.transform.localRotation = Quaternion.identity;
        instancia.transform.localScale = Vector3.one;
    }

    private static ParticleSystem AsegurarEfectoFogonazo(Transform puntoFogonazo)
    {
        ParticleSystem efecto = puntoFogonazo.GetComponent<ParticleSystem>();
        if (efecto == null) efecto = puntoFogonazo.gameObject.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = efecto.main;
        main.duration = 0.12f;
        main.loop = false;
        main.startLifetime = 0.1f;
        main.startSpeed = 1.5f;
        main.startSize = 0.08f;
        main.maxParticles = 12;
        ParticleSystem.EmissionModule emission = efecto.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 5) });
        efecto.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        return efecto;
    }

    private static Canvas AsegurarCanvas()
    {
        Canvas canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            canvas = canvasObject.GetComponent<Canvas>();
        }

        canvas.gameObject.name = "Canvas";
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        AsegurarComponente<GraphicRaycaster>(canvas.gameObject);
        CanvasScaler scaler = AsegurarComponente<CanvasScaler>(canvas.gameObject);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    private static EventSystem AsegurarEventSystem()
    {
        EventSystem eventSystem = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject eventObject = new GameObject("EventSystem", typeof(EventSystem));
            eventSystem = eventObject.GetComponent<EventSystem>();
        }

        foreach (StandaloneInputModule modulo in eventSystem.GetComponents<StandaloneInputModule>())
            UnityEngine.Object.DestroyImmediate(modulo);

        InputSystemUIInputModule inputModule = AsegurarComponente<InputSystemUIInputModule>(eventSystem.gameObject);
        InputActionAsset actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
        if (actions != null) inputModule.actionsAsset = actions;
        return eventSystem;
    }

    private static GameObject AsegurarObjetoRaiz(string nombre)
    {
        GameObject objeto = GameObject.Find(nombre);
        return objeto != null ? objeto : new GameObject(nombre);
    }

    private static T AsegurarComponente<T>(GameObject objeto) where T : Component
    {
        T componente = objeto.GetComponent<T>();
        return componente != null ? componente : objeto.AddComponent<T>();
    }

    private static GameObject CrearPrefabPortal(string ruta, int layer)
    {
        return CrearOActualizarPrefab(ruta, "Portal", root =>
        {
            SetLayerRecursive(root, layer);
            EnemySpawner spawner = AsegurarComponente<EnemySpawner>(root);
            AudioSource zumbido = AsegurarComponente<AudioSource>(root);
            zumbido.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/PortalZumbido.wav");
            zumbido.loop = zumbido.clip != null;
            zumbido.playOnAwake = zumbido.clip != null;
            Transform modeloExistente = root.transform.Find("Modelo");
            if (modeloExistente != null)
                UnityEngine.Object.DestroyImmediate(modeloExistente.gameObject);
            CargarModeloHijo(root.transform, "Modelo", "Assets/Models/Brecha/PortalModelo.obj");

            Transform salida = root.transform.Find("PuntoSalida");
            if (salida == null)
            {
                GameObject punto = new GameObject("PuntoSalida");
                salida = punto.transform;
                salida.SetParent(root.transform, false);
            }
            salida.localPosition = new Vector3(0f, 0f, 0.1f);
            salida.localRotation = Quaternion.identity;

            Transform nucleoTransform = root.transform.Find("Nucleo");
            GameObject nucleoObject;
            if (nucleoTransform == null)
            {
                nucleoObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                nucleoObject.name = "Nucleo";
                nucleoObject.transform.SetParent(root.transform, false);
            }
            else nucleoObject = nucleoTransform.gameObject;

            nucleoObject.transform.localPosition = Vector3.zero;
            nucleoObject.transform.localScale = Vector3.one * 0.4f;
            nucleoObject.layer = layer;
            CargarModeloHijo(nucleoObject.transform, "ModeloNucleoReal", "Assets/Models/Brecha/Nucleo.obj");
            PortalCore core = AsegurarComponente<PortalCore>(nucleoObject);
            SetInt(core, "vidaMaxima", 30);
            nucleoObject.SetActive(false);
            SetObject(spawner, "nucleo", core);
            SetObject(spawner, "puntoSalida", salida);
        });
    }

    private static GameObject CrearPrefabEnemigo(string ruta, string nombre, PrimitiveType tipo, int vida, float velocidad, int puntos, int layer)
    {
        return CrearOActualizarPrefab(ruta, nombre, root =>
        {
            SetLayerRecursive(root, layer);
            Enemy enemigo = AsegurarComponente<Enemy>(root);
            SetInt(enemigo, "vida", vida);
            SetFloat(enemigo, "velocidad", velocidad);
            SetInt(enemigo, "puntos", puntos);

            string rutaModelo = nombre == "Explorador"
                ? "Assets/Models/Brecha/Explorador.obj"
                : "Assets/Models/Brecha/DronPlatillo.obj";
            Transform modeloExistente = root.transform.Find("Modelo");
            if (modeloExistente != null)
                UnityEngine.Object.DestroyImmediate(modeloExistente.gameObject);
            CargarModeloHijo(root.transform, "Modelo", rutaModelo);
            Transform modelo = root.transform.Find("Modelo");
            modelo.localPosition = nombre == "Explorador"
                ? Vector3.zero
                : new Vector3(0f, 0.45f, 0f);
            Collider collider = root.GetComponent<Collider>();
            if (collider == null)
                collider = root.AddComponent<CapsuleCollider>();
            collider.isTrigger = false;
            SetLayerRecursive(root, layer);
        });
    }

    private static GameObject CrearOActualizarPrefab(string ruta, string nombre, Action<GameObject> configurar)
    {
        GameObject cargado = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        bool existente = cargado != null;
        GameObject root = existente ? PrefabUtility.LoadPrefabContents(ruta) : new GameObject(nombre);
        root.name = nombre;
        configurar(root);
        GameObject guardado = PrefabUtility.SaveAsPrefabAsset(root, ruta);
        if (existente) PrefabUtility.UnloadPrefabContents(root);
        else UnityEngine.Object.DestroyImmediate(root);
        return guardado;
    }

    private static void ConfigurarPrefabs(GameObject explorador, GameObject dron, GameObject portal)
    {
        GameObject portalRoot = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(portal));
        EnemySpawner spawner = portalRoot.GetComponent<EnemySpawner>();
        SetObject(spawner, "exploradorPrefab", explorador.GetComponent<Enemy>());
        SetObject(spawner, "dronPrefab", dron.GetComponent<Enemy>());
        SetIntArray(spawner, "enemigosPorOleada", new[] { 5, 8, 12 });
        SetFloatArray(spawner, "intervalosPorOleada", new[] { 3f, 2.5f, 2f });
        SetFloatArray(spawner, "multiplicadoresPorOleada", new[] { 1f, 1.2f, 1.4f });
        SetFloat(spawner, "intervaloRefuerzos", 4f);
        EditorUtility.SetDirty(spawner);
        PrefabUtility.SaveAsPrefabAsset(portalRoot, AssetDatabase.GetAssetPath(portal));
        PrefabUtility.UnloadPrefabContents(portalRoot);

        GameObject exploradorRoot = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(explorador));
        SetInt(exploradorRoot.GetComponent<Enemy>(), "vida", 2);
        SetFloat(exploradorRoot.GetComponent<Enemy>(), "velocidad", 0.35f);
        SetInt(exploradorRoot.GetComponent<Enemy>(), "puntos", 10);
        PrefabUtility.SaveAsPrefabAsset(exploradorRoot, AssetDatabase.GetAssetPath(explorador));
        PrefabUtility.UnloadPrefabContents(exploradorRoot);

        GameObject dronRoot = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(dron));
        SetInt(dronRoot.GetComponent<Enemy>(), "vida", 1);
        SetFloat(dronRoot.GetComponent<Enemy>(), "velocidad", 0.6f);
        SetInt(dronRoot.GetComponent<Enemy>(), "puntos", 15);
        PrefabUtility.SaveAsPrefabAsset(dronRoot, AssetDatabase.GetAssetPath(dron));
        PrefabUtility.UnloadPrefabContents(dronRoot);
        AssetDatabase.SaveAssets();
    }

    private static Image ConstruirUI(Transform canvas, PlayerWeapon weapon, GameManager manager)
    {
        Transform hud = AsegurarHijo(canvas, "HUD");
        Component vida = CrearTexto(hud, "Vida", "Vida: 5", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(340f, 60f), 34, "TopLeft");
        Component municion = CrearTexto(hud, "Munición", "Munición: 12", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -85f), new Vector2(340f, 60f), 34, "TopLeft");
        Component puntaje = CrearTexto(hud, "Puntaje", "Puntaje: 0", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -146f), new Vector2(340f, 60f), 34, "TopLeft");
        Component oleada = CrearTexto(hud, "Oleada", "Oleada: --", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(340f, 60f), 34, "TopRight");

        Image mira = CrearImagen(hud, "Mira", new Color(1f, 1f, 1f, 0.9f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18f, 18f));
        mira.sprite = CargarSprite("Assets/UI/Mira.png");
        Image barraRecarga = CrearImagen(hud, "BarraRecarga", new Color(0.1f, 0.85f, 1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -32f), new Vector2(180f, 14f));
        barraRecarga.type = Image.Type.Filled;
        barraRecarga.fillMethod = Image.FillMethod.Horizontal;
        barraRecarga.fillAmount = 0f;

        GameObject botonDisparar = CrearBoton(hud, "BotónDisparar", "DISPARAR",
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-32f, 38f), new Vector2(260f, 180f));
        Image botonImagen = botonDisparar.GetComponent<Image>();
        botonImagen.sprite = CargarSprite("Assets/UI/BotonDisparar.png");
        Vincular(botonDisparar.GetComponent<Button>(), weapon.Disparar);

        Transform nucleoPanel = AsegurarHijo(hud, "PanelNúcleo");
        ConfigurarRect(nucleoPanel as RectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -220f), new Vector2(480f, 54f));
        Image barraNucleo = CrearImagen(nucleoPanel, "BarraNucleo", new Color(0.2f, 0.9f, 0.45f, 0.95f),
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        barraNucleo.type = Image.Type.Filled;
        barraNucleo.fillMethod = Image.FillMethod.Horizontal;
        barraNucleo.fillAmount = 1f;
        Image panelBg = nucleoPanel.GetComponent<Image>();
        if (panelBg == null) panelBg = nucleoPanel.gameObject.AddComponent<Image>();
        panelBg.color = new Color(0f, 0f, 0f, 0.45f);
        panelBg.raycastTarget = false;
        panelBg.transform.SetAsFirstSibling();

        Image destello = CrearImagen(hud, "Destello", new Color(1f, 0f, 0f, 0f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        destello.raycastTarget = false;

        Component mensaje = CrearTexto(hud, "TextoMensaje", "", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -290f), new Vector2(900f, 90f), 38, "Center");

        GameObject victoria = CrearPanelFin(hud, "PanelVictoria", "¡VICTORIA!", manager);
        GameObject derrota = CrearPanelFin(hud, "PanelDerrota", "DERROTA", manager);
        victoria.SetActive(false);
        derrota.SetActive(false);

        SetComponent(manager, "vidaTexto", vida);
        SetComponent(manager, "municionTexto", municion);
        SetComponent(manager, "puntajeTexto", puntaje);
        SetComponent(manager, "oleadaTexto", oleada);
        SetComponent(manager, "textoMensaje", mensaje);
        SetObject(manager, "canvas", canvas.GetComponent<Canvas>());
        SetObject(manager, "barraRecarga", barraRecarga);
        SetObject(manager, "barraNucleo", barraNucleo);
        SetObject(manager, "panelVictoria", victoria);
        SetObject(manager, "panelDerrota", derrota);

        return destello;
    }

    private static GameObject CrearPanelFin(Transform parent, string nombre, string titulo, GameManager manager)
    {
        Transform panel = AsegurarHijo(parent, nombre);
        if (panel == null) return null;
        Image fondo = panel.GetComponent<Image>();
        if (fondo == null) fondo = panel.gameObject.AddComponent<Image>();
        fondo.color = new Color(0f, 0f, 0f, 0.82f);
        ConfigurarRect(panel as RectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        CrearTexto(panel, "Titulo", titulo, new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(800f, 140f), 72, "Center");
        GameObject boton = CrearBoton(panel, "BotonReiniciar", "REINICIAR", new Vector2(0.5f, 0.35f), new Vector2(0.5f, 0.35f), Vector2.zero, new Vector2(360f, 110f));
        if (boton == null)
        {
            Debug.LogError("Brecha AR: no se pudo crear el botón de reinicio de " + nombre + ".");
            return panel.gameObject;
        }

        Button botonReiniciar = AsegurarComponente<Button>(boton);
        if (manager == null)
        {
            Debug.LogError("Brecha AR: no se encontró GameManager para vincular el botón de reinicio de " + nombre + ".");
            return panel.gameObject;
        }

        Vincular(botonReiniciar, manager.Reiniciar);
        return panel.gameObject;
    }

    private static GameObject CrearBoton(Transform parent, string nombre, string etiqueta, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
    {
        if (parent == null) return null;
        Transform existente = parent.Find(nombre);
        GameObject objeto = existente != null ? existente.gameObject : new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Button));
        if (existente == null) objeto.transform.SetParent(parent, false);
        ConfigurarRect(objeto.transform as RectTransform, anchorMin, anchorMax, position, size);
        Image image = AsegurarComponente<Image>(objeto);
        image.color = new Color(0.05f, 0.55f, 0.75f, 0.92f);
        Button button = AsegurarComponente<Button>(objeto);
        button.targetGraphic = image;
        CrearTexto(objeto.transform, "Texto", etiqueta, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 34, "Center");
        return objeto;
    }

    private static Image CrearImagen(Transform parent, string nombre, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
    {
        if (parent == null) return null;
        Transform existente = parent.Find(nombre);
        GameObject objeto = existente != null ? existente.gameObject : new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        if (existente == null) objeto.transform.SetParent(parent, false);
        ConfigurarRect(objeto.transform as RectTransform, anchorMin, anchorMax, position, size);
        Image image = AsegurarComponente<Image>(objeto);
        image.color = color;
        image.raycastTarget = false;
        Sprite sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        if (sprite != null) image.sprite = sprite;
        return image;
    }

    private static Component CrearTexto(Transform parent, string nombre, string contenido, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size, float fontSize, string alignment)
    {
        if (parent == null) return null;
        Transform existente = parent.Find(nombre);
        GameObject objeto = existente != null ? existente.gameObject : new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer));
        if (existente == null) objeto.transform.SetParent(parent, false);
        ConfigurarRect(objeto.transform as RectTransform, anchorMin, anchorMax, position, size);

        Type tmpType = BuscarTipo("TMPro.TextMeshProUGUI");
        Component texto = null;
        if (tmpType != null)
        {
            texto = objeto.GetComponent(tmpType) ?? objeto.AddComponent(tmpType);
            Text legacyExistente = objeto.GetComponent<Text>();
            if (legacyExistente != null) legacyExistente.enabled = false;
        }
        else
        {
            if (!tmpUnavailableWarned)
            {
                Debug.LogWarning("TextMeshPro no está disponible en este proyecto; se crearán textos UI heredados. Instala/importa TextMeshPro y vuelve a ejecutar Construir escena para obtener textos TMP.");
                tmpUnavailableWarned = true;
            }
            Text legacy = objeto.GetComponent<Text>();
            if (legacy == null) legacy = objeto.AddComponent<Text>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            legacy.font = font;
            legacy.alignment = ParseAlignment(alignment);
            legacy.fontSize = Mathf.RoundToInt(fontSize);
            legacy.color = Color.white;
            texto = legacy;
        }

        SetProperty(texto, "text", contenido);
        SetProperty(texto, "fontSize", fontSize);
        SetProperty(texto, "color", Color.white);
        SetEnumProperty(texto, "alignment", alignment);
        return texto;
    }

    private static TextAnchor ParseAlignment(string alignment)
    {
        switch (alignment)
        {
            case "TopLeft": return TextAnchor.UpperLeft;
            case "TopRight": return TextAnchor.UpperRight;
            default: return TextAnchor.MiddleCenter;
        }
    }

    private static void ConfigurarRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
    {
        if (rect == null) return;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(anchorMin.x == anchorMax.x ? anchorMin.x : 0.5f, anchorMin.y == anchorMax.y ? anchorMin.y : 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Vincular(Button button, UnityEngine.Events.UnityAction accion)
    {
        if (button == null) return;
        while (button.onClick.GetPersistentEventCount() > 0)
            UnityEventTools.RemovePersistentListener(button.onClick, 0);
        UnityEventTools.AddPersistentListener(button.onClick, accion);
    }

    private static Sprite CargarSprite(string ruta)
    {
        TextureImporter importer = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (importer != null && importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
    }

    private static void ConfigurarScripts(
        ARTrackedImageManager imageManager, Camera camara, Transform puntoFogonazo, ParticleSystem efectoFogonazo,
        AudioSource audioSource, GameManager manager, PortalPlacer portalPlacer, RechargeStation estacion,
        PlayerWeapon weapon, DamageFlash damageFlash, GameObject portalPrefab, Image destello)
    {
        SetObject(manager, "arma", weapon);
        SetInt(manager, "vidasIniciales", 5);
        SetObject(manager, "destello", damageFlash);
        SetObject(portalPlacer, "imageManager", imageManager);
        SetString(portalPlacer, "nombreImagen", "PosterPortal");
        SetObject(portalPlacer, "portalPrefab", portalPrefab);

        SetObject(estacion, "imageManager", imageManager);
        SetString(estacion, "nombreImagen", "PosterEstacion");
        SetObject(estacion, "arma", weapon);
        SetFloat(estacion, "tiempoParaRecargar", 1f);
        SetFloat(estacion, "enfriamiento", 4f);

        SetObject(weapon, "camara", camara);
        SetObject(weapon, "puntoFogonazo", puntoFogonazo);
        SetObject(weapon, "audioSource", audioSource);
        AudioClip disparo = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Disparo.wav");
        if (audioSource != null) audioSource.clip = disparo;
        SetObject(weapon, "efectoFogonazo", efectoFogonazo);
        SetInt(weapon, "cargadorMaximo", 12);
        SetFloat(weapon, "cadencia", 0.25f);
        int layer = LayerMask.NameToLayer(EnemigosLayer);
        SetInt(weapon, "capasObjetivo", 1 << layer);
        SetObject(damageFlash, "imagen", destello);
        EditorUtility.SetDirty(manager);
        EditorUtility.SetDirty(portalPlacer);
        EditorUtility.SetDirty(estacion);
        EditorUtility.SetDirty(weapon);
        EditorUtility.SetDirty(damageFlash);
    }

    private static void SetLayerRecursive(GameObject objeto, int layer)
    {
        objeto.layer = layer;
        foreach (Transform child in objeto.transform)
            SetLayerRecursive(child.gameObject, layer);
    }

    private static void AsegurarCarpeta(string ruta)
    {
        string[] partes = ruta.Split('/');
        string actual = partes[0];
        for (int i = 1; i < partes.Length; i++)
        {
            string siguiente = actual + "/" + partes[i];
            if (!AssetDatabase.IsValidFolder(siguiente))
                AssetDatabase.CreateFolder(actual, partes[i]);
            actual = siguiente;
        }
    }

    private static void SetObject(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
    {
        if (target == null) return;
        SetObject(new SerializedObject(target), propertyName, value);
    }

    private static void SetObject(SerializedObject serialized, string propertyName, UnityEngine.Object value)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
        {
            Debug.LogError("No se encontró el campo serializado '" + propertyName + "' en " + serialized.targetObject.GetType().Name + ".");
            return;
        }
        property.objectReferenceValue = value;
        serialized.ApplyModifiedProperties();
    }

    private static void SetComponent(UnityEngine.Object target, string propertyName, Component value)
    {
        if (target == null) return;
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
        {
            Debug.LogError("No se encontró el campo serializado '" + propertyName + "' en " + target.GetType().Name + ".");
            return;
        }
        property.objectReferenceValue = value;
        serialized.ApplyModifiedProperties();
    }

    private static void SetInt(UnityEngine.Object target, string propertyName, int value)
    {
        SetValue(target, propertyName, property => property.intValue = value);
    }

    private static void SetFloat(UnityEngine.Object target, string propertyName, float value)
    {
        SetValue(target, propertyName, property => property.floatValue = value);
    }

    private static void SetString(UnityEngine.Object target, string propertyName, string value)
    {
        SetValue(target, propertyName, property => property.stringValue = value);
    }

    private static void SetIntArray(UnityEngine.Object target, string propertyName, int[] values)
    {
        SetArray(target, propertyName, values.Length, (property, index) => property.GetArrayElementAtIndex(index).intValue = values[index]);
    }

    private static void SetFloatArray(UnityEngine.Object target, string propertyName, float[] values)
    {
        SetArray(target, propertyName, values.Length, (property, index) => property.GetArrayElementAtIndex(index).floatValue = values[index]);
    }

    private static void SetArray(UnityEngine.Object target, string propertyName, int count, Action<SerializedProperty, int> setElement)
    {
        if (target == null) return;
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null || !property.isArray)
        {
            Debug.LogError("No se encontró el arreglo serializado '" + propertyName + "' en " + target.GetType().Name + ".");
            return;
        }
        property.arraySize = count;
        for (int i = 0; i < count; i++) setElement(property, i);
        serialized.ApplyModifiedProperties();
    }

    private static void SetValue(UnityEngine.Object target, string propertyName, Action<SerializedProperty> setValue)
    {
        if (target == null) return;
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
        {
            Debug.LogError("No se encontró el campo serializado '" + propertyName + "' en " + target.GetType().Name + ".");
            return;
        }
        setValue(property);
        serialized.ApplyModifiedProperties();
    }

    private static Type BuscarTipo(string fullName)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(fullName);
            if (type != null) return type;
        }
        return null;
    }

    private static void SetProperty(Component target, string propertyName, object value)
    {
        PropertyInfo property = target.GetType().GetProperty(propertyName);
        if (property != null && property.CanWrite && property.PropertyType.IsInstanceOfType(value))
            property.SetValue(target, value);
    }

    private static void SetEnumProperty(Component target, string propertyName, string value)
    {
        PropertyInfo property = target.GetType().GetProperty(propertyName);
        if (property == null || !property.CanWrite || !property.PropertyType.IsEnum) return;
        if (property.PropertyType == typeof(TextAnchor))
        {
            property.SetValue(target, ParseAlignment(value));
            return;
        }
        string enumName = value == "TopLeft" ? "TopLeft" : value == "TopRight" ? "TopRight" : "Center";
        property.SetValue(target, Enum.Parse(property.PropertyType, enumName));
    }

}
