using System.Linq;
using UnityEngine;
using UnityEngine.Events;

public class EnlaceIndustrialDron : MonoBehaviour
{
    [SerializeField] private MecanismoDron[] seguros;
    [SerializeField] private UnityEvent alLiberar = new UnityEvent();
    public MecanismoDron[] Seguros => seguros;
    public bool Liberado { get; private set; }
    private float siguiente;
    private void Update()
    {
        if(Liberado || Time.time<siguiente)return;
        siguiente=Time.time+.1f;
        if(seguros==null || seguros.Length==0 || !seguros.All(s=>s!=null&&s.Activado))return;
        Liberado=true;alLiberar.Invoke();
    }
}
