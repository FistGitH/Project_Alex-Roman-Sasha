using UnityEngine;
using UnityEngine.UI;

public sealed partial class CampaignScene
{
    Material innerGlass;
    RawImage visor;
    SubmarineController helm;
    float breath;
    void InstallGlass(string stage){
        if(stage!="SeaDiving_Scene" && stage!="RideToWork" && stage!="SpaceShipHorrorStart_Scene")return;
        if(stage=="SeaDiving_Scene")helm=FindFirstObjectByType<SubmarineController>();
        var art=Resources.Load<CampaignArt>("CampaignArt");
        var shader=Resources.Load<Shader>("CabinResidue");
        if(!shader || !shader.isSupported || !art.fingerprints)return;
        var layer=new GameObject("Cabin glass",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
        layer.transform.SetParent(transform,false);
        layer.renderMode=RenderMode.ScreenSpaceOverlay;
        layer.sortingOrder=-90;
        visor=new GameObject("Inner surface",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
        visor.transform.SetParent(layer.transform,false);
        visor.raycastTarget=false;
        visor.rectTransform.anchorMin=Vector2.zero;
        visor.rectTransform.anchorMax=Vector2.one;
        visor.rectTransform.sizeDelta=Vector2.zero;
        innerGlass=new Material(shader);
        innerGlass.SetTexture("_Mist",art.condensation);
        visor.texture=art.fingerprints;
        visor.material=innerGlass;
        visor.enabled=false;
    }

    void GlassResponse(){
        if(!visor)return;
        bool eva=deck && deck.WearingHelmet;
        visor.enabled=eva || (helm && helm.InsideCabin) || (vehicle && vehicle.HasDriver && vehicle.Cockpit);
        if(!visor.enabled)return;
        float load=helm?Mathf.Clamp01((5-helm.HitsRemaining)*.2f):eva?.65f:rain*.25f;
        breath+=Time.deltaTime*(1.46f+load*1.6f);
        float mist=.025f+Mathf.Pow(Mathf.Max(0,Mathf.Sin(breath)),2)*(.05f+.16f*load);
        innerGlass.SetVector("_Response",new Vector4(.15f+.49f*Mathf.Clamp01(previousGlare),mist,load,eva?1:0));
    }
}
