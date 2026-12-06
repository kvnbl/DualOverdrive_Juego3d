using UnityEngine;

public sealed class AnilloEfecto : MonoBehaviour
{
    [SerializeField] float duracion = .28f;
    [SerializeField] float expansion = 1.8f;
    [SerializeField] Color color = new Color(.3f,.85f,1,.7f);
    Vector3 inicial; float inicio; Renderer visual; MaterialPropertyBlock bloque;
    void Awake() { inicial=transform.localScale; inicio=Time.time; visual=GetComponent<Renderer>(); bloque=new MaterialPropertyBlock(); Destroy(gameObject,duracion); }
    void Update()
    {
        float t=Mathf.Clamp01((Time.time-inicio)/duracion);
        transform.localScale=inicial*Mathf.Lerp(1,expansion,t);
        var c=color; c.a*=1-t; bloque.SetColor("_BaseColor",c); visual.SetPropertyBlock(bloque);
    }
}
