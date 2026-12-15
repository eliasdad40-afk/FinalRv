using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Brecha AR: crea los materiales de los modelos de Assets/Models/Brecha y se los
/// asigna a cada .obj. Menú: Brecha AR > Aplicar materiales a los modelos.
/// Funciona con Built-In (Standard) y con URP (Lit).
/// </summary>
public static class BrechaARMateriales
{
    private const string CarpetaModelos = "Assets/Models/Brecha";
    private const string CarpetaMateriales = "Assets/Materials/Brecha";

    private struct Def
    {
        public Color color;
        public bool brilla;
        public float metal;
        public float suavidad;

        public Def(int r, int g, int b, bool brilla, float metal, float suavidad)
        {
            this.color = new Color(r / 255f, g / 255f, b / 255f, 1f);
            this.brilla = brilla;
            this.metal = metal;
            this.suavidad = suavidad;
        }
    }

    private static readonly Dictionary<string, Def> Defs = new Dictionary<string, Def>
    {
        { "PortalMarco", new Def(60, 64, 72, false, 0.7f, 0.5f) },
        { "PortalPuas", new Def(30, 32, 38, false, 0.6f, 0.4f) },
        { "PortalBase", new Def(45, 48, 55, false, 0.5f, 0.4f) },
        { "PortalEnergia", new Def(120, 255, 140, true, 0f, 0.8f) },
        { "NucleoCuerpo", new Def(255, 60, 110, true, 0f, 0.8f) },
        { "NucleoAnillo", new Def(50, 52, 60, false, 0.7f, 0.5f) },
        { "AlienPiel", new Def(110, 200, 90, false, 0f, 0.35f) },
        { "AlienOjo", new Def(15, 15, 20, false, 0f, 0.9f) },
        { "AlienLuz", new Def(255, 230, 80, true, 0f, 0.8f) },
        { "DronCasco", new Def(150, 155, 170, false, 0.8f, 0.6f) },
        { "DronCristal", new Def(110, 230, 255, true, 0f, 0.9f) },
        { "DronLuz", new Def(255, 120, 60, true, 0f, 0.8f) },
        { "ArmaCuerpo", new Def(55, 58, 66, false, 0.3f, 0.4f) },
        { "ArmaMetal", new Def(130, 134, 145, false, 0.8f, 0.6f) },
        { "ArmaPlasma", new Def(80, 240, 255, true, 0f, 0.8f) },
        { "CeldaCuerpo", new Def(40, 44, 52, false, 0.5f, 0.5f) },
        { "CeldaEnergia", new Def(255, 220, 60, true, 0f, 0.8f) },
    };

    [MenuItem("Brecha AR/Aplicar materiales a los modelos")]
    public static void Aplicar()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
            AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder(CarpetaMateriales))
            AssetDatabase.CreateFolder("Assets/Materials", "Brecha");

        Shader shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            Debug.LogError("No se encontró el shader Standard ni Universal Render Pipeline/Lit.");
            return;
        }

        // 1) Crear o actualizar un material por cada definición.
        Dictionary<string, Material> materiales = new Dictionary<string, Material>();
        foreach (KeyValuePair<string, Def> par in Defs)
        {
            string ruta = CarpetaMateriales + "/" + par.Key + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, ruta);
            }
            Configurar(m, par.Value);
            EditorUtility.SetDirty(m);
            materiales[par.Key] = m;
        }
        AssetDatabase.SaveAssets();

        // 2) Asignarlos a cada modelo por el nombre del material del .mtl.
        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { CarpetaModelos });
        int asignados = 0;
        foreach (string guid in guids)
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            ModelImporter importador = AssetImporter.GetAtPath(ruta) as ModelImporter;
            if (importador == null) continue;

            Object[] contenido = AssetDatabase.LoadAllAssetsAtPath(ruta);
            foreach (Object o in contenido)
            {
                Material original = o as Material;
                if (original == null) continue;
                Material nuevo;
                if (materiales.TryGetValue(original.name, out nuevo))
                {
                    importador.AddRemap(
                        new AssetImporter.SourceAssetIdentifier(typeof(Material), original.name),
                        nuevo);
                    asignados++;
                }
            }
            importador.SaveAndReimport();
        }

        Debug.Log("Brecha AR: " + materiales.Count + " materiales listos, " + asignados + " asignados a los modelos.");
    }

    private static void Configurar(Material m, Def d)
    {
        m.color = d.color;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", d.color);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", d.metal);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", d.suavidad);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", d.suavidad);

        if (d.brilla)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", d.color * 1.6f);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
    }
}
