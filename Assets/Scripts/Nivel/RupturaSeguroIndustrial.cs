using UnityEngine;

public class RupturaSeguroIndustrial : MonoBehaviour
{
    [SerializeField] private Transform[] mitades;
    private Vector3[] origen;
    private Quaternion[] rotaciones;
    private bool roto;
    private float progreso;
    public void Romper()
    {
        if(roto)return;
        roto=true;origen=new Vector3[mitades.Length];rotaciones=new Quaternion[mitades.Length];
        for(int i=0;i<mitades.Length;i++){origen[i]=mitades[i].localPosition;rotaciones[i]=mitades[i].localRotation;}
        foreach(var c in GetComponentsInChildren<Collider>())c.enabled=false;
    }
    private void Update()
    {
        if(!roto||progreso>=1)return;
        progreso=Mathf.MoveTowards(progreso,1,Time.deltaTime*2.5f);
        for(int i=0;i<mitades.Length;i++)
        {
            float lado=i%2==0?-1:1;
            mitades[i].localPosition=origen[i]+new Vector3(lado*.65f,-.5f,0)*progreso;
            mitades[i].localRotation=rotaciones[i]*Quaternion.Euler(0,0,lado*40*progreso);
        }
    }
}
