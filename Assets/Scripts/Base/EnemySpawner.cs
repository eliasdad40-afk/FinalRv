using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private Transform puntoSalida;
    [SerializeField] private PortalCore nucleo;
    [SerializeField] private Enemy exploradorPrefab;
    [SerializeField] private Enemy dronPrefab;
    [SerializeField] private int[] enemigosPorOleada = { 5, 8, 12 };
    [SerializeField] private float[] intervalosPorOleada = { 3f, 2.5f, 2f };
    [SerializeField] private float[] multiplicadoresPorOleada = { 1f, 1.2f, 1.4f };
    [SerializeField] private float intervaloRefuerzos = 4f;

    private readonly List<Enemy> vivos = new List<Enemy>();
    private Coroutine oleadasRoutine;
    private Coroutine refuerzosRoutine;
    private GameManager manager;
    private bool todasLasOleadasEnviadas;
    private bool errorGeneracion;
    private int indiceEnemigo;

    public PortalCore Nucleo { get { return nucleo; } }

    private void Awake()
    {
        if (nucleo == null) nucleo = GetComponentInChildren<PortalCore>(true);
        if (puntoSalida == null)
        {
            Transform punto = transform.Find("PuntoSalida");
            if (punto != null) puntoSalida = punto;
        }
    }

    public void Comenzar(GameManager gameManager)
    {
        DetenerRutinas();
        LimpiarEnemigos();
        manager = gameManager;
        todasLasOleadasEnviadas = false;
        errorGeneracion = false;
        indiceEnemigo = 0;

        if (nucleo == null)
        {
            Debug.LogError("EnemySpawner no encuentra el PortalCore del prefab.", this);
            if (manager != null) manager.Derrota();
            return;
        }

        if (nucleo != null)
        {
            nucleo.gameObject.SetActive(true);
            nucleo.Reiniciar();
        }

        oleadasRoutine = StartCoroutine(EnviarOleadas());
        refuerzosRoutine = StartCoroutine(EnviarRefuerzos());
    }

    public void EnemigoEliminado(Enemy enemigo)
    {
        vivos.Remove(enemigo);
        ComprobarVictoria();
    }

    private IEnumerator EnviarOleadas()
    {
        int total = enemigosPorOleada.Length;
        for (int oleada = 0; oleada < total; oleada++)
        {
            if (manager != null) manager.ActualizarOleada(oleada + 1, total);
            int cantidad = enemigosPorOleada[oleada];
            float intervalo = Valor(intervalosPorOleada, oleada, 2f);
            float multiplicador = Valor(multiplicadoresPorOleada, oleada, 1f);

            for (int i = 0; i < cantidad; i++)
            {
                if (manager == null || !manager.Jugando) yield break;
                CrearEnemigo(multiplicador);
                yield return new WaitForSeconds(intervalo);
            }
        }

        todasLasOleadasEnviadas = true;
        oleadasRoutine = null;
        ComprobarVictoria();
    }

    private IEnumerator EnviarRefuerzos()
    {
        while (!todasLasOleadasEnviadas)
        {
            yield return new WaitForSeconds(Mathf.Max(0.1f, intervaloRefuerzos));
            if (manager == null || !manager.Jugando) yield break;
            if (!todasLasOleadasEnviadas) CrearEnemigo(1f);
        }

        refuerzosRoutine = null;
    }

    private void CrearEnemigo(float multiplicador)
    {
        Enemy prefab = (indiceEnemigo++ % 2 == 0 || dronPrefab == null) ? exploradorPrefab : dronPrefab;
        if (prefab == null)
        {
            errorGeneracion = true;
            Debug.LogError("EnemySpawner no tiene prefabs de enemigos asignados.", this);
            if (manager != null) manager.Derrota();
            return;
        }

        Transform salida = puntoSalida != null ? puntoSalida : transform;
        Enemy enemigo = Instantiate(prefab, salida.position, salida.rotation);
        enemigo.Inicializar(nucleo, manager, this, multiplicador);
        vivos.Add(enemigo);
    }

    private void ComprobarVictoria()
    {
        vivos.RemoveAll(enemigo => enemigo == null);
        if (todasLasOleadasEnviadas && vivos.Count == 0 && !errorGeneracion && manager != null)
            manager.Victoria();
    }

    private void DetenerRutinas()
    {
        if (oleadasRoutine != null) StopCoroutine(oleadasRoutine);
        if (refuerzosRoutine != null) StopCoroutine(refuerzosRoutine);
        oleadasRoutine = null;
        refuerzosRoutine = null;
    }

    private void LimpiarEnemigos()
    {
        for (int i = vivos.Count - 1; i >= 0; i--)
            if (vivos[i] != null) Destroy(vivos[i].gameObject);
        vivos.Clear();
    }

    private static float Valor(float[] valores, int indice, float predeterminado)
    {
        return valores != null && indice < valores.Length ? valores[indice] : predeterminado;
    }
}
