using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
using UnityEngine.Rendering;

public static class BrechaARPackages
{
    private const string PackageRoot = @"T:\proyectos\RA";
    private const string FoundationId = "com.unity.xr.arfoundation";
    private const string ArcoreId = "com.unity.xr.arcore";
    private const string PendingKey = "BrechaAR.PendingLocalPackages";
    private const string ArcoreLoader = "UnityEngine.XR.ARCore.ARCoreLoader";

    private static AddRequest addRequest;
    private static string currentStep;

    [MenuItem("Brecha AR/0. Instalar paquetes y configurar Android")]
    public static void InstalarYConfigurar()
    {
        Dictionary<string, string> manifest = LeerDependencias();
        string versionFoundation;
        string versionArcore;
        bool tieneFoundation = manifest.TryGetValue(FoundationId, out versionFoundation);
        bool tieneArcore = manifest.TryGetValue(ArcoreId, out versionArcore);

        if (tieneFoundation && tieneArcore)
        {
            AvisarVersiones(versionFoundation, versionArcore);
            ConfigurarAndroid();
            return;
        }

        List<string> pasos = new List<string>();
        if (!tieneArcore) pasos.Add(CrearPaso(ArcoreId));
        if (!tieneFoundation) pasos.Add(CrearPaso(FoundationId));

        if (pasos.Any(string.IsNullOrEmpty))
        {
            string faltante = !tieneArcore && string.IsNullOrEmpty(pasos[0]) ? ArcoreId : FoundationId;
            Debug.LogError("No se encontró el paquete local " + faltante + " bajo " + PackageRoot +
                ". No se descargó nada. Revisa docs/PASOS_MANUALES.md y coloca el paquete local para reintentar.");
            EditorUtility.DisplayDialog("Brecha AR", "No se encontró uno de los paquetes AR locales. No se descargó nada. Consulta docs/PASOS_MANUALES.md.", "Aceptar");
            return;
        }

        SessionState.SetString(PendingKey, string.Join("\n", pasos));
        EditorApplication.delayCall += ContinuarInstalacion;
    }

    [InitializeOnLoadMethod]
    private static void ReanudarInstalacion()
    {
        if (!string.IsNullOrEmpty(SessionState.GetString(PendingKey, string.Empty)))
            EditorApplication.delayCall += ContinuarInstalacion;
    }

    private static string CrearPaso(string packageId)
    {
        string source = BuscarFuenteLocal(packageId);
        return string.IsNullOrEmpty(source) ? string.Empty : packageId + "|" + source;
    }

    private static string BuscarFuenteLocal(string packageId)
    {
        if (!Directory.Exists(PackageRoot)) return null;

        List<Tuple<string, string>> carpetas = new List<Tuple<string, string>>();
        foreach (string packageJson in Directory.EnumerateFiles(PackageRoot, "package.json", SearchOption.AllDirectories))
        {
            if (EsRutaTemporal(packageJson)) continue;
            string contenido = File.ReadAllText(packageJson);
            Match name = Regex.Match(contenido, "\"name\"\\s*:\\s*\"([^\"]+)\"");
            if (!name.Success || name.Groups[1].Value != packageId) continue;

            Match version = Regex.Match(contenido, "\"version\"\\s*:\\s*\"([^\"]+)\"");
            string packagePath = Path.GetDirectoryName(packageJson);
            carpetas.Add(Tuple.Create(version.Success ? version.Groups[1].Value : string.Empty, packagePath));
        }

        if (carpetas.Count > 0)
        {
            Tuple<string, string> seleccion = carpetas
                .OrderByDescending(item => VersionOrdenable(item.Item1))
                .ThenBy(item => item.Item2, StringComparer.OrdinalIgnoreCase)
                .First();
            return seleccion.Item2;
        }

        foreach (string archivo in Directory.EnumerateFiles(PackageRoot, "*.tgz", SearchOption.AllDirectories))
        {
            if (!EsRutaTemporal(archivo) && Path.GetFileName(archivo).IndexOf(packageId, StringComparison.OrdinalIgnoreCase) >= 0)
                return archivo;
        }

        return null;
    }

    private static bool EsRutaTemporal(string path)
    {
        string normalizada = path.Replace('/', '\\');
        return normalizada.IndexOf("\\Temp\\", StringComparison.OrdinalIgnoreCase) >= 0 ||
               normalizada.IndexOf("\\.git\\", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static Version VersionOrdenable(string version)
    {
        Version parsed;
        return Version.TryParse(version, out parsed) ? parsed : new Version(0, 0);
    }

    private static void ContinuarInstalacion()
    {
        if (addRequest != null && !addRequest.IsCompleted) return;

        string pending = SessionState.GetString(PendingKey, string.Empty);
        if (string.IsNullOrEmpty(pending))
        {
            addRequest = null;
            currentStep = null;
            EditorApplication.update -= RevisarSolicitud;
            VerificarPaquetesYConfigurar();
            return;
        }

        string[] pasos = pending.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
        string paso = pasos[0];
        string[] partes = paso.Split(new[] { '|' }, 2);
        if (partes.Length != 2)
        {
            FallarInstalacion("La cola de paquetes locales tiene un formato inválido.");
            return;
        }

        string packageId = partes[0];
        string ruta = partes[1];
        Dictionary<string, string> manifest = LeerDependencias();
        if (manifest.ContainsKey(packageId))
        {
            QuitarPaso(pasos);
            EditorApplication.delayCall += ContinuarInstalacion;
            return;
        }

        if (addRequest == null || currentStep != paso)
        {
            currentStep = paso;
            string rutaPackage = ruta.Replace('\\', '/');
            addRequest = Client.Add("file:" + rutaPackage);
            EditorApplication.update -= RevisarSolicitud;
            EditorApplication.update += RevisarSolicitud;
        }
    }

    private static void RevisarSolicitud()
    {
        if (addRequest == null || !addRequest.IsCompleted) return;
        EditorApplication.update -= RevisarSolicitud;

        if (addRequest.Status == StatusCode.Failure)
        {
            string mensaje = addRequest.Error == null ? "Falló la operación de Package Manager." : addRequest.Error.message;
            FallarInstalacion(mensaje);
            return;
        }

        string[] pasos = SessionState.GetString(PendingKey, string.Empty)
            .Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
        QuitarPaso(pasos);
        addRequest = null;
        currentStep = null;
        EditorApplication.delayCall += ContinuarInstalacion;
    }

    private static void QuitarPaso(string[] pasos)
    {
        SessionState.SetString(PendingKey, string.Join("\n", pasos.Skip(1)));
    }

    private static void FallarInstalacion(string mensaje)
    {
        EditorApplication.update -= RevisarSolicitud;
        SessionState.EraseString(PendingKey);
        addRequest = null;
        currentStep = null;
        Debug.LogError("Brecha AR no pudo agregar el paquete local: " + mensaje);
        EditorUtility.DisplayDialog("Brecha AR", "Falló la solicitud con la ruta local. Revisa Console y Package Manager; no agregues una versión de registro para sustituirla.", "Aceptar");
    }

    private static Dictionary<string, string> LeerDependencias()
    {
        string manifestPath = Path.Combine(Application.dataPath, "..", "Packages", "manifest.json");
        Dictionary<string, string> dependencias = new Dictionary<string, string>();
        if (!File.Exists(manifestPath))
        {
            Debug.LogError("No se encontró Packages/manifest.json en el proyecto.");
            return dependencias;
        }

        string contenido = File.ReadAllText(manifestPath);
        foreach (string packageId in new[] { FoundationId, ArcoreId })
        {
            Match match = Regex.Match(contenido, "\"" + Regex.Escape(packageId) + "\"\\s*:\\s*\"([^\"]+)\"");
            if (!match.Success) continue;

            string valor = match.Groups[1].Value;
            if (valor.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
            {
                string ruta = valor.Substring("file:".Length).Replace('/', '\\');
                string packageJson = Path.Combine(ruta, "package.json");
                if (File.Exists(packageJson))
                {
                    Match version = Regex.Match(File.ReadAllText(packageJson), "\"version\"\\s*:\\s*\"([^\"]+)\"");
                    if (version.Success)
                        dependencias[packageId] = version.Groups[1].Value;
                }
            }
            else
            {
                dependencias[packageId] = valor;
            }
        }
        return dependencias;
    }

    private static void VerificarPaquetesYConfigurar()
    {
        Dictionary<string, string> manifest = LeerDependencias();
        string foundation;
        string arcore;
        if (!manifest.TryGetValue(FoundationId, out foundation) || !manifest.TryGetValue(ArcoreId, out arcore))
        {
            Debug.LogError("La instalación terminó sin registrar ambos paquetes AR en Packages/manifest.json.");
            return;
        }

        AvisarVersiones(foundation, arcore);
        bool foundationRegistrado = PackageManagerTiene(FoundationId);
        bool arcoreRegistrado = PackageManagerTiene(ArcoreId);
        bool xrManagementRegistrado = PackageManagerTiene("com.unity.xr.management");
        Debug.Log("Brecha AR: AR Foundation " + foundation + (foundationRegistrado ? " instalado." : " pendiente de resolución.") +
            " ARCore " + arcore + (arcoreRegistrado ? " instalado." : " pendiente de resolución.") +
            "; XR Plug-in Management " + (xrManagementRegistrado ? "instalado." : "pendiente de resolución."));
        Debug.LogWarning("Confirma manualmente en Console que no haya errores rojos después de que Unity termine de recompilar.");
        ConfigurarAndroid();
    }

    private static bool PackageManagerTiene(string packageId)
    {
        return UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages()
            .Any(packageInfo => packageInfo.name == packageId);
    }

    private static void AvisarVersiones(string foundation, string arcore)
    {
        if (foundation == arcore)
        {
            Debug.Log("Brecha AR: AR Foundation y ARCore usan la misma versión (" + foundation + ").");
            return;
        }

        Debug.LogError("Brecha AR: las versiones no coinciden. AR Foundation=" + foundation + ", ARCore=" + arcore + ".");
        EditorUtility.DisplayDialog("Brecha AR", "Las versiones de AR Foundation (" + foundation +
            ") y ARCore (" + arcore + ") no coinciden. Revisa Packages/manifest.json.", "Aceptar");
    }

    private static void ConfigurarAndroid()
    {
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.companyName = "INACAP";
        PlayerSettings.productName = "BrechaAR";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.inacap.brechaar");

        ConfigurarXRCore();

        bool cambio = EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android;
        if (cambio)
        {
            bool cambioExitoso = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            if (!cambioExitoso)
                Debug.LogError("No se pudo cambiar el build target a Android. Comprueba que Android Build Support esté instalado en Unity Hub.");
        }

        Debug.Log("Brecha AR: Player Settings configurados para Android. Verifica XR Plug-in Management y Console en el Editor.");
    }

    private static void ConfigurarXRCore()
    {
        Type generalPerTargetType = BuscarTipo("UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget");
        Type metadataStoreType = BuscarTipo("UnityEditor.XR.Management.Metadata.XRPackageMetadataStore");
        if (generalPerTargetType == null || metadataStoreType == null)
        {
            Debug.LogWarning("No se encontró la API de XR Plug-in Management. Configura ARCore e Initialize XR on Startup manualmente; consulta docs/PASOS_MANUALES.md.");
            return;
        }

        object generalSettings = ObtenerXRGeneralSettings(generalPerTargetType);
        if (generalSettings == null)
        {
            Debug.LogWarning("XR General Settings para Android no está disponible. Configura ARCore e Initialize XR on Startup manualmente; consulta docs/PASOS_MANUALES.md.");
            return;
        }

        if (!AsignarBooleano(generalSettings, "InitManagerOnStart", true))
            Debug.LogWarning("No se encontró InitManagerOnStart en XR General Settings. Activa Initialize XR on Startup manualmente.");

        object manager = ObtenerMiembro(generalSettings, "AssignedSettings");
        if (manager == null)
        {
            Debug.LogWarning("XR Manager Settings para Android no está creado. Configura el loader ARCore manualmente en XR Plug-in Management.");
            return;
        }

        MethodInfo assignLoader = metadataStoreType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
            .FirstOrDefault(method => method.Name == "AssignLoader" && method.GetParameters().Length == 3);
        if (assignLoader == null)
        {
            Debug.LogWarning("No existe XRPackageMetadataStore.AssignLoader en esta versión. Asigna ARCore manualmente en XR Plug-in Management.");
            return;
        }

        object resultado = assignLoader.Invoke(null, new object[] { manager, ArcoreLoader, BuildTargetGroup.Android });
        if (resultado is bool && !(bool)resultado)
            Debug.LogWarning("XRPackageMetadataStore no pudo asignar el loader ARCore. Comprueba el loader Android en XR Plug-in Management.");
        else
            Debug.Log("Brecha AR: ARCore configurado como loader Android e Initialize XR on Startup activado.");
    }

    private static object ObtenerXRGeneralSettings(Type type)
    {
        MethodInfo method = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
            .FirstOrDefault(candidate =>
            {
                ParameterInfo[] parameters = candidate.GetParameters();
                return (candidate.Name == "XRGeneralSettingsForBuildTarget" || candidate.Name == "GetSettingsForBuildTarget") &&
                       parameters.Length == 1 && parameters[0].ParameterType == typeof(BuildTargetGroup);
            });
        if (method == null) return null;

        object perTarget = method.Invoke(null, new object[] { BuildTargetGroup.Android });
        return ObtenerMiembro(perTarget, "Settings") ?? perTarget;
    }

    private static object ObtenerMiembro(object target, string name)
    {
        if (target == null) return null;
        Type type = target.GetType();
        PropertyInfo property = type.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (property != null) return property.GetValue(target);
        FieldInfo field = type.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        return field == null ? null : field.GetValue(target);
    }

    private static bool AsignarBooleano(object target, string name, bool value)
    {
        if (target == null) return false;
        Type type = target.GetType();
        PropertyInfo property = type.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (property != null && property.CanWrite && property.PropertyType == typeof(bool))
        {
            property.SetValue(target, value);
            EditorUtility.SetDirty(target as UnityEngine.Object);
            return true;
        }

        FieldInfo field = type.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (field == null || field.FieldType != typeof(bool)) return false;
        field.SetValue(target, value);
        EditorUtility.SetDirty(target as UnityEngine.Object);
        return true;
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
}
