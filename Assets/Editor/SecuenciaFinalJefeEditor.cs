#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

[CustomEditor(typeof(SecuenciaFinalJefe))]
public sealed class SecuenciaFinalJefeEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Vista previa de posiciones",EditorStyles.boldLabel);
        bool mostrar=EditorGUILayout.Toggle("Mostrar modelos en Scene",VistaFinal.Mostrar);
        if(mostrar!=VistaFinal.Mostrar){VistaFinal.Mostrar=mostrar;SceneView.RepaintAll();}
        EditorGUILayout.HelpBox("Los modelos de colores muestran las posiciones de la cinematica. Selecciona un punto y usa W para mover o E para rotar. La linea amarilla muestra el vuelo del nucleo.",MessageType.Info);
        serializedObject.Update();
        using(new EditorGUILayout.HorizontalScope())
        {
            Boton("Robot","posicionRobot",5);Boton("Dron","posicionDron",5);Boton("Jefe","destinoJefe",25);Boton("Nucleo","destinoNucleo",5);
        }
        if(GUILayout.Button("Ver recorrido del nucleo"))
        {
            var a=serializedObject.FindProperty("origenNucleo").objectReferenceValue as Transform;
            var b=serializedObject.FindProperty("destinoNucleo").objectReferenceValue as Transform;
            if(a!=null&&b!=null&&SceneView.lastActiveSceneView!=null){var limites=new Bounds(a.position,Vector3.one*6);limites.Encapsulate(b.position);limites.Encapsulate((a.position+b.position)*.5f+Vector3.up*serializedObject.FindProperty("alturaVueloNucleo").floatValue);SceneView.lastActiveSceneView.Frame(limites,false);}
        }
        if(GUILayout.Button("Actualizar modelos de referencia")){VistaFinal.Limpiar();SceneView.RepaintAll();}
        EditorGUILayout.Space();VistaEfectosFinal.Inspector((SecuenciaFinalJefe)target);
        EditorGUILayout.Space();DrawDefaultInspector();
    }
    void Boton(string nombre,string campo,float tamano)
    {
        if(!GUILayout.Button(nombre))return;var t=serializedObject.FindProperty(campo).objectReferenceValue as Transform;
        if(t==null)return;Selection.activeGameObject=t.gameObject;if(SceneView.lastActiveSceneView!=null)SceneView.lastActiveSceneView.Frame(new Bounds(t.position+Vector3.up,tamano*Vector3.one),false);
    }
}

[InitializeOnLoad]
public static class VistaFinal
{
    sealed class Parte{public Mesh mesh;public Matrix4x4 local;public bool propia;}
    readonly static Dictionary<GameObject,List<Parte>> modelos=new Dictionary<GameObject,List<Parte>>();
    static Material material;static MaterialPropertyBlock propiedades;
    public static bool Mostrar{get=>EditorPrefs.GetBool("Juego.VistaFinal",true);set=>EditorPrefs.SetBool("Juego.VistaFinal",value);}
    public static int MallasDibujadas{get;private set;}
    static VistaFinal()
    {
        SceneView.duringSceneGui+=Dibujar;
        AssemblyReloadEvents.beforeAssemblyReload+=Limpiar;
        EditorApplication.hierarchyChanged+=Limpiar;
        EditorApplication.playModeStateChanged+=e=>Limpiar();
    }
    public static void Limpiar()
    {
        foreach(var lista in modelos.Values)foreach(var p in lista)if(p.propia&&p.mesh!=null)Object.DestroyImmediate(p.mesh);modelos.Clear();
        if(material!=null)Object.DestroyImmediate(material);material=null;
    }
    static List<Parte> Obtener(GameObject origen)
    {
        if(modelos.TryGetValue(origen,out var lista))return lista;
        lista=new List<Parte>();var inversa=origen.transform.worldToLocalMatrix;
        foreach(var r in origen.GetComponentsInChildren<Renderer>(true))
        {
            if(!r.enabled||r.name=="Resplandor"||r is ParticleSystemRenderer||r is TrailRenderer||r is LineRenderer)continue;
            bool activo=true;for(var t=r.transform;t!=null;t=t.parent){if(!t.gameObject.activeSelf){activo=false;break;}if(t==origen.transform)break;}if(!activo)continue;
            Mesh mesh=null;bool propia=false;
            if(r is SkinnedMeshRenderer s&&s.sharedMesh!=null){mesh=new Mesh{name="Vista previa",hideFlags=HideFlags.HideAndDontSave};s.BakeMesh(mesh);propia=true;}
            else if(r is MeshRenderer&&r.TryGetComponent<MeshFilter>(out var f))mesh=f.sharedMesh;
            if(mesh!=null)lista.Add(new Parte{mesh=mesh,propia=propia,local=inversa*r.transform.localToWorldMatrix});
        }
        modelos[origen]=lista;return lista;
    }
    static void PrepararMaterial()
    {
        if(material!=null)return;material=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name="Vista previa",hideFlags=HideFlags.HideAndDontSave};
        material.SetFloat("_Surface",1);material.SetFloat("_Blend",0);material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);material.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);material.SetFloat("_ZWrite",0);material.SetFloat("_Cull",2);material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");material.SetOverrideTag("RenderType","Transparent");material.renderQueue=3000;propiedades=new MaterialPropertyBlock();
    }
    static void Modelo(GameObject origen,Transform destino,Color color,SceneView vista)
    {
        if(origen==null||destino==null)return;PrepararMaterial();propiedades.SetColor("_BaseColor",color);
        var matriz=Matrix4x4.TRS(destino.position,destino.rotation,origen.transform.lossyScale);
        foreach(var p in Obtener(origen))if(p.mesh!=null)for(int s=0;s<p.mesh.subMeshCount;s++){Graphics.DrawMesh(p.mesh,matriz*p.local,material,2,vista.camera,s,propiedades,ShadowCastingMode.Off,false,null,LightProbeUsage.Off);MallasDibujadas++;}
    }
    static void Punto(Transform punto,Color color,string nombre)
    {
        if(punto==null)return;Handles.color=color;Handles.Label(punto.position+Vector3.up*.8f,nombre);
        float radio=HandleUtility.GetHandleSize(punto.position)*.08f;
        if(Handles.Button(punto.position,Quaternion.identity,radio,radio,Handles.SphereHandleCap))Selection.activeGameObject=punto.gameObject;
        if(Event.current.type==EventType.Repaint)Handles.ArrowHandleCap(0,punto.position+Vector3.up*.15f,punto.rotation,HandleUtility.GetHandleSize(punto.position)*.5f,EventType.Repaint);
    }
    public static void Dibujar(SceneView vista)
    {
        MallasDibujadas=0;if(!Mostrar||EditorApplication.isPlayingOrWillChangePlaymode||Selection.activeTransform==null)return;
        var sec=Selection.activeTransform.GetComponentInParent<SecuenciaFinalJefe>();if(sec==null)return;
        var so=new SerializedObject(sec);Transform T(string n)=>so.FindProperty(n).objectReferenceValue as Transform;
        var control=so.FindProperty("control").objectReferenceValue as ControlPersonajes;var robot=T("posicionRobot");var dron=T("posicionDron");var jefe=T("destinoJefe");var nucleo=T("destinoNucleo");var salida=T("origenNucleo");
        var referencia=T("referenciaJefe");var punto=referencia!=null?referencia.GetComponent<PuntoSpawnEnemigo>():null;
        var prefab=so.FindProperty("prefabNucleo").objectReferenceValue as GameObject;
        bool repintando=Event.current==null||Event.current.type==EventType.Repaint;
        if(repintando)
        {
            Modelo(control!=null&&control.Robot!=null?control.Robot.gameObject:null,robot,new Color(1,.6f,.12f,.4f),vista);
            Modelo(control!=null&&control.Dron!=null?control.Dron.gameObject:null,dron,new Color(.1f,.8f,1,.45f),vista);
            Modelo(punto!=null&&punto.EnemigoEnEscena!=null?punto.EnemigoEnEscena.gameObject:null,jefe,new Color(1,.2f,.15f,.4f),vista);
            Modelo(prefab,nucleo,new Color(1,.85f,.05f,.65f),vista);
        }
        if(Event.current==null)return;
        Punto(robot,new Color(1,.6f,.12f),"Robot");Punto(dron,Color.cyan,"Dron");Punto(jefe,new Color(1,.3f,.2f),"Jefe: aterrizaje");Punto(nucleo,Color.yellow,"Nucleo: llegada");Punto(salida,Color.yellow,"Nucleo: salida");
        if(salida!=null&&nucleo!=null)
        {
            Handles.color=Color.yellow;float altura=so.FindProperty("alturaVueloNucleo").floatValue;
            Vector3 anterior=salida.position;for(int i=1;i<=40;i++){var p=NucleoVictoria.PosicionRecorrido(salida.position,nucleo.position,altura,i/40f);Handles.DrawLine(anterior,p,2);anterior=p;}
        }
    }
}
#endif
