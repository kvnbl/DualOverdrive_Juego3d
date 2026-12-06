using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PrensaIndustrial : MonoBehaviour
{
    [SerializeField] private float alturaAbierta = 5.5f;
    [SerializeField] private float alturaCerrada = 0.65f;
    [SerializeField] private float reposo = 2f;
    [SerializeField] private float anticipacion = 1f;
    [SerializeField] private float descenso = 0.25f;
    [SerializeField] private float cerrada = 0.65f;
    [SerializeField] private float ascenso = 1.1f;
    [SerializeField] private float desfase;
    [SerializeField] private Collider zonaLetal;
    [SerializeField] private Renderer indicador;
    [SerializeField] private Light luzAviso;
    [SerializeField] private Transform piston;
    private Rigidbody cuerpo;
    private Vector3 basePrensa;
    private MaterialPropertyBlock bloque;
    public bool Peligrosa { get; private set; }
    public float SegundosSeguros { get { float t=Mathf.Repeat(Time.time+desfase,reposo+anticipacion+descenso+cerrada+ascenso);return t<reposo+anticipacion?reposo+anticipacion-t:0; } }
    private void Awake()
    {
        cuerpo = GetComponent<Rigidbody>();
        cuerpo.isKinematic = true;
        cuerpo.useGravity = false;
        cuerpo.interpolation = RigidbodyInterpolation.Interpolate;
        basePrensa = cuerpo.position - Vector3.up * alturaAbierta;
        bloque = new MaterialPropertyBlock();
    }
    private void FixedUpdate()
    {
        float ciclo = reposo + anticipacion + descenso + cerrada + ascenso;
        float t = Mathf.Repeat(Time.time + desfase, ciclo);
        float altura = alturaAbierta;
        bool aviso = t >= reposo && t < reposo + anticipacion;
        Peligrosa = t >= reposo + anticipacion && t < reposo + anticipacion + descenso + cerrada;
        if (t >= reposo + anticipacion && t < reposo + anticipacion + descenso)
            altura = Mathf.Lerp(alturaAbierta, alturaCerrada, (t - reposo - anticipacion) / descenso);
        else if (Peligrosa) altura = alturaCerrada;
        else if (t >= reposo + anticipacion + descenso + cerrada)
            altura = Mathf.Lerp(alturaCerrada, alturaAbierta, (t - reposo - anticipacion - descenso - cerrada) / ascenso);
        cuerpo.MovePosition(basePrensa + Vector3.up * altura);
        if(piston!=null){float inferior=altura+.55f,superior=8.4f;piston.position=basePrensa+Vector3.up*((inferior+superior)*.5f);piston.localScale=new Vector3(.8f,Mathf.Max(.1f,superior-inferior),.8f);}
        if (zonaLetal != null) zonaLetal.enabled = Peligrosa;
        Color color = Peligrosa ? new Color(1f, 0.08f, 0.015f) : aviso ? new Color(1f, 0.5f, 0.015f) : new Color(0.1f, 0.8f, 0.65f);
        if (aviso) color *= 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * 16f));
        if (indicador != null)
        {
            bloque.SetColor("_BaseColor", color);
            bloque.SetColor("_EmissionColor", color * 2f);
            indicador.SetPropertyBlock(bloque);
        }
        if (luzAviso != null) luzAviso.color = color;
    }
}
