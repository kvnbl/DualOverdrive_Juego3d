using UnityEngine;

[ExecuteAlways]
public class EfectoBala : MonoBehaviour
{
    [SerializeField] private MeshRenderer carcasa;
    [SerializeField] private MeshRenderer nucleo;
    [SerializeField] private TrailRenderer estela;
    [SerializeField] private MeshRenderer resplandor;
    [SerializeField] private GameObject prefabImpacto;
    [SerializeField] private Color color = new Color(0.12f, 0.8f, 1f);
    [SerializeField] private bool usarNucleoIndependiente;
    [SerializeField] private Color colorNucleo=new Color(.9f,1,1);
    public void ConfigurarColores(Color exterior,Color interior){color=exterior;colorNucleo=interior;usarNucleoIndependiente=true;cambiar=true;Actualizar();}
    [SerializeField, Range(0.1f, 2f)] private float brillo = 1f;
    [SerializeField] private bool mostrarEstela = true;
    [SerializeField, Min(0.01f)] private float anchoEstela = 0.14f;
    [SerializeField, Range(0.01f, 0.2f)] private float duracionEstela = 0.025f;
    [SerializeField, Min(0.1f)] private float escalaImpacto = 0.7f;
    [SerializeField, Range(0f, 2f)] private float intensidadResplandor = 0.65f;
    [SerializeField, Min(0.1f)] private float tamanoResplandor = 1.4f;

    private Color ultimoColor;
    private float ultimoBrillo;
    private bool ultimoMostrar;
    private float ultimoAncho;
    private float ultimaDuracion;
    private bool cambiar = true;
    private float ultimaEscala;
    private float ultimaIntensidadResplandor;
    private float ultimoTamanoResplandor;

    public Color ColorActual => color;

    private void OnValidate() => cambiar = true;
    private void OnEnable() => cambiar = true;
    private void Start() => Actualizar();

    public void Configurar(Color tono, float intensidad)
    {
        color = tono;
        brillo = Mathf.Clamp(intensidad, 0.1f, 2f);
        cambiar = true;
        Actualizar();
    }

    private void Update()
    {
        if (cambiar || color != ultimoColor || brillo != ultimoBrillo ||
            mostrarEstela != ultimoMostrar || anchoEstela != ultimoAncho || duracionEstela != ultimaDuracion || transform.lossyScale.x != ultimaEscala ||
            intensidadResplandor != ultimaIntensidadResplandor || tamanoResplandor != ultimoTamanoResplandor)
            Actualizar();
    }

    private void Actualizar()
    {
        Pintar(carcasa, color * brillo);
        Pintar(nucleo, (usarNucleoIndependiente?colorNucleo:Color.Lerp(color, Color.white, 0.88f)) * brillo);
        if (resplandor != null)
        {
            Pintar(resplandor, color * brillo * intensidadResplandor);
            resplandor.enabled = intensidadResplandor > 0;
            resplandor.transform.localScale = Vector3.one * tamanoResplandor;
        }
        if (estela != null)
        {
            estela.emitting = mostrarEstela;
            estela.widthMultiplier = anchoEstela * Mathf.Abs(transform.lossyScale.x);
            estela.time = duracionEstela;
            var gradiente = new Gradient();
            gradiente.SetKeys(new[] { new GradientColorKey(Color.Lerp(color, Color.white, 0.3f), 0), new GradientColorKey(color, 1) },
                new[] { new GradientAlphaKey(0.8f, 0), new GradientAlphaKey(0, 1) });
            estela.colorGradient = gradiente;
        }
        ultimoColor = color;
        ultimoBrillo = brillo;
        ultimoMostrar = mostrarEstela;
        ultimoAncho = anchoEstela;
        ultimaDuracion = duracionEstela;
        ultimaEscala = transform.lossyScale.x;
        ultimaIntensidadResplandor = intensidadResplandor;
        ultimoTamanoResplandor = tamanoResplandor;
        cambiar = false;
    }

    private void LateUpdate()
    {
        if (resplandor != null && resplandor.enabled && Camera.main != null)
            resplandor.transform.rotation = Camera.main.transform.rotation;
    }

    private static void Pintar(Renderer renderer, Color tono)
    {
        if (renderer == null) return;
        tono.a = 1;
        var propiedades = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(propiedades);
        propiedades.SetColor("_BaseColor", tono);
        renderer.SetPropertyBlock(propiedades);
    }

    public void Impactar(Vector3 punto, Vector3 normal)
    {
        if (prefabImpacto != null)
        {
            var impacto = Instantiate(prefabImpacto, punto + normal * 0.02f, Quaternion.LookRotation(normal));
            impacto.transform.localScale *= escalaImpacto;
            if (impacto.TryGetComponent(out ImpactoBala efecto)) efecto.Configurar(color, brillo);
            Destroy(impacto, 1.5f);
        }
        SoltarEstela();
    }

    public void SoltarEstela()
    {
        if (estela == null) return;
        // La cola termina de desvanecerse aunque se destruya la bala.
        estela.emitting = false;
        estela.transform.SetParent(null, true);
        Destroy(estela.gameObject, estela.time + 0.05f);
        estela = null;
    }
}
