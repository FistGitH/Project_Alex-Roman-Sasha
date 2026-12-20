using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;

[DefaultExecutionOrder(980)]
public sealed class FocusLine:MonoBehaviour
{
    static FocusLine active;
    Transform target;
    Camera eye;
    RawImage overlay;
    RenderTexture mask;
    Material ink, silhouette;
    CommandBuffer buffer;
    int frame,rank;
    readonly List<MeshRenderer> parts=new();

    public static void Offer(Transform root,int priority=1){
        if(!active || !root || (active.frame==Time.frameCount && priority<active.rank))return;
        active.target=root;active.rank=priority;active.frame=Time.frameCount;
    }
    void Awake(){active=this;eye=GetComponent<Camera>();}
    void OnDisable(){if(overlay)overlay.enabled=false;}
    void OnDestroy(){
        if(active==this)active=null;
        if(mask){mask.Release();Destroy(mask);}
        if(ink)Destroy(ink);
        if(silhouette)Destroy(silhouette);
        buffer?.Release();
    }
    void Prepare(){
        if(!overlay){
            var layer=new GameObject("Interaction silhouette",typeof(Canvas)).GetComponent<Canvas>();
            layer.transform.SetParent(transform,false);
            layer.renderMode=RenderMode.ScreenSpaceOverlay;
            layer.sortingOrder=-40;
            overlay=new GameObject("Gold edge",typeof(RawImage)).GetComponent<RawImage>();
            overlay.transform.SetParent(layer.transform,false);
            overlay.enabled=false;
            overlay.raycastTarget=false;
            var rect=overlay.rectTransform;
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.sizeDelta=Vector2.zero;
            ink=new Material(Resources.Load<Shader>("FocusLine"));
            silhouette=new Material(Resources.Load<Shader>("FocusMask"));
            overlay.material=ink;
            buffer=new CommandBuffer{name="Interaction mask"};
        }
        int width=Mathf.Min(Screen.width,1920),height=Mathf.RoundToInt(width*Screen.height/(float)Screen.width);
        if(mask && mask.IsCreated() && mask.width==width && mask.height==height)return;
        if(mask){mask.Release();Destroy(mask);}
        var format=SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.R8)
            ? RenderTextureFormat.R8 : RenderTextureFormat.ARGB32;
        mask=new RenderTexture(width,height,0,format,RenderTextureReadWrite.Linear){wrapMode=TextureWrapMode.Clamp};
        mask.Create();overlay.texture=mask;
    }
    void LateUpdate(){
        if(overlay)overlay.enabled=false;
        if(!eye || !eye.isActiveAndEnabled || frame!=Time.frameCount || !target ||
           !target.gameObject.activeInHierarchy || CampaignPause.Open || ScenePassage.Busy)return;
        target.GetComponentsInChildren(false,parts);
        if(parts.Count==0)return;
        if(Screen.width<2 || Screen.height<2)return;
        Prepare();
        if(!mask.IsCreated() || !ink.shader.isSupported || !silhouette.shader.isSupported)return;
        buffer.Clear();buffer.SetRenderTarget(mask);buffer.ClearRenderTarget(false,true,Color.black);
        silhouette.SetMatrix("_FocusVP",GL.GetGPUProjectionMatrix(eye.projectionMatrix,true)*eye.worldToCameraMatrix);
        bool draw=false;
        foreach(var r in parts){
            if(!r.enabled || r.bounds.size.sqrMagnitude>16 || !r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh)continue;
            Vector3 ray=r.bounds.center-transform.position;
            if(ray.sqrMagnitude>19 || Vector3.Dot(ray,transform.forward)<=0)continue;
            var point=eye.WorldToViewportPoint(r.bounds.center);
            if(point.x<-.15f || point.x>1.15f || point.y<-.15f || point.y>1.15f)continue;
            if(Physics.Raycast(transform.position,ray,out var hit,ray.magnitude-.025f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
               && !hit.transform.IsChildOf(target) && !target.IsChildOf(hit.transform) && !hit.transform.GetComponentInParent<Movement>())continue;
            for(int i=0;i<f.sharedMesh.subMeshCount;i++)buffer.DrawRenderer(r,silhouette,i,0);
            draw=true;
        }
        if(!draw)return;
        Graphics.ExecuteCommandBuffer(buffer);overlay.enabled=true;
    }
}
