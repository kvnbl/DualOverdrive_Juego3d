using UnityEngine;

[RequireComponent(typeof(VidaEnemigo))]
public class SoltarEnergia : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)]
    private float probabilidad = 0.2f;
    public bool PermitirSoltar { get; set; } = true;
    private VidaEnemigo vida;
    private void Awake()
    {
        vida = GetComponent<VidaEnemigo>();
        vida.Murio += Soltar;
    }

    private void Soltar()
    {
        if (!PermitirSoltar || Random.value >= probabilidad)
            return;
        Vector3 p = transform.position;
        if (Physics.Raycast(p + Vector3.up * 3, Vector3.down, out RaycastHit suelo, 12, CapasJuego.Escenario, QueryTriggerInteraction.Ignore))
            p = suelo.point;
        var prefab = Resources.Load<GameObject>("Robot/TanqueEnergia");
        if (prefab != null)
            Instantiate(prefab, p + Vector3.up * 0.35f, Quaternion.identity);
    }

    private void OnDestroy()
    {
        if (vida != null)
            vida.Murio -= Soltar;
    }
}
