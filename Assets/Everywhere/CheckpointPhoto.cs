using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Request a frame from the game camera without desktop, cursor or overlay canvases.
[DefaultExecutionOrder(900)]
public sealed class CheckpointPhoto : MonoBehaviour
{
    int pending=-1;
    float due;
    bool complete;
    Movement actor;
    Car car;
    Camera diving;

    void Start(){
        actor=FindFirstObjectByType<Movement>();
        car=FindFirstObjectByType<Car>();
        var nav=FindFirstObjectByType<DiveNavigation>();
        if(nav)diving=nav.GetComponent<Camera>();
        if(CampaignSave.Continuing && !string.IsNullOrEmpty(CampaignSave.Data.photo)){
            pending=CampaignSave.Revision;
            complete=true;
        }
    }

    void LateUpdate(){
        if(Time.timeScale<=0 || CampaignSave.Failed || ScenePassage.Busy ||
           CampaignSave.Data.scene!=gameObject.scene.name)return;
        if(pending!=CampaignSave.Revision){
            pending=CampaignSave.Revision;
            due=Time.time+.45f;
            complete=false;
        }
        if(complete || Time.time<due)return;
        var lens=actor?actor.View:diving;
        if(car && car.HasDriver && car.DriverView)lens=car.DriverView.GetComponent<Camera>();
        if(!lens || !lens.isActiveAndEnabled)lens=Camera.main;
        if(!lens || !lens.isActiveAndEnabled || lens.targetTexture)return;
        complete=true;
        const int width=448,height=252;
        var previous=RenderTexture.active;
        var output=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
        Texture2D photo=null;
        try{
            var request=new UniversalRenderPipeline.SingleCameraRequest{destination=output};
            if(!UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(lens,request))return;
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(lens,request);
            RenderTexture.active=output;
            photo=new Texture2D(width,height,TextureFormat.RGB24,false);
            photo.ReadPixels(new Rect(0,0,width,height),0,0,false);
            // Lift only the preview shadows in dark rooms. Do not change gameplay exposure.
            var pixels=photo.GetRawTextureData<byte>();
            long sum=0;
            for(int i=0;i<pixels.Length;i+=15)sum+=pixels[i+1];
            float dark=Mathf.InverseLerp(76,12,sum*15f/pixels.Length);
            if(dark>0){
                var curve=new byte[256];
                for(int i=0;i<256;i++)
                    curve[i]=(byte)Mathf.RoundToInt(255*Mathf.Pow(i/255f,1-dark*.37f));
                for(int i=0;i<pixels.Length;i++)pixels[i]=curve[pixels[i]];
            }
            CampaignSave.AttachPhoto(pending,photo.EncodeToJPG(83));
        }catch(Exception ex){
            Debug.LogWarning("Preview unavailable: "+ex.Message);
        }finally{
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(output);
            if(photo)Destroy(photo);
        }
    }
}
