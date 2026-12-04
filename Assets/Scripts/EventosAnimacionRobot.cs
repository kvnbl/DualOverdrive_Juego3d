using UnityEngine;

// Conserva el receptor para los clips antiguos que ya tienen Animation Events.
public class EventosAnimacionRobot : MonoBehaviour
{
    [SerializeField]
    private CombateRobot combate;
    public void AplicarGolpe()
    {
        if (combate != null)
            combate.AplicarGolpe();
    }
}
