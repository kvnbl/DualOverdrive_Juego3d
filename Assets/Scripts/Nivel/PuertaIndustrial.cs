using UnityEngine;

public class PuertaIndustrial : MonoBehaviour
{
    [SerializeField]
    private Transform[] hojas;
    [SerializeField]
    private float desplazamiento = 4.4f;
    [SerializeField]
    private float velocidad = 1.6f;
    [SerializeField]
    private bool bloqueada;
    [SerializeField]
    private bool abrirPorProximidad = true;
    [SerializeField]
    private float distanciaDeteccion = 7f;
    [SerializeField]
    private Renderer indicador;
    private Vector3[] cerradas;
    private ControlPersonajes control;
    private bool abierta;
    private float progreso;
    private MaterialPropertyBlock bloque;
    private bool colorInicial, colorBloqueada;
    public bool Bloqueada => bloqueada;
    public bool Sellada { get; private set; }
    public void Sellar()
    {
        Sellada = true;
        Bloquear(true);
    }
    public void DesbloquearYAbrir()
    {
        Bloquear(false);
        Abrir();
    }
    public void Abrir()
    {
        if (!bloqueada && !Sellada)
            abierta = true;
    }

    public void Bloquear(bool valor)
    {
        if (Sellada && !valor) return;
        bloqueada = valor;
        if (valor)
            abierta = false;
    }

    private void Awake()
    {
        bloque = new MaterialPropertyBlock();
        control = FindFirstObjectByType<ControlPersonajes>();
        cerradas = new Vector3[hojas.Length];
        for (int i = 0; i < hojas.Length; i++)
            cerradas[i] = hojas[i].localPosition;
    }

    private void Update()
    {
        if (!bloqueada && abrirPorProximidad && control != null)
        {
            var jugador = control.ObtenerPersonajeActual();
            if (jugador != null && (jugador.position - transform.position).sqrMagnitude < distanciaDeteccion * distanciaDeteccion)
                Abrir();
        }

        progreso = Mathf.MoveTowards(progreso, abierta ? 1f : 0f, velocidad * Time.deltaTime);
        float curva = Mathf.SmoothStep(0, 1, progreso);
        for (int i = 0; i < hojas.Length; i++)
            hojas[i].localPosition = cerradas[i] + Vector3.right * ((i == 0 ? -1 : 1) * desplazamiento * curva);
        if (indicador != null && (!colorInicial || colorBloqueada != bloqueada))
        {
            Color color = bloqueada ? new Color(1, 0.12f, 0.04f) : new Color(0.05f, 0.9f, 0.65f);
            bloque.SetColor("_BaseColor", color);
            bloque.SetColor("_EmissionColor", color * 2f);
            indicador.SetPropertyBlock(bloque);
            colorInicial = true;
            colorBloqueada = bloqueada;
        }
    }
}
