using UnityEngine;

public class PlayerWeapon : MonoBehaviour
{
    [SerializeField] private Camera camara;
    [SerializeField] private Transform puntoFogonazo;
    [SerializeField] private LayerMask capasObjetivo;
    [SerializeField] private int cargadorMaximo = 12;
    [SerializeField] private float cadencia = 0.25f;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private ParticleSystem efectoFogonazo;

    private int municionActual;
    private float disponibleEn;

    public int MunicionActual { get { return municionActual; } }
    public bool CargadorLleno { get { return municionActual >= cargadorMaximo; } }

    private void Awake()
    {
        municionActual = cargadorMaximo;
        if (camara == null) camara = Camera.main;
    }

    public void Disparar()
    {
        GameManager manager = GameManager.Instance;
        if (manager == null || !manager.Jugando || Time.time < disponibleEn || municionActual <= 0)
            return;

        disponibleEn = Time.time + Mathf.Max(0f, cadencia);
        municionActual--;
        manager.ActualizarMunicion();
        if (audioSource != null && audioSource.clip != null) audioSource.Play();
        if (efectoFogonazo != null) efectoFogonazo.Play();

        if (camara != null)
        {
            Ray rayo = camara.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            RaycastHit impacto;
            if (Physics.Raycast(rayo, out impacto, 100f, capasObjetivo, QueryTriggerInteraction.Ignore))
            {
                Enemy enemigo = impacto.collider.GetComponentInParent<Enemy>();
                if (enemigo != null) enemigo.RecibirDanio(1);
            }
        }

        if (puntoFogonazo != null) puntoFogonazo.gameObject.SetActive(true);
        manager.Mensaje(municionActual == 0 ? "Cargador vacío: recarga en la estación." : "");
        manager.MostrarRecarga(0f);
    }

    public void RecargarCompleto()
    {
        municionActual = cargadorMaximo;
        if (GameManager.Instance != null) GameManager.Instance.ActualizarMunicion();
    }

    public void ReiniciarMunicion()
    {
        municionActual = cargadorMaximo;
        disponibleEn = 0f;
        if (GameManager.Instance != null) GameManager.Instance.ActualizarMunicion();
    }
}
