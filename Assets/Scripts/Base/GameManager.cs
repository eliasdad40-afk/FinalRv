using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private Component vidaTexto;
    [SerializeField] private Component municionTexto;
    [SerializeField] private Component puntajeTexto;
    [SerializeField] private Component oleadaTexto;
    [SerializeField] private Component textoMensaje;
    [SerializeField] private Canvas canvas;
    [SerializeField] private Image barraRecarga;
    [SerializeField] private Image barraNucleo;
    [SerializeField] private GameObject panelVictoria;
    [SerializeField] private GameObject panelDerrota;
    [SerializeField] private PlayerWeapon arma;
    [SerializeField] private DamageFlash destello;
    [SerializeField] private int vidasIniciales = 5;

    private EnemySpawner spawner;
    private int vidas;
    private int puntaje;
    private int oleada;
    public bool Jugando { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        vidas = vidasIniciales;
    }

    private void Start()
    {
        if (panelVictoria != null) panelVictoria.SetActive(false);
        if (panelDerrota != null) panelDerrota.SetActive(false);
        ActualizarInterfaz();
    }

    private void Update()
    {
        if (spawner != null && barraNucleo != null && spawner.Nucleo != null)
            barraNucleo.fillAmount = spawner.Nucleo.VidaNormalizada;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void IniciarPartida(EnemySpawner nuevoSpawner)
    {
        if (nuevoSpawner == null)
        {
            Debug.LogError("No se puede iniciar la partida: el portal no tiene EnemySpawner.", this);
            return;
        }

        spawner = nuevoSpawner;
        Jugando = true;
        vidas = vidasIniciales;
        puntaje = 0;
        oleada = 0;

        if (panelVictoria != null) panelVictoria.SetActive(false);
        if (panelDerrota != null) panelDerrota.SetActive(false);
        if (arma != null) arma.ReiniciarMunicion();
        spawner.Comenzar(this);
        ActualizarInterfaz();
        Mensaje("¡La brecha se ha abierto!");
    }

    public void Reiniciar()
    {
        if (spawner != null)
        {
            IniciarPartida(spawner);
            return;
        }

        Jugando = false;
        vidas = vidasIniciales;
        puntaje = 0;
        oleada = 0;
        if (panelVictoria != null) panelVictoria.SetActive(false);
        if (panelDerrota != null) panelDerrota.SetActive(false);
        ActualizarInterfaz();
    }

    public void MostrarRecarga(float progreso)
    {
        if (barraRecarga != null)
            barraRecarga.fillAmount = Mathf.Clamp01(progreso);
    }

    public void Mensaje(string texto)
    {
        Escribir(textoMensaje, texto);
    }

    public void SumarPuntaje(int puntos)
    {
        puntaje += Mathf.Max(0, puntos);
        ActualizarInterfaz();
    }

    public void ActualizarMunicion()
    {
        Escribir(municionTexto, arma == null ? "Munición: --" : "Munición: " + arma.MunicionActual);
    }

    public void ActualizarOleada(int numero, int total)
    {
        oleada = numero;
        Escribir(oleadaTexto, "Oleada " + numero + "/" + total);
    }

    public void RecibirDanio()
    {
        if (!Jugando) return;

        vidas = Mathf.Max(0, vidas - 1);
        if (destello != null) destello.Mostrar();
        ActualizarInterfaz();
        if (vidas == 0) Derrota();
    }

    public void Victoria()
    {
        if (!Jugando) return;
        Jugando = false;
        if (panelVictoria != null) panelVictoria.SetActive(true);
        Mensaje("¡Victoria! La nodriza ha sido neutralizada.");
    }

    public void Derrota()
    {
        if (!Jugando) return;
        Jugando = false;
        if (panelDerrota != null) panelDerrota.SetActive(true);
        Mensaje("La brecha ha vencido.");
    }

    private void ActualizarInterfaz()
    {
        Escribir(vidaTexto, "Vida: " + vidas);
        ActualizarMunicion();
        Escribir(puntajeTexto, "Puntaje: " + puntaje);
        if (oleada == 0) Escribir(oleadaTexto, "Oleada: --");
    }

    private static void Escribir(Component destino, string texto)
    {
        if (destino == null) return;

        Text textoUI = destino as Text;
        if (textoUI != null)
        {
            textoUI.text = texto;
            return;
        }

        PropertyInfo propiedad = destino.GetType().GetProperty("text");
        if (propiedad == null || !propiedad.CanWrite)
        {
            Debug.LogError("El componente de texto asignado no tiene una propiedad text escribible.", destino);
            return;
        }

        propiedad.SetValue(destino, texto);
    }
}
