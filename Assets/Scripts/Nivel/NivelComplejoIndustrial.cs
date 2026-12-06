using UnityEngine;

public class NivelComplejoIndustrial : MonoBehaviour
{
    [SerializeField] private SpawnerSala[] salas;
    [SerializeField] private EnlaceIndustrialDron[] enlaces;
    [SerializeField] private Transform[] salidasSalto,llegadasSalto,puntosRuta;
    [SerializeField] private Renderer[] cubiertas;
    [SerializeField] private PuenteFabrica puente;
    [SerializeField] private PuertaIndustrial puertaMantenimiento;
    public SpawnerSala[] Salas=>salas;
    public EnlaceIndustrialDron[] Enlaces=>enlaces;
    public Transform[] SalidasSalto=>salidasSalto;
    public Transform[] LlegadasSalto=>llegadasSalto;
    public Transform[] PuntosRuta=>puntosRuta;
    public Renderer[] Cubiertas=>cubiertas;
    public PuenteFabrica Puente=>puente;
    public PuertaIndustrial PuertaMantenimiento=>puertaMantenimiento;
    private JefeSpiderTank jefe;
    private float siguiente;
    private void OnGUI()
    {
        if(InterfazTactica.Activa!=null)return;
        if(jefe==null && Time.unscaledTime>=siguiente){siguiente=Time.unscaledTime+1;jefe=FindFirstObjectByType<JefeSpiderTank>();}
        if(jefe==null||!jefe.Activo||jefe.Derrotado)return;
        var r=new Rect((Screen.width-420)/2,Screen.height-72,420,16);GUI.Box(r,GUIContent.none);
        var previo=GUI.color;GUI.color=new Color(1,.3f,.06f);GUI.DrawTexture(new Rect(r.x+2,r.y+2,(r.width-4)*jefe.PorcentajeVida,r.height-4),Texture2D.whiteTexture);GUI.color=previo;
    }
}
