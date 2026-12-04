using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class ImpactoBala : MonoBehaviour
{
    public void Configurar(Color tono, float brillo = 1f)
    {
        Color color = Color.Lerp(tono, Color.white, 0.25f) * Mathf.Clamp(brillo, 0.1f, 2f);
        color.a = 1;
        foreach (var sistema in GetComponentsInChildren<ParticleSystem>())
        {
            var principal = sistema.main;
            principal.startColor = color;
        }
        var raiz = GetComponent<ParticleSystem>();
        var configuracion = raiz.main;
        var alTerminar = configuracion.stopAction;
        configuracion.stopAction = ParticleSystemStopAction.None;
        raiz.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        raiz.Play(true);
        configuracion.stopAction = alTerminar;
    }
}
