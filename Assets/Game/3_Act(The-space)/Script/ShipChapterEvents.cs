using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed partial class ShipChapter
{
    IEnumerator Knocks()
    {
        for(int i=0;i<3;i++){effects.PlayOneShot(knock,.85f);yield return new WaitForSeconds(i==1?.44f:.27f);}
    }
    IEnumerator NasaCall()
    {
        busy=true;radio.Stop();radio.loop=false;
        string[] lines={"Flight control. We see your pod. The cell is good, but the dock is dead.",
            "Build a jumper on the workshop bench. Connect it at the airlock.",
            "Equalize the pressure in hydroponics. Then run a load test at Power Control.",
            "See the yellow lever outside the hatch? Manual launch. Leave it alone unless somebody is already inside.",
            "If the bus fails, you can divert it to purge. Both compartments will lose pressure.",
            "Confirm you copy. Hello?"};
        float[] ends={.155f,.307f,.48f,.715f,.925f,1f};
        var clips=CampaignVoice.Sequence("flight",lines.Length);
        var original=radio.outputAudioMixerGroup;
        if(clips==null){radio.clip=nasaVoice;radio.Play();}
        else radio.outputAudioMixerGroup=Resources.Load<CampaignArt>("CampaignArt").phoneBus;
        for(int i=0;i<lines.Length;i++)
        {
            dialog="NASA   /   "+lines[i];
            if(clips!=null){radio.clip=clips[i];radio.Play();}
            while(CampaignPause.Open || (radio.isPlaying && (clips!=null || radio.time<nasaVoice.length*ends[i])))yield return null;
        }
        radio.Stop();radio.outputAudioMixerGroup=original;effects.PlayOneShot(hiss);dialog="UPLINK LOST";yield return new WaitForSeconds(1.7f);
        dialog=null;beat=Beat.Parts;busy=false;
    }
    void Frame(Vector3 cameraPosition,Vector3 subject)
    {
        eyes.transform.SetPositionAndRotation(cameraPosition,Quaternion.LookRotation(subject-cameraPosition));
    }
    IEnumerator FirstRepair()
    {
        busy=true;Vector3 returnTo=player.transform.position;LockPlayer();
        LampState(indicatorPower,true);cabinLight.enabled=true;effects.PlayOneShot(hum);
        strip.gameObject.SetActive(true);
        Vector3 start=strip.position+new Vector3(-.85f,.01f,0);
        stalker.Show(start,1);
        Frame(new Vector3(-113.9f,1.2f,-34.85f),strip.position);
        yield return new WaitForSeconds(.55f);
        stalker.Stage(2);stalker.transform.forward=Vector3.right;
        for(float t=0;t<1;t+=Time.deltaTime){stalker.transform.position=Vector3.Lerp(start,strip.position,t);yield return null;}
        Vector3 away=strip.position+new Vector3(-2,0,-.9f);start=strip.position;
        stalker.transform.forward=(away-start).normalized;
        for(float t=0;t<1;t+=Time.deltaTime*1.4f){stalker.transform.position=Vector3.Lerp(start,away,t);strip.position=stalker.transform.position+stalker.transform.forward*.24f;yield return null;}
        effects.PlayOneShot(knock);strip.gameObject.SetActive(false);stalker.Vanish();
        jam.gameObject.SetActive(true);beat=Beat.Pressure;UnlockPlayer(returnTo);busy=false;
        Say("Hydroponics fire door jammed. The extraction ducts connect Showers and Hydroponics.",7);
    }
    IEnumerator TurnPressureWheel()
    {
        var start=eyes.transform.position;
        var look=eyes.transform.rotation;
        var focus=valve.position;
        var working=focus+valve.forward*.54f+Vector3.up*.086f;
        var facing=Quaternion.LookRotation(focus-working);
        reachLength=0;
        workLight.enabled=true;
        for(float t=0;t<1;t+=Time.deltaTime/.38f)
        {
            float s=Mathf.SmoothStep(0,1,t);
            eyes.transform.SetPositionAndRotation(Vector3.Lerp(start,working,s),Quaternion.Slerp(look,facing,s));
            yield return null;
        }
        eyes.transform.SetPositionAndRotation(working,facing);
        effects.PlayOneShot(hiss);
        // From the front, each stroke carries the left hand upwards. Release and
        // advance by one segment before a wrist can roll past the side of the wheel.
        for(int stroke=0;stroke<6;stroke++)
        {
            wheelGrips[0]=rimSegments[(7-stroke)%8];
            wheelGrips[1]=rimSegments[(11-stroke)%8];
            for(float t=0;t<1;t+=Time.deltaTime/.59f)
            {
                wheelApproach=Mathf.SmoothStep(0,1,Mathf.Min(stroke+t,6-stroke-t)/.26f);
                wheelWeight=Mathf.SmoothStep(0,1,Mathf.Min(t,1-t)/.26f);
                float turn=Mathf.SmoothStep(0,1,(t-.26f)/.48f);
                SetPressure(45*(stroke+turn));
                yield return null;
            }
            SetPressure(45*(stroke+1));
            if(clothSound)effects.PlayOneShot(clothSound,.14f);
        }
        wheelApproach=wheelWeight=0;
        wheelGrips[0]=wheelGrips[1]=null;
        workLight.enabled=false;
    }

    IEnumerator Equalize()
    {
        busy=true;Vector3 returnTo=player.transform.position;LockPlayer();
        yield return TurnPressureWheel();
        LampState(indicatorPressure,true);jam.gameObject.SetActive(false);
        Vector3 a=new Vector3(45,3.0f,72.5f),b=new Vector3(50,3.0f,72.5f);
        stalker.Show(a,3);stalker.transform.rotation=Quaternion.LookRotation(Vector3.right,Vector3.down);
        for(float t=0;t<1;t+=Time.deltaTime/2.25f){stalker.transform.position=Vector3.Lerp(a,b,t);Frame(new Vector3(47.3f,1.5f,75),stalker.transform.position);yield return null;}
        stalker.Vanish();stalker.transform.rotation=Quaternion.identity;
        UnlockPlayer(returnTo);beat=Beat.Test;busy=false;Say("Pressure equalized. Hydroponics fire door released.");
    }
    void ArcAt(Vector3 position)
    {
        var kit=Resources.Load<CampaignArt>("CampaignArt");
        AudioSource.PlayClipAtPoint(kit.relaySound,position,.47f);
        var node=new GameObject("Generator cable rupture");
        node.transform.SetPositionAndRotation(position,Quaternion.LookRotation(Vector3.up,Vector3.forward));
        var sparks=node.AddComponent<ParticleSystem>();
        sparks.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=sparks.main;
        main.loop=false;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.startSize=new ParticleSystem.MinMaxCurve(.014f,.037f);
        main.startLifetime=new ParticleSystem.MinMaxCurve(.16f,.62f);
        main.startSpeed=new ParticleSystem.MinMaxCurve(.7f,3.8f);
        main.startColor=new Color(1,.65f,.2f,.96f);
        main.gravityModifier=1.2f;
        var shape=sparks.shape;
        shape.radius=.046f;
        shape.angle=78;
        var emission=sparks.emission;
        emission.rateOverTime=0;
        var renderer=sparks.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode=ParticleSystemRenderMode.Stretch;
        renderer.velocityScale=.025f;
        renderer.lengthScale=1.65f;
        var glow=new Material(Resources.Load<Shader>("AtmosphereMotes")){mainTexture=kit.airborne};
        renderer.sharedMaterial=glow;
        sparks.Play();
        sparks.Emit(48);
        var mist=new GameObject("Insulation smoke").AddComponent<ParticleSystem>();
        mist.transform.SetParent(node.transform,false);
        mist.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        main=mist.main;
        main.loop=false;
        main.startSpeed=new ParticleSystem.MinMaxCurve(.24f,.62f);
        main.startSize=new ParticleSystem.MinMaxCurve(.35f,.86f);
        main.startLifetime=new ParticleSystem.MinMaxCurve(.8f,2.4f);
        main.startColor=new Color(.58f,.64f,.7f,.28f);
        shape=mist.shape;
        shape.radius=.07f;
        shape.angle=19;
        emission=mist.emission;
        emission.rateOverTime=0;
        var fade=mist.colorOverLifetime;
        fade.enabled=true;
        var color=new Gradient();
        color.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.gray,1)},
            new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.2f),new GradientAlphaKey(0,1)});
        fade.color=color;
        var haze=new Material(glow){mainTexture=kit.condensation};
        mist.GetComponent<ParticleSystemRenderer>().sharedMaterial=haze;
        mist.Play();
        mist.Emit(18);
        Destroy(node,2.6f);Destroy(haze,2.7f);Destroy(glow,2.7f);
    }

    IEnumerator Failure()
    {
        busy=true;beat=Beat.Failure;Vector3 returnTo=player.transform.position;LockPlayer();
        var gen=rotor.parent;
        Frame(gen.position+new Vector3(-2,1.58f,2.7f),gen.position+Vector3.up);effects.PlayOneShot(hum);
        yield return Knocks();
        stalker.Show(gen.position+new Vector3(-1.5f,0,-.85f),4);
        stalker.transform.forward=Vector3.forward;
        stalker.Adult.Play("roar",false);
        yield return new WaitForSeconds(.7f);
        stalker.Strike(true);
        Vector3 c=cable.localPosition;
        for(float t=0;t<1;t+=Time.deltaTime/.8f)
        {
            cable.localPosition=c+Vector3.left*t*.65f;
            rotor.localPosition = new Vector3(.012f*Mathf.Sin(Time.time*72),.45f,0);
            stalker.transform.position+=Vector3.forward*Time.deltaTime*.8f;yield return null;
        }
        var broken=cable.GetComponentInChildren<Renderer>();
        ArcAt(broken ? broken.bounds.center : gen.position+Vector3.up);
        cable.gameObject.SetActive(false);effects.PlayOneShot(hiss);
        var lamps=new List<Light>(poweredLights.GetComponentsInChildren<Light>(true));
        lamps.AddRange(legacyLights.GetComponentsInChildren<Light>(true));
        lamps.Sort((a,b)=>(a.transform.position-gen.position).sqrMagnitude.CompareTo((b.transform.position-gen.position).sqrMagnitude));
        for(int i=0;i<lamps.Count;i++)
        {
            var l=lamps[i];
            if(l.name!="Window daylight")l.enabled=false;
            if(i%28==0){effects.PlayOneShot(knock,.28f);yield return new WaitForSeconds(.13f);}
        }
        DarkenShip();
        // A loose hatch bangs; show the creature investigating the noise before the hunt starts.
        Vector3 from=stalker.transform.position,to=gen.position+new Vector3(-4,0,1.5f);
        AudioSource.PlayClipAtPoint(knock,to,.9f);
        stalker.transform.forward=(to-from).normalized;
        for(float t=0;t<1;t+=Time.deltaTime/1.1f){stalker.transform.position=Vector3.Lerp(from,to,t);yield return null;}
        while(!stalker.GridReady)yield return null;
        SaveBlackout(returnTo);UnlockPlayer(returnTo);
        stalker.Hunt(to);beat=Beat.Recover;busy=false;
        Say("Checkpoint saved. Main bus lost. Recover the jumper from the airlock. Move quietly. E to hide in lockers or drums.",8);
    }
    void DarkenShip()
    {
        poweredLights.gameObject.SetActive(false);
        var optics=FindFirstObjectByType<CampaignScene>();
        if(optics)optics.PowerLost();
        if(dustFinish)dustFinish.SetFloat("_AmbientLoss",.88f);
        // Interior indicator lenses lose power. Vent beacons have a separate circuit.
        var block=new MaterialPropertyBlock();
        int emission=Shader.PropertyToID("_EmissionColor");
        foreach(var r in transform.GetComponentsInChildren<MeshRenderer>(true))
        {
            if(r.transform.IsChildOf(ventNetwork))continue;
            var materials=r.sharedMaterials;
            for(int i=0;i<materials.Length;i++)
            {
                var mat=materials[i];
                if(!mat)continue;
                bool screen=mat.shader.name=="Ship/Damaged CRT";
                if(!screen&&!mat.IsKeywordEnabled("_EMISSION"))continue;
                r.GetPropertyBlock(block,i);
                if(screen)block.SetFloat("_Power",0f);
                block.SetColor(emission,Color.black);
                r.SetPropertyBlock(block,i);
            }
        }
        cabinLight.enabled=false;LampState(indicatorPower,false);
    }
    IEnumerator OpenPod()
    {
        busy=true;effects.PlayOneShot(hum);LampState(indicatorPower,true);LampState(indicatorReady,true);cabinLight.enabled=true;
        Vector3 closed=hatch.localPosition;
        for(float t=0;t<1;t+=Time.deltaTime/1.8f){hatch.localPosition=closed+Vector3.right*(2.55f*t);yield return null;}
        hatch.localPosition=closed+Vector3.right*2.55f;
        stalker.Show(capsule.position+new Vector3(.42f,0,-1.15f),5);stalker.transform.forward=Vector3.forward;
        yield return Knocks();beat=Beat.Board;busy=false;
        Say("CABIN OCCUPIED. Normal launch is armed. The outside lever can seal and purge both compartments.",8);
    }
    IEnumerator Ending(bool sacrifice)
    {
        busy=true;beat=Beat.Ending;LockPlayer();torch.enabled=false;
        if(sacrifice)
        {
            Frame(new Vector3(-114.1f,1.6f,-35.6f),stalker.transform.position+Vector3.up*.8f);
            lever.Rotate(Vector3.right,65,Space.Self);hatch.localPosition=new Vector3(0,0,1.79f);
            CampaignVoice.Alert("purge");dialog="MANUAL PURGE  /  CABIN AND AIRLOCK";effects.PlayOneShot(hiss);
            var upright=stalker.transform.rotation;
            for(float t=0;t<1;t+=Time.deltaTime/2.6f){stalker.transform.rotation=Quaternion.Slerp(upright,Quaternion.Euler(0,0,86),t);yield return null;}
            stalker.Vanish();cabinLight.enabled=false;CampaignVoice.Alert("lost");dialog="Two life signs lost.  ·  Capsule still docked.";
        }
        else
        {
            Frame(capsule.position+new Vector3(0,1.45f,.57f),capsule.position+new Vector3(.15f,1,-1.5f));
            hatch.localPosition=new Vector3(0,0,1.79f);effects.PlayOneShot(knock);
            CampaignVoice.Alert("launch");dialog="NORMAL LAUNCH  /  HARNESS LOCKED";yield return new WaitForSeconds(1.3f);
            dialog=null;
            yield return AttackView(true);
            CampaignVoice.Alert("automatic");dialog="Crew signal lost.  ·  Automatic launch continues.";
        }
        yield return new WaitForSeconds(3.55f);
        GoodEndingRocket.DockedAfterPurge=sacrifice;
        yield return SceneManager.LoadSceneAsync(sacrifice?"Good_Ending":"BadEnding");
    }
}
