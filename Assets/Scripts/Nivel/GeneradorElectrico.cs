using UnityEngine;

// El nucleo deja de emitir luz; la carcasa permanece al destruir la alimentacion.
public class GeneradorElectrico : MonoBehaviour
{
    [SerializeField] private Renderer[] luces;
    private bool apagado;
    public void Apagar()
    {
        if (apagado) return;
        apagado = true;
        var bloque = new MaterialPropertyBlock();
        bloque.SetColor("_BaseColor", new Color(.12f, .16f, .18f));
        bloque.SetColor("_EmissionColor", Color.black);
        foreach (var luz in luces) if (luz != null) luz.SetPropertyBlock(bloque);
        AudioManager.Reproducir(SonidoJuego.Energia, transform.position, .6f);
    }
}
