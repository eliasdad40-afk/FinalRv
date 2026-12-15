using UnityEngine;

public class Enemy : MonoBehaviour
{
    [SerializeField] private int vida = 2;
    [SerializeField] private float velocidad = 0.35f;
    [SerializeField] private int puntos = 10;
    [SerializeField] private float intervaloAtaque = 1.5f;

    private PortalCore objetivo;
    private GameManager gameManager;
    private EnemySpawner spawner;
    private float multiplicadorVelocidad = 1f;
    private float proximoAtaque;

    public void Inicializar(PortalCore portalCore, GameManager manager, EnemySpawner origen, float multiplicador)
    {
        objetivo = portalCore;
        gameManager = manager;
        spawner = origen;
        multiplicadorVelocidad = multiplicador;
        proximoAtaque = Time.time + intervaloAtaque;
    }

    public void RecibirDanio(int cantidad)
    {
        if (vida <= 0) return;
        vida -= Mathf.Max(0, cantidad);
        if (vida > 0) return;

        if (gameManager != null) gameManager.SumarPuntaje(puntos);
        if (spawner != null) spawner.EnemigoEliminado(this);
        Destroy(gameObject);
    }

    private void Update()
    {
        if (objetivo == null || objetivo.VidaActual <= 0) return;

        Vector3 direccion = objetivo.transform.position - transform.position;
        float distancia = direccion.magnitude;
        if (distancia > 0.45f)
        {
            transform.position += direccion.normalized * velocidad * multiplicadorVelocidad * Time.deltaTime;
            if (direccion.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(direccion.normalized, Vector3.up);
            return;
        }

        if (Time.time >= proximoAtaque)
        {
            objetivo.RecibirDanio(1);
            if (gameManager != null) gameManager.RecibirDanio();
            proximoAtaque = Time.time + intervaloAtaque;
        }
    }
}
