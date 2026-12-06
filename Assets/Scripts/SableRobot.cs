using UnityEngine;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(MovimientoRobot))]
public class SableRobot : MonoBehaviour
{
    [SerializeField]
    private bool equipado;
    [SerializeField] private bool adquirido;
    [SerializeField] private Transform puntoEspalda;
    [SerializeField] private Vector3 ajusteEspalda=Vector3.zero;
    [SerializeField] private GameObject slashCircular;
    [SerializeField, Min(.1f)] private float escalaSlashCargado=1.6f;
    [SerializeField, Min(.5f)] private float radioCorteCargado=5.5f;
    public float RadioCorteCargado=>radioCorteCargado;
    [SerializeField]
    private GameObject prefabVisual;
    [SerializeField]
    private AnimationClip[] animaciones = new AnimationClip[3];
    [SerializeField]
    private AudioClip sonidoCorte;
    [SerializeField]
    private int danioBase = 2;
    [SerializeField]
    private float alcance = 1.2f;
    [SerializeField]
    private float radio = 0.7f;
    [Header("Modelo de la espada")]
    [SerializeField]
    private bool personalizarModelo = true;
    [SerializeField]
    private Color colorModeloEspada = new Color(0.65f, 0.68f, 0.72f);
    [SerializeField]
    private Transform puntoAgarre;
    [SerializeField]
    private bool seguirRotacionAgarre;
    [SerializeField]
    private Vector3 ajusteRotacionAgarre;
    [Header("Efectos de corte")]
    [SerializeField]
    private GameObject slashHorizontal;
    [SerializeField]
    private GameObject slashVertical;
    [SerializeField]
    private Transform puntoSlash;
    private readonly float[] duraciones = {0.36f, 0.4f, 0.5f};
    private MovimientoRobot movimiento;
    private Transform antebrazo;
    private Transform visual;
    private AudioSource audioCortes;
    private float agarre;
    private float tiempo;
    private float duracion;
    private float inicioCorte;
    private int paso;
    private bool cortando;
    private bool actualizarColor = true;
    private Color ultimoColor;
    private bool ultimaPersonalizacion;
    public bool Equipado => equipado;
    public bool Poseido=>adquirido||equipado;
    public float Alcance => alcance;
    public float Radio => radio;
    public int Danio(int indice) => danioBase + (indice == 2 ? 1 : 0);
    public float Duracion(int indice) => duraciones[Mathf.Clamp(indice, 0, 2)];
    public AnimationClip Animacion(int indice) => animaciones != null && indice >= 0 && indice < animaciones.Length ? animaciones[indice] : null;
    private void OnValidate() => actualizarColor = true;
    private void Awake()
    {
        movimiento = GetComponent<MovimientoRobot>();
        adquirido|=equipado;
        var combate = GetComponent<CombateRobot>();
        Transform modelo = combate != null && combate.Animador != null ? combate.Animador.transform : transform;
        Transform brazo = null;
        foreach (var hueso in modelo.GetComponentsInChildren<Transform>(true))
        {
            if(hueso.name=="DEF_Spine2"||hueso.name=="Chest")puntoEspalda=hueso;
            if (hueso.name == "handslot.r" && puntoAgarre == null)
                puntoAgarre = hueso;
            if (hueso.name == "DEF_Arm1.R")
                brazo = hueso;
            if (hueso.name == "DEF_Arm2.R")
                antebrazo = hueso;
        }

        if (antebrazo != null && brazo != null)
            agarre = Vector3.Distance(brazo.position, antebrazo.position) * 1.1f / Mathf.Max(0.001f, Mathf.Abs(antebrazo.lossyScale.y));
        if (prefabVisual == null)
            prefabVisual = Resources.Load<GameObject>("Robot/SableVisual");
        if (prefabVisual != null)
        {
            visual = Instantiate(prefabVisual, transform).transform;
            visual.name = "SableEquipado";
            visual.gameObject.SetActive(Poseido);
            ActualizarColorModelo();
        }

        for (int i = 0; i < 3; i++)
            if (animaciones != null && i < animaciones.Length && animaciones[i] == null)
                animaciones[i] = Resources.Load<AnimationClip>("Robot/SableCorte" + (i + 1));
        audioCortes = gameObject.AddComponent<AudioSource>();
        audioCortes.playOnAwake = false;
        audioCortes.spatialBlend = 0.65f;
    }

    public bool Equipar()
    {
        if (equipado)
            return false;
        equipado = true;
        adquirido=true;
        if (visual != null)
            visual.gameObject.SetActive(true);
        ActualizarColorModelo();
        return true;
    }
    public bool AlternarArma()
    {
        if(!Poseido||cortando)return false;equipado=!equipado;if(visual!=null)visual.gameObject.SetActive(true);return true;
    }

    public void IniciarCorte(int indice, float segundos)
    {
        if (!equipado)
            return;
        paso = indice;
        tiempo = 0f;
        inicioCorte = Time.time;
        duracion = segundos;
        cortando = true;
        if (AudioManager.Existe)
            AudioManager.Reproducir(SonidoJuego.Espada, transform.position);
        else if (sonidoCorte != null)
            audioCortes.PlayOneShot(sonidoCorte, 0.7f);
    }

    public void TerminarCorte() => cortando = false;

    public void MostrarSlash(int indice, Vector3 direccion)
    {
        if (!equipado || !isActiveAndEnabled)
            return;
        GameObject prefab = indice == 2 ? slashVertical : slashHorizontal;
        if (prefab == null)
            return;
        direccion = Vector3.ProjectOnPlane(direccion, Vector3.up);
        if (direccion.sqrMagnitude < 0.001f)
            direccion = movimiento.ObtenerDireccion();
        if (direccion.sqrMagnitude < 0.001f)
            direccion = Vector3.forward;
        direccion.Normalize();

        Vector3 posicion = transform.position + direccion * alcance * 0.45f;
        if (puntoSlash != null)
            posicion = puntoSlash.position;
        else if (TryGetComponent(out Collider cuerpo))
            posicion.y = cuerpo.bounds.center.y;

        Quaternion giro = Quaternion.LookRotation(direccion) * prefab.transform.localRotation;
        var efecto = Instantiate(prefab, posicion, giro);
        // El efecto queda en el lugar del corte, con la escala y materiales del prefab.
        foreach (var colisionador in efecto.GetComponentsInChildren<Collider>(true))
            colisionador.enabled = false;
        float vida = 1f;
        foreach (var sistema in efecto.GetComponentsInChildren<ParticleSystem>(true))
        {
            var principal = sistema.main;
            principal.loop = false;
            vida = Mathf.Max(vida, principal.startDelay.constantMax + principal.duration + principal.startLifetime.constantMax);
            if (sistema.gameObject.activeInHierarchy)
                sistema.Play(false);
        }
        Destroy(efecto, Mathf.Min(vida, 2f));
    }
    public void MostrarCargado(Vector3 dir)
    {
        if(!equipado)return;
        if(slashCircular!=null)
        {
            var efecto=Instantiate(slashCircular,transform.position,Quaternion.LookRotation(dir)*slashCircular.transform.localRotation);
            efecto.transform.localScale*=escalaSlashCargado;
            foreach(var c in efecto.GetComponentsInChildren<Collider>(true))c.enabled=false;
            efecto.AddComponent<EstelaCorte>().Configurar(1.6f,false);
        }
        var aro=new GameObject("Slash360");aro.transform.position=transform.position;aro.AddComponent<EstelaCorte>().Configurar(2f,true,radioCorteCargado);
    }

    private void Update()
    {
        ActualizarColorModelo();
        if (!cortando)
            return;
        tiempo = Time.time - inicioCorte;
        if (tiempo >= duracion || (!movimiento.EstaControlado()&&!(GetComponent<CombateRobot>()?.EnAsistencia??false)))
            TerminarCorte();
    }

    private void LateUpdate()
    {
        if (visual == null || !Poseido)
            return;
        if(!equipado)
        {
            Vector3 direccionEspalda=movimiento.ObtenerDireccion();visual.position=(puntoEspalda!=null?puntoEspalda.position:transform.position+Vector3.up*.5f)+Vector3.up*.25f-direccionEspalda*.28f;
            visual.rotation=Quaternion.LookRotation(direccionEspalda)*Quaternion.LookRotation(new Vector3(.45f,-.9f,-.05f),Vector3.back)*Quaternion.Euler(ajusteEspalda);return;
        }
        visual.position = puntoAgarre != null ? puntoAgarre.position : antebrazo != null ? antebrazo.TransformPoint(Vector3.up * agarre) : transform.position + Vector3.up * 0.3f;
        Quaternion frente = Quaternion.LookRotation(movimiento.ObtenerDireccion());
        float t = cortando ? Mathf.Clamp01(tiempo / Mathf.Max(0.01f, duracion)) : 0f;
        Vector3 eje = DireccionHoja(paso, t);
        Vector3 arriba = Mathf.Abs(Vector3.Dot(eje.normalized, Vector3.up)) > 0.92f ? Vector3.forward : Vector3.up;
        visual.rotation = seguirRotacionAgarre && puntoAgarre != null ? puntoAgarre.rotation * Quaternion.Euler(ajusteRotacionAgarre) : frente * Quaternion.LookRotation(eje, arriba);
    }

    private void ActualizarColorModelo()
    {
        if (visual == null || (!actualizarColor && ultimoColor == colorModeloEspada && ultimaPersonalizacion == personalizarModelo))
            return;
        var propiedades = new MaterialPropertyBlock();
        foreach (var renderer in visual.GetComponentsInChildren<MeshRenderer>(true))
        {
            Color color = personalizarModelo ? colorModeloEspada : renderer.sharedMaterial != null ? renderer.sharedMaterial.color : Color.white;
            renderer.GetPropertyBlock(propiedades);
            propiedades.SetColor("_BaseColor", color);
            propiedades.SetColor("_Color", color);
            propiedades.SetColor("_EmissionColor", Color.black);
            renderer.SetPropertyBlock(propiedades);
        }

        ultimoColor = colorModeloEspada;
        ultimaPersonalizacion = personalizarModelo;
        actualizarColor = false;
    }

    private static Vector3 DireccionHoja(int indice, float t)
    {
        float[] tiempos = {0f, 0.2f, 0.45f, 0.65f, 0.82f, 1f};
        Vector3[] ejes = indice == 2 ? new[]{Vector3.up, new Vector3(0, 0.9f, -0.3f), new Vector3(0, -0.6f, 0.8f), new Vector3(0, -0.9f, 0.3f), Vector3.up, Vector3.up} : indice == 1 ? new[]{Vector3.up, new Vector3(-0.8f, 0.25f, 0.3f), new Vector3(0.6f, 0, 0.8f), new Vector3(0.8f, -0.1f, 0.4f), Vector3.up, Vector3.up} : new[]{Vector3.up, new Vector3(0.8f, 0.3f, 0.2f), new Vector3(-0.6f, 0, 0.8f), new Vector3(-0.85f, -0.2f, 0.4f), Vector3.up, Vector3.up};
        int k = 0;
        while (k < tiempos.Length - 2 && t > tiempos[k + 1])
            k++;
        float f = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(tiempos[k], tiempos[k + 1], t));
        return Vector3.Slerp(ejes[k], ejes[k + 1], f).normalized;
    }

    private void OnDisable() => TerminarCorte();
}
