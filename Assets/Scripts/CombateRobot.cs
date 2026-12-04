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
    [SerializeField]
    private AnimationClip[] animacionesCombo = new AnimationClip[3];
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
        if (!movimiento.EstaControlado() || movimiento.EnImpulso)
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
            if (pasoCombo < 2 && tiempoTranscurrido >= duracionActual * (corteConSable ? 0.15f : 0.5f) && accionAtacar.WasPressedThisFrame())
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
            if (comboSolicitado)
            {
                IniciarAtaque(pasoCombo + 1);
                return;
            }
        }

        if (accionAtacar.WasPressedThisFrame())
        {
            int siguiente = Time.time - finUltimoAtaque <= ventanaCombo ? (pasoCombo + 1) % 3 : 0;
            IniciarAtaque(siguiente);
        }
    }

    private void IniciarAtaque(int paso)
    {
        pasoCombo = paso;
        tiempoTranscurrido = 0f;
        corteConSable = sable != null && sable.Equipado;
        duracionActual = Mathf.Max(intervaloAtaque, corteConSable ? sable.Duracion(paso) : duracionGolpe);
        alcanceActual = corteConSable ? sable.Alcance : alcanceGolpe;
        radioActual = corteConSable ? sable.Radio : radioGolpe;
        danioActual = corteConSable ? sable.Danio(paso) : danio + (paso == 2 ? 1 : 0);
        momentoImpactoActual = momentosImpactoCombo != null && paso >= 0 && paso < momentosImpactoCombo.Length ? Mathf.Clamp01(momentosImpactoCombo[paso]) : 0.35f;
        if (corteConSable)
            momentoImpactoActual = 0.45f;
        ataqueActivo = true;
        if (corteConSable)
            sable.IniciarCorte(paso, duracionActual);
        golpePendiente = true;
        comboSolicitado = false;
        direccionAtaque = movimiento.ObtenerDireccionDeseada();
        movimiento.FijarDireccion(direccionAtaque);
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
        if (!golpePendiente || !ataqueActivo || !movimiento.EstaControlado())
            return;
        golpePendiente = false;
        if (corteConSable && sable != null)
            sable.MostrarSlash(pasoCombo, direccionAtaque);
        Vector3 centro = transform.position + direccionAtaque * alcanceActual;
        foreach (Collider alcanzado in Physics.OverlapSphere(centro, radioActual, capaEnemigos, QueryTriggerInteraction.Ignore))
        {
            VidaEnemigo enemigo = alcanzado.GetComponentInParent<VidaEnemigo>();
            if (enemigo == null || enemigosGolpeados.Contains(enemigo))
                continue;
            if (Physics.Linecast(transform.position, alcanzado.ClosestPoint(transform.position), capasObstaculos, QueryTriggerInteraction.Ignore))
                continue;
            enemigosGolpeados.Add(enemigo);
            if (corteConSable)
                enemigo.RecibirDanioPorCorte(danioActual, direccionAtaque, pasoCombo == 2 ? Vector3.Cross(Vector3.up, direccionAtaque) : Vector3.up);
            else
                enemigo.RecibirDanio(danioActual);
            if (enemigo.TryGetComponent(out EnemigoEmbestida comportamiento))
                comportamiento.RecibirEmpuje(direccionAtaque);
            else if (enemigo.TryGetComponent(out EnemigoTirador tirador))
                tirador.RecibirEmpuje(direccionAtaque);
            else if (enemigo.TryGetComponent(out Rigidbody cuerpo))
                cuerpo.AddForce(direccionAtaque * 3f, ForceMode.VelocityChange);
        }
    }

    private void CancelarAtaque()
    {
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
