using UnityEngine;
using UnityEngine.Events;

public class MecanismoDron : MonoBehaviour
{
    [SerializeField] private string identificador;
    [SerializeField] private ProgresoNivelFabrica progreso;
    [SerializeField] private BoxCollider zonaDeAcceso;
    [SerializeField, Min(1)] private int impactosNecesarios = 2;
    [SerializeField] private string mensaje = "MECANISMO ACTIVADO";
    [SerializeField] private Renderer indicador;
    [SerializeField] private UnityEvent alActivar = new UnityEvent();
    [Header("Destino del generador (opcional si usa un enlace de varios)")]
    [SerializeField] private PuertaIndustrial puerta;
    [SerializeField] private PuenteFabrica puente;
    private int impactos;
    public bool Activado { get; private set; }

    private void Start()
    {
        if (progreso == null) progreso = ProgresoNivelFabrica.ObtenerParaEscena(gameObject.scene);
        if (string.IsNullOrWhiteSpace(identificador))
        {
            string ruta = "";
            for (var t = transform; t != null; t = t.parent) ruta = t.GetSiblingIndex() + ":" + t.name + "/" + ruta;
            identificador = "generador/" + ruta;
        }
        if (progreso != null && progreso.MecanismoResuelto(identificador)) Activar(false);
    }

    public bool RecibirImpacto(MovimientoRobot emisor, int cantidad)
    {
        if (Activado || cantidad <= 0 || emisor == null || !emisor.PuedeVolar || !emisor.EstaControlado()) return false;
        if (zonaDeAcceso != null && !zonaDeAcceso.bounds.Contains(emisor.transform.position)) return false;
        impactos += cantidad;
        if (impactos >= impactosNecesarios) Activar(true);
        else if (progreso != null) progreso.MostrarMensaje("CIRCUITO: " + impactos + "/" + impactosNecesarios + " IMPACTOS", 1.2f);
        return true;
    }

    private void Activar(bool guardar)
    {
        if (Activado) return;
        Activado = true;
        if (TryGetComponent(out GeneradorElectrico generador)) generador.Apagar();
        if (indicador != null)
        {
            var bloque = new MaterialPropertyBlock();
            bloque.SetColor("_BaseColor", new Color(0.1f, 0.9f, 0.8f));
            bloque.SetColor("_EmissionColor", new Color(0.1f, 0.9f, 0.8f) * 2f);
            indicador.SetPropertyBlock(bloque);
        }
        alActivar.Invoke();
        if (puerta != null) puerta.DesbloquearYAbrir();
        if (puente != null) puente.Activar();
        if (progreso != null && guardar)
        {
            progreso.RegistrarMecanismo(identificador);
            progreso.MostrarMensaje(mensaje);
        }
    }
}
