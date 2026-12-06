using UnityEngine;

[RequireComponent(typeof(SpawnerSala))]
public class RegistroSalaFabrica : MonoBehaviour
{
    [SerializeField] private ProgresoNivelFabrica progreso;
    [SerializeField] private string identificador;
    private void Start()
    {
        if (progreso != null && progreso.SalaSuperada(identificador)) GetComponent<SpawnerSala>().RestaurarCompletada();
    }
    public void Completar()
    {
        if (progreso == null) return;
        progreso.RegistrarSala(identificador);
        progreso.MostrarMensaje("SALA DESPEJADA - ACCESO DESBLOQUEADO");
    }
}
