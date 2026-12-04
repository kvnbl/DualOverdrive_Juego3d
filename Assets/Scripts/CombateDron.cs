using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(MovimientoRobot))]
public class CombateDron : MonoBehaviour
{
    [SerializeField]
    private int danio = 1;
    [SerializeField]
    private float alcanceDisparo = 20f;
    [SerializeField]
    private LayerMask capasDisparo;
    [SerializeField]
    private float intervaloAtaque = 0.35f;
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
    private float velocidadEmbestida = 16f;
    [SerializeField]
    private float duracionEmbestida = 0.2f;
    [SerializeField]
    private float recuperacionEmbestida = 0.7f;
    [SerializeField]
    private float radioEmbestida = 0.65f;
    [Header("Rafaga de apoyo del robot")]
    [SerializeField, Min(1)]
    private int disparosApoyo = 3;
    [SerializeField, Min(0.08f)]
    private float intervaloApoyo = 0.15f;
    [SerializeField, Min(0.5f)]
    private float recargaApoyo = 5f;
    [SerializeField]
    private bool apoyoAutomatico = true;
    private MovimientoRobot robotApoyado;
    private int disparosPendientes;
    private float proximoDisparoApoyo, proximoApoyo;
    public float TiempoRecargaApoyo => Mathf.Max(0, proximoApoyo - Time.time);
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
    private readonly HashSet<VidaEnemigo> enemigosGolpeados = new HashSet<VidaEnemigo>();
    private void Awake()
    {
        movimiento = GetComponent<MovimientoRobot>();
        cuerpo = GetComponent<Rigidbody>();
        accionAtacar = InputSystem.actions.FindAction("Player/Attack", true);
        accionEspecial = InputSystem.actions.FindAction("Player/Special", true);
        proximoApoyo = Time.time + recargaApoyo;
    }

    private void Update()
    {
        tiempoAtaque -= Time.deltaTime;
        if (Time.timeScale <= 0f)
        {
            CancelarApoyo();
            CancelarEmbestida();
            return;
        }

        if (!movimiento.EstaControlado())
        {
            if (embistiendo)
                CancelarEmbestida();
            if (apoyoAutomatico && disparosPendientes == 0 && Time.time >= proximoApoyo)
                IntentarApoyo();
            ActualizarApoyo();
            return;
        }

        CancelarApoyo();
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

        if (accionAtacar.IsPressed() && tiempoAtaque <= 0f)
        {
            tiempoAtaque = intervaloAtaque;
            Disparar();
        }
    }

    private void FixedUpdate()
    {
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
        enemigo.RecibirDanio(danioEmbestida);
        if (enemigo.TryGetComponent(out EnemigoEmbestida comportamiento))
            comportamiento.RecibirEmpuje(direccionEmbestida);
        else if (enemigo.TryGetComponent(out EnemigoTirador tirador))
            tirador.RecibirEmpuje(direccionEmbestida);
    }

    public void ConfigurarApoyo(MovimientoRobot robot) => robotApoyado = robot;
    public bool IntentarApoyo()
    {
        if (!isActiveAndEnabled || movimiento == null || movimiento.EstaControlado() || robotApoyado == null || !robotApoyado.isActiveAndEnabled || !robotApoyado.EstaControlado() || Time.timeScale <= 0f || Time.time < proximoApoyo || disparosPendientes > 0)
            return false;
        var vida = GetComponent<VidaRobot>();
        if (vida != null && !vida.EstaVivo())
            return false;
        if (!BuscarObjetivoApoyo(out _))
            return false;
        disparosPendientes = Mathf.Max(1, disparosApoyo);
        proximoDisparoApoyo = Time.time;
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
            bala.AddComponent<ProyectilDron>().Preparar(prefabProyectil, direccion, velocidadProyectil, alcanceDisparo, danio, capasDisparo);
            return;
        }

        Ray rayo = new Ray(origen, direccion);
        if (Physics.Raycast(rayo, out RaycastHit impacto, alcanceDisparo, capasDisparo, QueryTriggerInteraction.Ignore))
        {
            var enemigo = impacto.collider.GetComponentInParent<VidaEnemigo>();
            if (enemigo != null)
                enemigo.RecibirDanio(danio);
        }
    }

    private void LateUpdate()
    {
        if (visualDron != null && !movimiento.EstaControlado() && Time.time < finOrientacionApoyo)
            visualDron.rotation = Quaternion.LookRotation(ultimaDireccionDisparo);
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
        CancelarApoyo();
        CancelarEmbestida();
    }

    private void OnGUI()
    {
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
