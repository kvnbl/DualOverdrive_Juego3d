using UnityEngine;
public sealed class VisualAsistencia : MonoBehaviour
{
    [SerializeField] Transform resplandor,nucleo;
    Vector3 escala;
    void Awake(){if(nucleo!=null)escala=nucleo.localScale;}
    void LateUpdate()
    {
        if(resplandor!=null&&Camera.main!=null)resplandor.rotation=Camera.main.transform.rotation;
        if(nucleo!=null)nucleo.localScale=escala*(1+Mathf.Sin(Time.time*12)*.06f);
    }
}
