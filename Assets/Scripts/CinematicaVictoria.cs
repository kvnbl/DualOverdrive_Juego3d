using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class CinematicaVictoria : MonoBehaviour
{
    public bool EnCurso { get; private set; }

    public bool Completada { get; private set; }

    public void Iniciar(MovimientoRobot personaje)
    {
        if (EnCurso || Completada || personaje == null)
            return;
        EnCurso = true;
        StartCoroutine(Secuencia(personaje));
    }

    private IEnumerator Secuencia(MovimientoRobot personaje)
    {
        var estado = FindFirstObjectByType<EstadoFabrica>();
        if (estado != null)
            estado.PrepararVictoria();
        var control = FindFirstObjectByType<ControlPersonajes>();
        if (control != null)
            control.SuspenderPartida();
        foreach (var actor in FindObjectsByType<MovimientoRobot>(FindObjectsSortMode.None))
        {
            actor.enabled = false;
            if (actor.TryGetComponent(out Rigidbody rb))
            {
                if (!rb.isKinematic) rb.linearVelocity = Vector3.zero;
                rb.isKinematic = true;
            }

            foreach (var c in actor.GetComponentsInChildren<Collider>())
                c.enabled = false;
            if (actor.TryGetComponent(out CombateRobot combate))
                combate.enabled = false;
            if (actor.TryGetComponent(out CombateDron dron))
                dron.enabled = false;
        }

        foreach (var lienzo in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            lienzo.enabled = false;
        var camara = Camera.main;
        var seguimiento = camara != null ? camara.GetComponent<CamaraRobot>() : null;
        if (seguimiento != null)
            seguimiento.enabled = false;
        var animador = personaje.GetComponentInChildren<Animator>();
        Vector3 inicio = personaje.transform.position;
        if (animador != null && animador.runtimeAnimatorController != null && animador.HasState(0, Animator.StringToHash("Base Layer.Victoria")))
        {
            animador.SetBool("HaciendoDash", false);
            animador.SetBool("Moviendo", false);
            animador.SetBool("EnSuelo", true);
            animador.ResetTrigger("Atacar");
            animador.ResetTrigger("Saltar");
            animador.CrossFade("Base Layer.Victoria", 0.12f);
        }

        if (camara != null)
        {
            Vector3 desde = camara.transform.position;
            Quaternion rotacion = camara.transform.rotation;
            Vector3 hacia = inicio + new Vector3(-3.2f, 2.2f, -5);
            for (float t = 0; t < 0.8f; t += Time.deltaTime)
            {
                float f = Mathf.SmoothStep(0, 1, t / 0.8f);
                camara.transform.position = Vector3.Lerp(desde, hacia, f);
                camara.transform.rotation = Quaternion.Slerp(rotacion, Quaternion.LookRotation(inicio + Vector3.up * 0.6f - hacia), f);
                yield return null;
            }
        }

        yield return new WaitForSeconds(0.5f);
        EfectoTeletransporte.Emitir(personaje.transform,1.4f);
        if(control!=null){var companero=control.Robot==personaje?control.Dron:control.Robot;if(companero!=null&&companero.GetComponent<VidaRobot>().EstaVivo())EfectoTeletransporte.Emitir(companero.transform,1.4f);}
        var negro = new GameObject("Fundido final");
        var canvas = negro.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32760;
        negro.AddComponent<CanvasScaler>();
        var grupo = negro.AddComponent<CanvasGroup>();
        grupo.alpha = 0;
        var pantalla = new GameObject("Pantalla negra").AddComponent<Image>();
        pantalla.transform.SetParent(negro.transform, false);
        pantalla.color = Color.black;
        var rect = pantalla.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        Vector3 escala = personaje.transform.localScale;
        for (float t = 0; t < 1.4f; t += Time.deltaTime)
        {
            float f = Mathf.Clamp01(t / 1.1f);
            personaje.transform.position = inicio + Vector3.up * (f * f * 18);
            personaje.transform.localScale = new Vector3(escala.x * Mathf.Lerp(1, 0.08f, f), escala.y * Mathf.Lerp(1, 1.6f, f), escala.z * Mathf.Lerp(1, 0.08f, f));
            grupo.alpha = Mathf.Clamp01((t - 0.45f) / 0.8f);
            yield return null;
        }

        grupo.alpha = 1;
        Completada = true;
        EnCurso = false;
        if (estado != null)
            estado.CompletarVictoria();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        MenuJuego.Instancia?.MostrarVictoria();
        Time.timeScale = 0;
    }

    private void OnDestroy()
    {
        if (Completada)
            Cursor.visible = true;
    }
}
