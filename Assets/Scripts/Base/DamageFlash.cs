using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class DamageFlash : MonoBehaviour
{
    [SerializeField] private Image imagen;
    [SerializeField] private float duracion = 0.18f;
    private Coroutine rutina;

    private void Awake()
    {
        if (imagen != null)
        {
            Color color = imagen.color;
            color.a = 0f;
            imagen.color = color;
            imagen.raycastTarget = false;
        }
    }

    public void Mostrar()
    {
        if (imagen == null) return;
        if (rutina != null) StopCoroutine(rutina);
        rutina = StartCoroutine(Destellar());
    }

    private IEnumerator Destellar()
    {
        Color color = imagen.color;
        color.a = 0.55f;
        imagen.color = color;
        float tiempo = 0f;

        while (tiempo < duracion)
        {
            tiempo += Time.deltaTime;
            color.a = Mathf.Lerp(0.55f, 0f, tiempo / duracion);
            imagen.color = color;
            yield return null;
        }

        color.a = 0f;
        imagen.color = color;
        rutina = null;
    }
}
