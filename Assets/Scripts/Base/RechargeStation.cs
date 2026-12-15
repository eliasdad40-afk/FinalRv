// RechargeStation.cs · Proyecto «Brecha AR» · AR Foundation 6.x (Unity 6)
// C2: segundo póster de la sala. Si el jugador lo mantiene en el centro de
// la pantalla durante «tiempoParaRecargar» segundos, recarga la munición.

using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class RechargeStation : MonoBehaviour
{
    [SerializeField] private ARTrackedImageManager imageManager;
    [Tooltip("Name del póster de la estación en la Reference Image Library")]
    [SerializeField] private string nombreImagen = "PosterEstacion";
    [SerializeField] private PlayerWeapon arma;
    [SerializeField] private float tiempoParaRecargar = 1f;
    [SerializeField] private float enfriamiento = 4f;
    [Tooltip("Holograma opcional que aparece sobre el póster")]
    [SerializeField] private GameObject hologramaPrefab;

    private ARTrackedImage estacion;
    private GameObject holograma;
    private Camera camara;
    private float tiempoEnfocando;
    private float disponibleEn;

    private void Start() { camara = Camera.main; }

    private void OnEnable()
    {
        if (imageManager != null) imageManager.trackablesChanged.AddListener(OnCambios);
    }

    private void OnDisable()
    {
        if (imageManager != null) imageManager.trackablesChanged.RemoveListener(OnCambios);
    }

    private void OnCambios(ARTrackablesChangedEventArgs<ARTrackedImage> args)
    {
        foreach (ARTrackedImage image in args.added) Registrar(image);
        foreach (ARTrackedImage image in args.updated) Registrar(image);
        foreach (var quitada in args.removed)
            if (quitada.Value == estacion) estacion = null;
    }

    private void Registrar(ARTrackedImage image)
    {
        if (image.referenceImage.name != nombreImagen) return;
        estacion = image;
        if (holograma == null && hologramaPrefab != null)
            holograma = Instantiate(hologramaPrefab, image.transform, false);
    }

    private void Update()
    {
        bool enfocada = GameManager.Instance.Jugando && estacion != null
                        && estacion.trackingState == TrackingState.Tracking
                        && EnElCentro(estacion.transform.position);
        if (holograma != null) holograma.SetActive(enfocada);

        if (!enfocada || Time.time < disponibleEn || arma == null || arma.CargadorLleno)
        {
            tiempoEnfocando = 0f;
            GameManager.Instance.MostrarRecarga(0f);
            return;
        }

        tiempoEnfocando += Time.deltaTime;
        GameManager.Instance.MostrarRecarga(tiempoEnfocando / tiempoParaRecargar);
        if (tiempoEnfocando >= tiempoParaRecargar)
        {
            arma.RecargarCompleto();
            GameManager.Instance.Mensaje("¡Munición recargada!");
            disponibleEn = Time.time + enfriamiento;
            tiempoEnfocando = 0f;
        }
    }

    private bool EnElCentro(Vector3 puntoMundo)
    {
        Vector3 v = camara.WorldToViewportPoint(puntoMundo);
        return v.z > 0f && v.x > 0.25f && v.x < 0.75f && v.y > 0.25f && v.y < 0.75f;
    }
}
