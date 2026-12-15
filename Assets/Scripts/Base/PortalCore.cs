using UnityEngine;

public class PortalCore : MonoBehaviour
{
    [SerializeField] private int vidaMaxima = 30;
    private int vidaActual;

    public int VidaActual { get { return vidaActual; } }
    public float VidaNormalizada { get { return vidaMaxima <= 0 ? 0f : (float)vidaActual / vidaMaxima; } }

    private void Awake()
    {
        vidaActual = vidaMaxima;
    }

    public void Reiniciar()
    {
        vidaActual = vidaMaxima;
    }

    public void RecibirDanio(int cantidad)
    {
        if (vidaActual <= 0) return;
        vidaActual = Mathf.Max(0, vidaActual - Mathf.Max(0, cantidad));
        if (vidaActual == 0 && GameManager.Instance != null)
            GameManager.Instance.Derrota();
    }
}
