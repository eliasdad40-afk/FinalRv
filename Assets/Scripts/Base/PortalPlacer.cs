// PortalPlacer.cs · Proyecto «Brecha AR» · AR Foundation 6.x (Unity 6)
// C1: al reconocer el póster del portal, crea UNA vez el portal en esa
// posición, orientado hacia el jugador y fijo en el espacio.

using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class PortalPlacer : MonoBehaviour
{
    [SerializeField] private ARTrackedImageManager imageManager;
    [Tooltip("Name del póster en la Reference Image Library")]
    [SerializeField] private string nombreImagen = "PosterPortal";
    [SerializeField] private GameObject portalPrefab;
    [Tooltip("Metros que el portal se separa del póster hacia el jugador")]
    [SerializeField] private float separacion = 0.05f;

    private GameObject portal;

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
        if (portal != null) return;
        foreach (ARTrackedImage image in args.added) IntentarAbrir(image);
        foreach (ARTrackedImage image in args.updated) IntentarAbrir(image);
    }

    private void IntentarAbrir(ARTrackedImage image)
    {
        if (portal != null || portalPrefab == null) return;
        if (image.trackingState != TrackingState.Tracking) return;
        if (image.referenceImage.name != nombreImagen) return;

        Transform camara = Camera.main.transform;
        Vector3 haciaJugador = camara.position - image.transform.position;
        haciaJugador.y = 0f;
        if (haciaJugador.sqrMagnitude < 0.0001f) haciaJugador = Vector3.forward;
        haciaJugador = haciaJugador.normalized;

        Vector3 posicion = image.transform.position + haciaJugador * separacion;
        Quaternion rotacion = Quaternion.LookRotation(haciaJugador, Vector3.up);
        portal = Instantiate(portalPrefab, posicion, rotacion);

        GameManager.Instance.IniciarPartida(portal.GetComponentInChildren<EnemySpawner>());
    }
}
