using UnityEngine;

public class NivelVolcanico : MonoBehaviour
{
    [SerializeField] private LavaAscendente ascenso;
    [SerializeField] private PlataformaQueCae[] pilares;
    [SerializeField] private ChorroLava[] chorros;
    [SerializeField] private Transform[] salidasCruce,llegadasCruce,salidasAscenso,llegadasAscenso;
    public LavaAscendente Ascenso=>ascenso;
    public PlataformaQueCae[] Pilares=>pilares;
    public ChorroLava[] Chorros=>chorros;
    public Transform[] SalidasCruce=>salidasCruce;
    public Transform[] LlegadasCruce=>llegadasCruce;
    public Transform[] SalidasAscenso=>salidasAscenso;
    public Transform[] LlegadasAscenso=>llegadasAscenso;
}
