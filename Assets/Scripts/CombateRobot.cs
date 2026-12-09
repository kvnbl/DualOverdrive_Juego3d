using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(50)]
[RequireComponent(typeof(MovimientoRobot))]
public class CombateRobot : MonoBehaviour
{
    [SerializeField]
    private LayerMask capaEnemigos;
    [SerializeField]
    private LayerMask capasObstaculos = 1 << 4;
    [SerializeField]
    private float alcanceGolpe = 1f;
    [SerializeField]
    private float radioGolpe = 0.6f;
    [SerializeField]
    private int danio = 1;
    [SerializeField]
    private float intervaloAtaque = 0.25f;
    [SerializeField]
    private Animator animador;
    [Header("Animacion base del estado BasicAttack")]
    [SerializeField]
    private AnimationClip clipAtaqueBase;
    [Header("Combo: tres pulsaciones consecutivas")]
    [SerializeField]
    private float duracionGolpe = 0.42f;
    [SerializeField]
    private float ventanaCombo = 0.5f;
    [SerializeField, Range(0f, 1f)]
    private float[] momentosImpactoCombo = {0.35f, 0.4f, 0.4f};
    [Header("Paso hacia el frente al atacar")]
    [SerializeField] private float[] distanciasPasoCombo = { .45f, .55f, .8f };
    [SerializeField, Min(.05f)] private float duracionPasoCombo = .14f;
    [SerializeField]
    private AnimationClip[] animacionesCombo = new AnimationClip[3];
    [Header("Uppercut con clic derecho (punos)")]
    [SerializeField] private AnimationClip animacionUppercut;
    [SerializeField, Min(.1f)] private float alturaUppercut=1.1f;
    [SerializeField, Min(.5f)] private float radioUppercut=2.5f;
    [SerializeField,Range(15,85),Tooltip("Angulo frontal admitido para elegir el rival del lanzamiento.")] private float anguloLanzamiento=55;
    [SerializeField,Min(.5f)] private float intervaloLanzamiento=1.25f;
    [Header("Remate")]
    [SerializeField,Min(1)] private float multiplicadorRemate=1.5f;
    [SerializeField,Min(1)] private float fuerzaRemate=22f;
    private float proximoLanzamiento;
    private Vector3 origenAtaque;
    [SerializeField, Min(1)] private float empujeUppercut=15;
    [SerializeField, Min(1)] private float elevacionUppercut=9;
    public Animator Animador => animador;
    private SableRobot sable;
    private Transform raizEsqueleto, pelvis;
    private Vector3 ejeFrentePelvis;
    private Vector3 ejeLocalPelvis;
    private bool corteConSable;
    private float alcanceActual;
    private float radioActual;
    private int danioActual;
    private MovimientoRobot movimiento;
    private InputAction accionAtacar;
    private bool ataqueActivo;
    private bool golpePendiente;
    private bool comboSolicitado;
    private int pasoCombo = -1;
    private float tiempoTranscurrido;
    private float duracionActual;
    private float momentoImpactoActual;
    private float finUltimoAtaque = -10f;
    private bool asistiendo,esCargado;
    private bool esLanzamiento;private VidaEnemigo objetivoAereo,ultimoObjetivoNormal;private int golpesAereos;
    private float ultimoImpactoNormal=-10;
    [SerializeField,Min(1)] int danioCargadoPunos=9,danioCargadoEspada=12,danioLanzamiento=5;
    public VidaEnemigo ObjetivoAereo=>objetivoAereo!=null&&objetivoAereo.EstaVivo()&&objetivoAereo.Impacto.EnAire?objetivoAereo:null;
    private Vector3 direccionAsistencia;
    private float fuerzaCarga;
    public bool Atacando=>ataqueActivo;
    public bool EnAsistencia=>asistiendo;
    private Vector3 direccionAtaque;
    private AnimatorOverrideController controladorAtaques;
    private RuntimeAnimatorController controladorOriginal;
    private AnimationClip clipOriginal;
    private readonly HashSet<VidaEnemigo> enemigosGolpeados = new HashSet<VidaEnemigo>();
    private void Awake()
    {
        movimiento = GetComponent<MovimientoRobot>();
        sable = GetComponent<SableRobot>();
        // Guardar la orientacion inicial del esqueleto.
        if (animador != null && !animador.isHuman)
        {
            foreach (Transform hueso in animador.GetComponentsInChildren<Transform>(true))
            {
                if (hueso.name == "DEF_Root")
                    raizEsqueleto = hueso;
                if (hueso.name == "DEF_Pelvis")
                    pelvis = hueso;
            }

            if (pelvis != null)
            {
                ejeLocalPelvis = Vector3.forward;
                if (Vector3.ProjectOnPlane(pelvis.forward, Vector3.up).sqrMagnitude < 0.25f)
                    ejeLocalPelvis = Vector3.right;
                ejeFrentePelvis = animador.transform.InverseTransformDirection(Vector3.ProjectOnPlane(pelvis.TransformDirection(ejeLocalPelvis), Vector3.up).normalized);
            }
        }

        accionAtacar = InputSystem.actions.FindAction("Player/Attack", true);
        if (animador == null || animador.runtimeAnimatorController == null)
            return;
        controladorOriginal = animador.runtimeAnimatorController;
        clipOriginal = clipAtaqueBase;
        foreach (AnimationClip clip in controladorOriginal.animationClips)
            if (clipOriginal == null && (clip.name == "GolpeRobot" || clip.name == "BasicAttack"))
            {
                clipOriginal = clip;
                break;
            }

        if (clipOriginal != null)
        {
            controladorAtaques = new AnimatorOverrideController(controladorOriginal);
            animador.runtimeAnimatorController = controladorAtaques;
        }
    }

    private void Update()
    {
        bool pulsacion=CombateCooperativo.Activa!=null?CombateCooperativo.Activa.ConsumirAtaqueRobot():accionAtacar.WasPressedThisFrame();
        if(objetivoAereo!=null&&(!objetivoAereo.EstaVivo()||!objetivoAereo.Impacto.EnAire)){objetivoAereo=null;movimiento.TerminarComboAereo();}
        if (MenuJuego.BloqueaEntrada || (!movimiento.EstaControlado()&&!asistiendo) || movimiento.EnImpulso || movimiento.Inmovilizado || (CombateCooperativo.Activa!=null&&CombateCooperativo.Activa.BloqueaNormal(movimiento)))
        {
            CancelarAtaque();
            return;
        }

        if (ataqueActivo)
        {
            tiempoTranscurrido += Time.deltaTime;
            // Los clips sin evento usan el instante de impacto configurado.
            if (golpePendiente && tiempoTranscurrido >= duracionActual * momentoImpactoActual)
                AplicarGolpe();
            if (!asistiendo&&!esCargado&&pasoCombo < 2 && pulsacion)
                comboSolicitado = true;
            // Al recoger el brazo ya se puede girar y recuperar el movimiento libre.
            if (tiempoTranscurrido >= duracionActual * 0.82f)
                movimiento.LiberarDireccion();
            if (tiempoTranscurrido < duracionActual)
                return;
            ataqueActivo = false;
            movimiento.LiberarDireccion();
            golpePendiente = false;
            finUltimoAtaque = Time.time;
            if(asistiendo){asistiendo=false;return;}
            if (comboSolicitado)
            {
                IniciarAtaque(pasoCombo + 1);
                return;
            }
        }

        if (pulsacion)
        {
            int siguiente = Time.time - finUltimoAtaque <= ventanaCombo ? (pasoCombo + 1) % 3 : 0;
            IniciarAtaque(siguiente);
        }
    }

    private void IniciarAtaque(int paso)
    {
        esCargado=esLanzamiento=false;
        pasoCombo = paso;
        tiempoTranscurrido = 0f;
        corteConSable = sable != null && sable.Equipado;
        duracionActual = Mathf.Max(intervaloAtaque, corteConSable ? sable.Duracion(paso) : duracionGolpe);
        if(paso==2&&!asistiendo)duracionActual*=1.12f;
        alcanceActual = corteConSable ? sable.Alcance : alcanceGolpe;
        radioActual = corteConSable ? sable.Radio : radioGolpe;
        danioActual = corteConSable ? sable.Danio(paso) : danio + (paso == 2 ? 1 : 0);
        if(paso==2&&!asistiendo)danioActual=Mathf.RoundToInt(danioActual*multiplicadorRemate);
        momentoImpactoActual = momentosImpactoCombo != null && paso >= 0 && paso < momentosImpactoCombo.Length ? Mathf.Clamp01(momentosImpactoCombo[paso]) : 0.35f;
        if (corteConSable)
            momentoImpactoActual = 0.45f;
        ataqueActivo = true;
        if (corteConSable)
            sable.IniciarCorte(paso, duracionActual);
        golpePendiente = true;
        comboSolicitado = false;
        direccionAtaque = asistiendo?direccionAsistencia:movimiento.ObtenerDireccionDeseada();
        origenAtaque=GetComponent<Collider>().bounds.center;
        if(objetivoAereo!=null&&objetivoAereo.EstaVivo()&&objetivoAereo.Impacto.EnAire&&Vector3.Distance(transform.position,objetivoAereo.GetComponent<Collider>().ClosestPoint(transform.position))<4){Vector3 hacia=Vector3.ProjectOnPlane(objetivoAereo.GetComponent<Collider>().bounds.center-transform.position,Vector3.up);if(hacia.sqrMagnitude>.001f)direccionAtaque=hacia.normalized;}
        movimiento.FijarDireccion(direccionAtaque,!movimiento.EnComboAereo);
        float distanciaPaso = distanciasPasoCombo != null && paso < distanciasPasoCombo.Length ? Mathf.Max(0f, distanciasPasoCombo[paso]) : 0f;
        movimiento.IniciarPasoAtaque(direccionAtaque, distanciaPaso, duracionPasoCombo);
        enemigosGolpeados.Clear();
        AnimationClip clip = animacionesCombo != null && paso >= 0 && paso < animacionesCombo.Length ? animacionesCombo[paso] : null;
        if (corteConSable && sable.Animacion(paso) != null)
            clip = sable.Animacion(paso);
        if (clip == null)
            clip = clipOriginal;
        if (animador == null)
            return;
        if (clip != null && clip.isHumanMotion != animador.isHuman)
        {
            Debug.LogWarning("El clip de combate necesita el mismo tipo de rig que el robot.", this);
            clip = clipOriginal;
        }

        if (controladorAtaques != null && clip != null)
            controladorAtaques[clipOriginal.name] = clip;
        if (animador.HasState(0, Animator.StringToHash("Base Layer.BasicAttack")))
        {
            animador.ResetTrigger("Atacar");
            animador.SetFloat("VelocidadAtaque", clip != null ? clip.length / duracionActual : 1f);
            animador.SetBool("EspejarAtaque", paso == 1 && animador.isHuman);
            animador.CrossFadeInFixedTime("Base Layer.BasicAttack", 0.03f, 0, 0f);
        }
    }
    public bool IniciarAsistencia(Vector3 dir)
    {
        if(ataqueActivo||movimiento.Inmovilizado||!gameObject.activeInHierarchy)return false;
        asistiendo=true;direccionAsistencia=dir;IniciarAtaque(2);return true;
    }
    public bool IniciarCargado(float fuerza)
    {
        if(!movimiento.EstaControlado()||movimiento.Inmovilizado||movimiento.EnImpulso)return false;
        CancelarAtaque();IniciarAtaque(2);esCargado=true;fuerzaCarga=Mathf.Clamp01(fuerza);duracionActual=corteConSable?.95f:.82f;momentoImpactoActual=corteConSable?.4f:.3f;
        return true;
    }
    public bool SolicitarLanzamiento()
    {
        if(!movimiento.EstaControlado()||movimiento.Inmovilizado||movimiento.EnImpulso)return false;
        if(objetivoAereo!=null&&objetivoAereo.Impacto.EnAire&&!movimiento.EnSuelo)
        {
            if(ataqueActivo)return false;
            Vector3 punto=objetivoAereo.GetComponent<Collider>().bounds.center;
            if(!objetivoAereo.Impacto.Lanzar(movimiento.ObtenerDireccion(),fuerzaRemate,-5))return false;
            EfectosImpacto.Emitir("Remate",punto,movimiento.ObtenerDireccion());EfectosImpacto.Acentuar(punto,.09f);
            objetivoAereo=null;movimiento.TerminarComboAereo();return true;
        }
        if(!movimiento.EnSuelo||Time.time<proximoLanzamiento||ataqueActivo&&(esCargado||esLanzamiento))return false;
        // La entrada se acepta en cualquier golpe normal, sin exigir un numero exacto.
        // Retener brevemente al rival recien empujado permite encadenar tambien tras el remate.
        if(ultimoObjetivoNormal!=null&&ultimoObjetivoNormal.EstaVivo()&&Time.time-ultimoImpactoNormal<.65f&&ultimoObjetivoNormal.Impacto.Actual==EstadoImpactoEnemigo.Estado.Lanzado)
        {
            Vector3 origen=GetComponent<Collider>().bounds.center;
            Vector3 frente=movimiento.ObtenerDireccionDeseada();
            foreach(var c in Physics.OverlapSphere(origen+frente*1.25f,radioUppercut,capaEnemigos,QueryTriggerInteraction.Ignore))
                if(c.GetComponentInParent<VidaEnemigo>()==ultimoObjetivoNormal&&!Physics.Linecast(origen,c.ClosestPoint(origen),capasObstaculos,QueryTriggerInteraction.Ignore))
                {ultimoObjetivoNormal.Impacto.Aturdir(.6f);break;}
        }
        return IniciarLanzamiento();
    }
    public bool IniciarLanzamiento()
    {
        if(!movimiento.EnSuelo||movimiento.Inmovilizado||movimiento.EnImpulso||Time.time<proximoLanzamiento||(ataqueActivo&&(esLanzamiento||esCargado)))return false;
        CancelarAtaque();IniciarAtaque(2);esCargado=esLanzamiento=true;duracionActual=.82f;momentoImpactoActual=.3f;
        proximoLanzamiento=Time.time+intervaloLanzamiento;
        movimiento.IniciarPasoAtaque(direccionAtaque,.2f,.14f);
        if(animacionUppercut!=null&&controladorAtaques!=null)
        {
            controladorAtaques[clipOriginal.name]=animacionUppercut;
            animador.SetFloat("VelocidadAtaque",animacionUppercut.length/duracionActual);
            animador.SetBool("EspejarAtaque",false);
            animador.CrossFadeInFixedTime("Base Layer.BasicAttack",.025f,0,0);
        }
        return true;
    }
    public void Interrumpir()=>CancelarAtaque();

    private void LateUpdate()
    {
        if (raizEsqueleto == null || pelvis == null || animador == null)
            return;
        int estado = Animator.StringToHash("Base Layer.BasicAttack");
        bool enAtaque = animador.GetCurrentAnimatorStateInfo(0).fullPathHash == estado || (animador.IsInTransition(0) && animador.GetNextAnimatorStateInfo(0).fullPathHash == estado);
        if (!enAtaque)
            return;
        // El clip puede traer un giro en los huesos aunque el Transform del modelo mire bien.
        // Alinear la pelvis conserva el balanceo del torso y la direccion real del golpe.
        Vector3 actual = Vector3.ProjectOnPlane(pelvis.TransformDirection(ejeLocalPelvis), Vector3.up);
        Vector3 esperado = Vector3.ProjectOnPlane(animador.transform.TransformDirection(ejeFrentePelvis), Vector3.up);
        if (actual.sqrMagnitude < 0.01f || esperado.sqrMagnitude < 0.01f)
            return;
        float correccion = Vector3.SignedAngle(actual, esperado, Vector3.up);
        raizEsqueleto.rotation = Quaternion.AngleAxis(correccion, Vector3.up) * raizEsqueleto.rotation;
    }

    public void AplicarGolpe()
    {
        if (!golpePendiente || !ataqueActivo || (!movimiento.EstaControlado()&&!asistiendo))
            return;
        golpePendiente = false;
        if(esLanzamiento)
        {
            EfectosImpacto.Emitir("Ascenso",GetComponent<Collider>().bounds.center+direccionAtaque*.7f,direccionAtaque,seguir:transform);
            var cercano=BuscarObjetivoLanzamiento();
            if(cercano!=null&&DanioCombate.Golpear(cercano,danioLanzamiento,direccionAtaque,false,false)&&cercano.EstaVivo()&&cercano.Impacto.Elevar(direccionAtaque,alturaUppercut))
            {objetivoAereo=cercano;golpesAereos=0;movimiento.IniciarElevacionCombate(cercano.transform,cercano.Impacto.AlturaElevacion);EfectosImpacto.Acentuar(cercano.transform.position,.055f);}
            AudioManager.Reproducir(SonidoJuego.Uppercut,transform.position);return;
        }
        if(esCargado)
        {
            if(corteConSable)sable.MostrarCargado(direccionAtaque);
            else AudioManager.Reproducir(SonidoJuego.Punetazo,transform.position);
            Vector3 origen=transform.position+Vector3.up*.25f+(corteConSable?Vector3.zero:direccionAtaque*1.2f);
            EfectosImpacto.Emitir("Descarga",GetComponent<Collider>().bounds.center+direccionAtaque*.8f,direccionAtaque,Mathf.Lerp(.6f,1.3f,fuerzaCarga));
            DanioCombate.Area(origen,corteConSable?sable.RadioCorteCargado:radioUppercut,Mathf.RoundToInt(Mathf.Lerp(.5f,1,fuerzaCarga)*(corteConSable?danioCargadoEspada:danioCargadoPunos)),direccionAtaque,corteConSable,corteConSable?0:empujeUppercut*Mathf.Lerp(.55f,1,fuerzaCarga),corteConSable?0:elevacionUppercut*Mathf.Lerp(.65f,1,fuerzaCarga));return;
        }
        if (corteConSable && sable != null)
            sable.MostrarSlash(pasoCombo, direccionAtaque);
        else AudioManager.Reproducir(SonidoJuego.Punetazo,transform.position);
        Vector3 origenActual=GetComponent<Collider>().bounds.center;
        Vector3 centroGolpe = origenActual + direccionAtaque * alcanceActual;
        bool aereo=objetivoAereo!=null&&objetivoAereo.EstaVivo()&&objetivoAereo.Impacto.EnAire&&!movimiento.EnSuelo;
        if(aereo){var c=objetivoAereo.GetComponent<Collider>();var punto=c.ClosestPoint(transform.position);if(Vector3.Distance(transform.position,punto)<3.2f)centroGolpe=Vector3.MoveTowards(punto,c.bounds.center,.15f);}
        Vector3 inicioGolpe=aereo?centroGolpe:origenAtaque+direccionAtaque*.35f;
        foreach (Collider alcanzado in Physics.OverlapCapsule(inicioGolpe,centroGolpe,radioActual+(pasoCombo==2?.15f:0),capaEnemigos,QueryTriggerInteraction.Ignore))
        {
            VidaEnemigo enemigo = alcanzado.GetComponentInParent<VidaEnemigo>();
            if (enemigo == null || enemigosGolpeados.Contains(enemigo))
                continue;
            if (Physics.Linecast(origenActual, alcanzado.ClosestPoint(origenActual), capasObstaculos, QueryTriggerInteraction.Ignore))
                continue;
            enemigosGolpeados.Add(enemigo);
            var resistencia=enemigo.GetComponent<ResistenciaJefe>();
            bool remate=!asistiendo&&(!aereo&&pasoCombo==2||aereo&&enemigo==objetivoAereo&&(golpesAereos+1>=(resistencia!=null?12:8)||resistencia!=null&&resistencia.GolpesRestantes<=1));
            Vector3 puntoImpacto=alcanzado.ClosestPoint(origenActual);
            if(DanioCombate.Golpear(enemigo,danioActual,direccionAtaque,corteConSable,punto:puntoImpacto,remate:remate)&&enemigo.EstaVivo())
            {
                if(!asistiendo&&!aereo){ultimoObjetivoNormal=enemigo;ultimoImpactoNormal=Time.time;}
                if(aereo&&enemigo==objetivoAereo)
                {
                    golpesAereos++;var r=enemigo.GetComponent<ResistenciaJefe>();int maximo=r!=null?12:8;
                    if(golpesAereos>=maximo||(r!=null&&r.GolpesRestantes<=0)){enemigo.Impacto.Lanzar(direccionAtaque,fuerzaRemate,2);objetivoAereo=null;movimiento.TerminarComboAereo();}
                    else movimiento.SostenerCombo(enemigo.transform);
                }
                else if(pasoCombo==2&&!asistiendo)enemigo.Impacto.Lanzar(direccionAtaque,fuerzaRemate,5);
            }
        }
        if(pasoCombo==1&&enemigosGolpeados.Count>0&&!asistiendo)CombateCooperativo.Activa?.VentanaCombo();
    }

    private VidaEnemigo BuscarObjetivoLanzamiento()
    {
        var propio=GetComponent<Collider>();Vector3 origen=propio!=null?propio.bounds.center:transform.position;
        Vector3 frente=Vector3.ProjectOnPlane(direccionAtaque,Vector3.up).normalized;
        Vector3 centro=origen+frente*1.25f;float mejor=float.PositiveInfinity;VidaEnemigo elegido=null;
        foreach(var c in Physics.OverlapSphere(centro,radioUppercut,capaEnemigos,QueryTriggerInteraction.Ignore))
        {
            var v=c.GetComponentInParent<VidaEnemigo>();if(v==null||!v.EstaVivo()||v.Protegido||v.Impacto==null||!v.Impacto.PuedeElevarse)continue;
            Vector3 hacia=Vector3.ProjectOnPlane(c.bounds.center-origen,Vector3.up);
            bool dentro=c.ClosestPoint(origen)==origen;
            float alineacion=dentro?1:Vector3.Dot(frente,hacia.normalized);
            if(!dentro&&alineacion<Mathf.Cos(anguloLanzamiento*Mathf.Deg2Rad))continue;
            Vector3 punto=c.ClosestPoint(origen+frente*.05f);
            if(Physics.Linecast(origen,punto,capasObstaculos,QueryTriggerInteraction.Ignore))continue;
            float puntuacion=Vector3.Distance(origen,punto)+(1-alineacion)*2;
            if(puntuacion<mejor){mejor=puntuacion;elegido=v;}
        }
        return elegido;
    }

    private void CancelarAtaque()
    {
        asistiendo=esCargado=esLanzamiento=false;
        if (movimiento != null) movimiento.CancelarPasoAtaque();
        if (sable != null)
            sable.TerminarCorte();
        if (ataqueActivo && animador != null)
            animador.ResetTrigger("Atacar");
        ataqueActivo = false;
        if (movimiento != null)
            movimiento.LiberarDireccion();
        golpePendiente = false;
        comboSolicitado = false;
        pasoCombo = -1;
        finUltimoAtaque = -10f;
    }

    private void OnDisable() => CancelarAtaque();
    private void OnDestroy()
    {
        if (controladorAtaques == null)
            return;
        if (animador != null)
            animador.runtimeAnimatorController = controladorOriginal;
        Destroy(controladorAtaques);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 direccion = movimiento != null ? movimiento.ObtenerDireccion() : transform.forward;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position + direccion * alcanceGolpe, radioGolpe);
    }
}
