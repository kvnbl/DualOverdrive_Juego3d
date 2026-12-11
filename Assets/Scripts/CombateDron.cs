using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(300)]
[RequireComponent(typeof(MovimientoRobot))]
public class CombateDron : MonoBehaviour
{
    [SerializeField]
    [Min(.05f)] private float danio = .75f;
    [SerializeField]
    private float alcanceDisparo = 20f;
    [SerializeField]
    private LayerMask capasDisparo;
    [SerializeField]
    private float intervaloAtaque = 0.18f;
    [Header("Apuntado con la camara")]
    [SerializeField] private bool apuntarConCamara = true;
    [SerializeField] private bool mostrarMira = true;
    private bool disparoSolicitado;
    private bool disparoNormalPendiente;
    private float finSolicitudNormal;
    private Camera camaraApuntado;
    private Vector3 objetivoMira;
    private readonly RaycastHit[] impactosMira = new RaycastHit[32];
    [Header("Proyectil: arrastra aqui otro prefab visual")]
    [SerializeField]
    private GameObject prefabProyectil;
    [SerializeField, Min(1f)]
    private float velocidadProyectil = 28f;
    [SerializeField]
    private Transform puntoDisparo;
    [SerializeField]
    private Transform visualDron;
    private Vector3 ultimaDireccionDisparo;
    private float finOrientacionApoyo;
    [Header("Embestida")]
    [SerializeField]
    private int danioEmbestida = 2;
    [SerializeField]
    private float velocidadEmbestida = 24f;
    [SerializeField]
    private float duracionEmbestida = 0.4f;
    [SerializeField]
    private float recuperacionEmbestida = 0.7f;
    [SerializeField]
    private float radioEmbestida = 0.65f;
    [Header("Rafaga de apoyo del robot")]
    [SerializeField, Min(1)]
    private int disparosApoyo = 5;
    [SerializeField, Min(0.08f)]
    private float intervaloApoyo = 0.15f;
    [SerializeField, Min(0.5f)]
    private float recargaApoyo = 5f;
    [SerializeField,Min(.5f)] private float recargaApoyoCargado=5f;
    [SerializeField]
    private bool apoyoAutomatico = true;
    private MovimientoRobot robotApoyado;
    private int disparosPendientes;
    private float proximoDisparoApoyo, proximoApoyo;
    private float proximoApoyoCargado;
    public float TiempoRecargaApoyo => Mathf.Max(0, proximoApoyo - Time.time);
    public float TiempoRecargaApoyoCargado=>Mathf.Max(0,proximoApoyoCargado-Time.time);
    public float DisponibilidadApoyoCargado=>1-Mathf.Clamp01(TiempoRecargaApoyoCargado/Mathf.Max(.5f,recargaApoyoCargado));
    public bool ApoyoAutomatico => apoyoAutomatico;
    public bool EnEmbestida => embistiendo && movimiento != null && movimiento.EnImpulso;
    private float tiempoAtaque;
    private float siguienteEmbestida;
    private bool embistiendo;
    private MovimientoRobot movimiento;
    private Rigidbody cuerpo;
    private InputAction accionAtacar;
    private InputAction accionEspecial;
    private Vector3 direccionEmbestida;
    private VidaEnemigo objetivoApoyo;
    private int disparosCombo;
    private float avanzarApoyoHasta;
    public int DisparosConjuntos {get;private set;}
    [SerializeField] private GameObject prefabExplosionCargada;
    [SerializeField, Min(.5f)] private float radioExplosionCargada=4;
    [SerializeField, Min(.1f)] private float escalaExplosionCargada=1.1f;
    [SerializeField,Min(1)] float danioCargadoMinimo=4,danioCargadoMaximo=8;
    [Header("Disparo con carga completa")]
    [SerializeField,Min(2.5f)] float tamanoProyectilCargaCompleta=3.75f;
    [SerializeField,Min(1)] float multiplicadorExplosionCargaCompleta=1.3f;
    [SerializeField,Min(1)] float multiplicadorRadioCargaCompleta=1.2f;
    [SerializeField] Color colorExteriorCargaCompleta=new Color(.08f,1,.25f),colorInteriorCargaCompleta=new Color(.08f,.55f,1);
    private readonly HashSet<VidaEnemigo> enemigosGolpeados = new HashSet<VidaEnemigo>();
    private void Awake()
    {
        movimiento = GetComponent<MovimientoRobot>();
        cuerpo = GetComponent<Rigidbody>();
        camaraApuntado = Camera.main;
        accionAtacar = InputSystem.actions.FindAction("Player/Attack", true);
        accionEspecial = InputSystem.actions.FindAction("Player/Dash", true);
        proximoApoyo = Time.time + recargaApoyo;
    }

    private void Update()
    {
        tiempoAtaque -= Time.deltaTime;
        if (Time.timeScale <= 0f || MenuJuego.BloqueaEntrada)
        {
            disparoNormalPendiente=disparoSolicitado=false;
            CancelarApoyo();
            CancelarEmbestida();
            return;
        }

        if (!movimiento.EstaControlado())
        {
            disparoNormalPendiente=disparoSolicitado=false;
            if (embistiendo)
                CancelarEmbestida();
            if (CombateCooperativo.Activa==null && apoyoAutomatico && disparosPendientes == 0 && Time.time >= proximoApoyo)
                IntentarApoyo();
            ActualizarApoyo();
            return;
        }

        CancelarApoyo();
        if(CombateCooperativo.Activa!=null&&CombateCooperativo.Activa.BloqueaNormal(movimiento))
        {
            if(!CombateCooperativo.Activa.EnAtaqueConjunto&&accionEspecial.WasPressedThisFrame())CombateCooperativo.Activa.CancelarCarga();
            else {disparoNormalPendiente=disparoSolicitado=false;return;}
        }
        if (embistiendo && !movimiento.EnImpulso)
            embistiendo = false;
        if (accionEspecial.WasPressedThisFrame() && Time.time >= siguienteEmbestida && movimiento.IniciarImpulso(movimiento.ObtenerDireccion(), velocidadEmbestida, duracionEmbestida, true))
        {
            embistiendo = true;
            direccionEmbestida = movimiento.ObtenerDireccion();
            enemigosGolpeados.Clear();
            siguienteEmbestida = Time.time + duracionEmbestida + recuperacionEmbestida;
        }

        if (embistiendo)
        {
            return;
        }

        if (CombateCooperativo.Activa==null&&accionAtacar.IsPressed() && tiempoAtaque <= 0f)
        {
            tiempoAtaque = intervaloAtaque;
            disparoSolicitado = true;
        }
    }

    private void FixedUpdate()
    {
        if(!movimiento.EstaControlado()&&disparosPendientes>0&&Time.time<avanzarApoyoHasta&&BuscarObjetivoApoyo(out var blanco))
        {
            Vector3 rumbo=blanco-cuerpo.position;float d=rumbo.magnitude;var avance=rumbo.normalized*Mathf.Min(14,Mathf.Max(0,d-6)*4);
            if(!Physics.SphereCast(cuerpo.position,.5f,rumbo.normalized,out _,avance.magnitude*Time.fixedDeltaTime+.15f,CapasJuego.Escenario,QueryTriggerInteraction.Ignore))cuerpo.linearVelocity=movimiento.LimitarDesplazamientoDron(avance,Time.fixedDeltaTime);
        }
        if (!embistiendo || !movimiento.EstaControlado())
            return;
        // Comprobar el recorrido completo de la embestida.
        foreach (Collider alcanzado in Physics.OverlapSphere(transform.position, radioEmbestida, capasDisparo, QueryTriggerInteraction.Ignore))
            Golpear(alcanzado);
        RaycastHit[] impactos = Physics.SphereCastAll(transform.position, radioEmbestida, direccionEmbestida, velocidadEmbestida * Time.fixedDeltaTime, capasDisparo, QueryTriggerInteraction.Ignore);
        Array.Sort(impactos, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit impacto in impactos)
        {
            if (impacto.collider.transform.IsChildOf(transform))
                continue;
            if (impacto.collider.GetComponentInParent<VidaEnemigo>() == null)
            {
                movimiento.CancelarImpulso();
                cuerpo.linearVelocity = new Vector3(0f, cuerpo.linearVelocity.y, 0f);
                embistiendo = false;
                break;
            }

            Golpear(impacto.collider);
        }
    }

    private void Golpear(Collider alcanzado)
    {
        VidaEnemigo enemigo = alcanzado.GetComponentInParent<VidaEnemigo>();
        if (enemigo == null || enemigosGolpeados.Contains(enemigo))
            return;
        Vector3 punto = alcanzado.ClosestPoint(transform.position);
        if (Physics.Linecast(transform.position, punto, out RaycastHit obstaculo, capasDisparo, QueryTriggerInteraction.Ignore) && obstaculo.collider.GetComponentInParent<VidaEnemigo>() != enemigo)
            return;
        enemigosGolpeados.Add(enemigo);
        DanioCombate.Golpear(enemigo,danioEmbestida,direccionEmbestida);
    }

    public void ConfigurarApoyo(MovimientoRobot robot) => robotApoyado = robot;
    public bool IntentarApoyo()=>IntentarApoyo(null);
    public bool IntentarApoyo(VidaEnemigo preferido)
    {
        objetivoApoyo=preferido;
        if (!isActiveAndEnabled || movimiento == null || movimiento.EstaControlado() || robotApoyado == null || !robotApoyado.isActiveAndEnabled || !robotApoyado.EstaControlado() || Time.timeScale <= 0f || Time.time < proximoApoyo || disparosPendientes > 0)
            return false;
        var vida = GetComponent<VidaRobot>();
        if (vida != null && !vida.EstaVivo())
            return false;
        if (!BuscarObjetivoApoyo(out _))
            return false;
        disparosPendientes = Mathf.Max(1, disparosApoyo);
        avanzarApoyoHasta=Time.time+.35f;proximoDisparoApoyo = avanzarApoyoHasta;
        proximoApoyo = Time.time + Mathf.Max(recargaApoyo, disparosPendientes * intervaloApoyo);
        return true;
    }

    public void CancelarApoyo() => disparosPendientes = 0;
    private void ActualizarApoyo()
    {
        if (disparosPendientes <= 0)
            return;
        if (robotApoyado == null || !robotApoyado.isActiveAndEnabled || !robotApoyado.EstaControlado())
        {
            CancelarApoyo();
            return;
        }

        if (Time.time < proximoDisparoApoyo)
            return;
        if (!BuscarObjetivoApoyo(out Vector3 objetivo))
        {
            CancelarApoyo();
            return;
        }

        Vector3 direccion = objetivo - transform.position;
        Disparar(direccion.normalized, objetivo);
        disparosPendientes--;
        proximoDisparoApoyo = Time.time + Mathf.Max(0.08f, intervaloApoyo);
    }

    private bool BuscarObjetivoApoyo(out Vector3 objetivo)
    {
        objetivo = Vector3.zero;
        if (robotApoyado == null || !robotApoyado.isActiveAndEnabled || !robotApoyado.EstaControlado())
            return false;
        Vector3 frente = robotApoyado.ObtenerDireccion();
        if(objetivoApoyo!=null&&objetivoApoyo.EstaVivo())
        {
            var c=objetivoApoyo.GetComponent<Collider>();var p=c!=null?c.bounds.center:objetivoApoyo.transform.position;
            if(Vector3.Distance(transform.position,p)<=alcanceDisparo&&!Physics.Linecast(transform.position,p,CapasJuego.Escenario,QueryTriggerInteraction.Ignore)){objetivo=p;return true;}
        }
        float mejorDistancia = float.PositiveInfinity;
        // El apoyo requiere un enemigo al frente y sin paredes de por medio.
        foreach (Collider candidato in Physics.OverlapSphere(robotApoyado.transform.position, alcanceDisparo, capasDisparo, QueryTriggerInteraction.Ignore))
        {
            var enemigo = candidato.GetComponentInParent<VidaEnemigo>();
            if (enemigo == null || !enemigo.EstaVivo())
                continue;
            Vector3 centro = candidato.bounds.center;
            Vector3 desdeRobot = Vector3.ProjectOnPlane(centro - robotApoyado.transform.position, Vector3.up);
            if (desdeRobot.sqrMagnitude > 0.01f && Vector3.Dot(desdeRobot.normalized, frente) < 0.5f)
                continue;
            Vector3 desdeDron = centro - transform.position;
            if (desdeDron.sqrMagnitude > alcanceDisparo * alcanceDisparo || desdeDron.sqrMagnitude < 0.001f)
                continue;
            if (Physics.Raycast(transform.position, desdeDron.normalized, out RaycastHit impacto, desdeDron.magnitude + 0.05f, capasDisparo, QueryTriggerInteraction.Ignore) && impacto.collider.GetComponentInParent<VidaEnemigo>() != enemigo)
                continue;
            if (desdeRobot.sqrMagnitude >= mejorDistancia)
                continue;
            mejorDistancia = desdeRobot.sqrMagnitude;
            objetivo = centro;
        }

        return !float.IsPositiveInfinity(mejorDistancia);
    }

    private void Disparar() => Disparar(movimiento.ObtenerDireccion());
    private void Disparar(Vector3 direccion, Vector3? objetivo = null)
    {
        if(movimiento.EstaControlado()&&++disparosCombo%3==0)CombateCooperativo.Activa?.VentanaCombo();
        AudioManager.Reproducir(SonidoJuego.DisparoDron, transform.position);
        direccion.Normalize();
        ultimaDireccionDisparo = direccion;
        finOrientacionApoyo = Time.time + 0.2f;
        // Orientar el canon antes de calcular la salida.
        if (visualDron != null)
            visualDron.rotation = Quaternion.LookRotation(direccion);
        Vector3 origen = puntoDisparo != null ? puntoDisparo.position : transform.position + direccion * 0.5f;
        Vector3 salida = origen - transform.position;
        // No crear balas al otro lado de una pared pegada al dron.
        if (salida.sqrMagnitude > 0.0001f && Physics.Raycast(transform.position, salida.normalized, out RaycastHit pared, salida.magnitude, capasDisparo, QueryTriggerInteraction.Ignore))
            origen = pared.point - salida.normalized * 0.01f;
        if (objetivo.HasValue)
            direccion = (objetivo.Value - origen).normalized;
        ultimaDireccionDisparo = direccion;
        if (prefabProyectil != null)
        {
            var bala = new GameObject("ProyectilDron");
            bala.transform.position = origen;
            bala.AddComponent<ProyectilDron>().Preparar(prefabProyectil, direccion, velocidadProyectil, alcanceDisparo, danio, capasDisparo, movimiento);
            return;
        }

        Ray rayo = new Ray(origen, direccion);
        if (Physics.Raycast(rayo, out RaycastHit impacto, alcanceDisparo, capasDisparo, QueryTriggerInteraction.Ignore))
        {
            var mecanismo = impacto.collider.GetComponentInParent<MecanismoDron>();
            if (mecanismo != null) mecanismo.RecibirImpacto(movimiento, 1);
            var nucleo=impacto.collider.GetComponentInParent<NucleoJaula>();
            if(nucleo!=null)nucleo.RecibirImpacto(movimiento,danio);
            var enemigo = impacto.collider.GetComponentInParent<VidaEnemigo>();
            if (enemigo != null)
                DanioCombate.Golpear(enemigo,danio,direccion,false,false,false);
        }
    }

    private void LateUpdate()
    {
        ActualizarDisparoNormal();
        if (movimiento.EstaControlado() && apuntarConCamara && Time.timeScale > 0f)
        {
            objetivoMira = ObtenerObjetivoMira();
            Vector3 rumbo = objetivoMira - transform.position;
            if(visualDron!=null&&camaraApuntado!=null)visualDron.rotation=camaraApuntado.transform.rotation;
            if (disparoSolicitado && !embistiendo) Disparar(rumbo.normalized, objetivoMira);
        }
        else if (disparoSolicitado && movimiento.EstaControlado() && !embistiendo && Time.timeScale > 0f) Disparar();
        disparoSolicitado = false;
        if (visualDron != null && !movimiento.EstaControlado() && Time.time < finOrientacionApoyo)
            visualDron.rotation = Quaternion.LookRotation(ultimaDireccionDisparo);
    }
    public bool DispararCargado(float carga)
    {
        if(!movimiento.EstaControlado()||movimiento.Inmovilizado||EnEmbestida||(TryGetComponent<EscudoDron>(out var escudo)&&escudo.Activo))return false;
        carga=Mathf.Clamp01(carga);bool completa=carga>=1f;
        var objetivo=ObtenerObjetivoMira();var origen=puntoDisparo!=null?puntoDisparo.position:transform.position;
        if(Physics.Linecast(transform.position,origen,out var hit,CapasJuego.Escenario,QueryTriggerInteraction.Ignore))origen=hit.point+hit.normal*.02f;
        EfectosImpacto.Emitir("Descarga",origen,objetivo-origen,.7f);
        var g=new GameObject("Disparo");g.transform.position=origen;
        var bala=g.AddComponent<ProyectilDron>();bala.Preparar(prefabProyectil,objetivo-origen,velocidadProyectil*.85f,alcanceDisparo*1.4f,Mathf.Lerp(danioCargadoMinimo,danioCargadoMaximo,Mathf.Clamp01(carga)),capasDisparo,movimiento);
        if(completa)bala.ConfigurarCarga(radioExplosionCargada*multiplicadorRadioCargaCompleta,prefabExplosionCargada,escalaExplosionCargada*multiplicadorExplosionCargaCompleta,tamanoProyectilCargaCompleta,colorExteriorCargaCompleta,colorInteriorCargaCompleta);
        else bala.ConfigurarCarga(radioExplosionCargada,prefabExplosionCargada,escalaExplosionCargada);
        AudioManager.Reproducir(SonidoJuego.DisparoCargado,origen);return true;
    }
    public void SolicitarDisparoNormal()
    {
        if(!PuedeDispararNormal())return;
        disparoNormalPendiente=true;finSolicitudNormal=Time.time+Mathf.Max(.18f,intervaloAtaque);
    }
    bool PuedeDispararNormal()=>movimiento!=null&&movimiento.EstaControlado()&&!movimiento.Inmovilizado&&!EnEmbestida&&Time.timeScale>0&&!MenuJuego.BloqueaEntrada&&!(CombateCooperativo.Activa!=null&&CombateCooperativo.Activa.BloqueaNormal(movimiento))&&!(TryGetComponent<EscudoDron>(out var e)&&e.Activo);
    void ActualizarDisparoNormal()
    {
        if(!disparoNormalPendiente)return;
        if(Time.time>finSolicitudNormal||!PuedeDispararNormal()){disparoNormalPendiente=false;return;}
        if(tiempoAtaque>0)return;
        disparoNormalPendiente=false;tiempoAtaque=Mathf.Max(.05f,intervaloAtaque);disparoSolicitado=true;
    }
    public bool LanzarApoyoCargado(VidaEnemigo enemigo)
    {
        if(enemigo==null||!enemigo.EstaVivo()||!isActiveAndEnabled||movimiento.EstaControlado()||!GetComponent<VidaRobot>().EstaVivo()||Time.time<proximoApoyoCargado)return false;
        Vector3 centro=enemigo.GetComponent<Collider>().bounds.center;
        if(Physics.Linecast(transform.position,centro,CapasJuego.Escenario,QueryTriggerInteraction.Ignore))return false;
        CancelarApoyo();
        var g=new GameObject("Asistencia");g.transform.position=puntoDisparo!=null?puntoDisparo.position:transform.position;g.AddComponent<ProyectilApoyo>().Preparar(movimiento,centro,prefabProyectil);
        proximoApoyoCargado=Time.time+recargaApoyoCargado;AudioManager.Reproducir(SonidoJuego.DisparoCargado,transform.position);return true;
    }
    public void DispararDuranteConjunto()
    {
        var objetivo=ObtenerObjetivoMira();Disparar((objetivo-transform.position).normalized,objetivo);DisparosConjuntos++;
    }

    public Vector3 ObtenerObjetivoMira()
    {
        if (camaraApuntado == null) camaraApuntado = Camera.main;
        if (camaraApuntado == null) return transform.position + movimiento.ObtenerDireccion() * alcanceDisparo;
        Ray rayo = camaraApuntado.ViewportPointToRay(new Vector3(.5f, .5f));
        float alcance = alcanceDisparo + Vector3.Distance(camaraApuntado.transform.position, transform.position);
        int n = Physics.RaycastNonAlloc(rayo, impactosMira, alcance, capasDisparo, QueryTriggerInteraction.Ignore);
        RaycastHit[] lista = impactosMira;
        if (n == lista.Length) { lista = Physics.RaycastAll(rayo, alcance, capasDisparo, QueryTriggerInteraction.Ignore); n = lista.Length; }
        float cercano = alcance;
        for (int i = 0; i < n; i++)
        {
            if(lista[i].collider.GetComponentInParent<MovimientoRobot>()!=null)continue;
            if(lista[i].distance<Vector3.Dot(transform.position-rayo.origin,rayo.direction)+.25f)continue;
            cercano = Mathf.Min(cercano, lista[i].distance);
        }
        float minimo=Mathf.Max(1,Vector3.Dot(transform.position-rayo.origin,rayo.direction)+1);
        return rayo.GetPoint(Mathf.Max(minimo,cercano));
    }

    private void CancelarEmbestida()
    {
        if (embistiendo && movimiento != null)
            movimiento.CancelarImpulso();
        embistiendo = false;
        enemigosGolpeados.Clear();
    }

    private void OnDisable()
    {
        disparoNormalPendiente=disparoSolicitado=false;tiempoAtaque=0;
        CancelarApoyo();
        CancelarEmbestida();
    }

    private void OnGUI()
    {
        if (InterfazTactica.Activa==null && mostrarMira && apuntarConCamara && movimiento != null && movimiento.EstaControlado() && Time.timeScale > 0f)
        {
            Color previo = GUI.color;
            GUI.color = movimiento.LimiteDronActivo && movimiento.DistanciaAlRobot > movimiento.DistanciaMaximaAlRobot * .85f ? new Color(1f, .65f, .12f) : Color.cyan;
            float xMira = Screen.width * .5f, yMira = Screen.height * .5f;
            GUI.DrawTexture(new Rect(xMira - 8, yMira - 1, 5, 2), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(xMira + 3, yMira - 1, 5, 2), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(xMira - 1, yMira - 8, 2, 5), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(xMira - 1, yMira + 3, 2, 5), Texture2D.whiteTexture);
            GUI.color = previo;
        }
        if (InterfazTactica.Activa != null)
            return;
        if (robotApoyado != null && robotApoyado.isActiveAndEnabled && robotApoyado.EstaControlado())
        {
            float restante = Mathf.Max(0f, proximoApoyo - Time.time);
            string estado = disparosPendientes > 0 ? "Disparando" : restante > 0f ? restante.ToString("0.0") + " s" : "Listo";
            GUI.Label(new Rect(18, Screen.height - 42, 260, 26), "Apoyo del dron: " + estado);
        }

        if (movimiento == null || !movimiento.EstaControlado() || !movimiento.PuedeVolar)
            return;
        float ancho = 220f;
        float x = (Screen.width - ancho) * 0.5f;
        float y = Screen.height - 62f;
        Color anterior = GUI.color;
        GUI.color = new Color(0.08f, 0.1f, 0.15f, 0.9f);
        GUI.DrawTexture(new Rect(x, y, ancho, 18f), Texture2D.whiteTexture);
        GUI.color = movimiento.EnergiaVuelo > 0.25f ? Color.cyan : Color.yellow;
        GUI.DrawTexture(new Rect(x + 2f, y + 2f, (ancho - 4f) * movimiento.EnergiaVuelo, 14f), Texture2D.whiteTexture);
        GUI.color = anterior;
        GUI.Label(new Rect(x, y - 24f, ancho, 24f), "Energia de vuelo");
    }
}
