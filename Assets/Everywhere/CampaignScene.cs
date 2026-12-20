using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed partial class CampaignScene : MonoBehaviour
{
    VolumeProfile profile;
    ColorAdjustments tone;
    float exposure;

    public static void SetBrightness(float value)
    {
        var scene = FindFirstObjectByType<CampaignScene>();
        if (scene && scene.tone) scene.tone.postExposure.Override(scene.exposure + value);
    }
    Material dustMaterial;
    Bloom highlights;
    FilmGrain grain;
    float bloomStrength,grainStrength;
    internal void PictureProfile(Bloom glow,FilmGrain film)
    {
        highlights=glow;
        grain=film;
        bloomStrength=glow.intensity.value;
        grainStrength=film.intensity.value;
        ApplyPicture();
    }
    internal void ApplyPicture()
    {
        bool high=CampaignPause.PictureQuality>=2;
        if(highlights){
            highlights.intensity.Override(PlayerPrefs.GetInt("Abyss.Bloom",1)==1?bloomStrength:0);
            highlights.highQualityFiltering.Override(high);
        }
        if(grain)grain.intensity.Override(PlayerPrefs.GetInt("Abyss.Grain",1)==1?grainStrength:0);
        if(surroundings)surroundings.enabled=high && !deckDark;
    }


    public static bool Playable(string scene) => scene == "Office_Scene" || scene == "TheLand_Scene" || scene == "RideToWork" ||
        scene == "Pier_Scene" || scene == "SeaDiving_Scene" || scene == "UnderWaterBase_Scene" ||
        scene == "SpaceShipHorrorStart_Scene";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Loaded;
        SceneManager.sceneLoaded += Loaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void InitialScene()
    {
        if (!FindFirstObjectByType<CampaignScene>())
            Loaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void Loaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        string name = scene.name;
        if (!Playable(name) && name != "Lobby_Scene" && name != "OpeningCutScene" &&
            name != "RocketLaunching_Scene" && name != "Good_Ending" && name != "BadEnding") return;
        new GameObject("Campaign presentation").AddComponent<CampaignScene>().Prepare(scene);
    }

    public static void UpdateCameras(Scene scene, int preset)
    {
        foreach (var camera in FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (camera.gameObject.scene != scene || camera.targetTexture || camera.cameraType != CameraType.Game) continue;
            var settings = camera.GetUniversalAdditionalCameraData();
            settings.renderPostProcessing = true;
            bool temporal=preset==3 && settings.renderType==CameraRenderType.Base &&
                (settings.cameraStack==null || settings.cameraStack.Count==0);
            settings.antialiasing=temporal?AntialiasingMode.TemporalAntiAliasing:
                preset==0?AntialiasingMode.FastApproximateAntialiasing:AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            if(temporal){
                settings.taaSettings.quality=TemporalAAQuality.High;
                settings.taaSettings.baseBlendFactor=.18f;
                settings.taaSettings.mipBias=-.22f;
                settings.taaSettings.contrastAdaptiveSharpening=.26f;
            }
            settings.antialiasingQuality = preset == 1 ? AntialiasingQuality.Medium : AntialiasingQuality.High;
            camera.allowHDR = true;
            camera.allowDynamicResolution = false;
            settings.renderShadows = preset > 0;
            settings.dithering = preset >= 2;
        }

    }

    void Prepare(Scene scene)
    {
        string stage = scene.name;
        CampaignSave.Enter(stage);
        gameObject.AddComponent<CampaignText>();
        if(stage!="Lobby_Scene" && stage!="Good_Ending" && stage!="BadEnding")
            gameObject.AddComponent<CampaignPause>();
        else AudioListener.volume=PlayerPrefs.GetFloat("Volume",1);
        bool ship = stage == "SpaceShipHorrorStart_Scene";
        bool lobby = stage == "Lobby_Scene";
        bool dive = stage == "SeaDiving_Scene";
        bool station = stage == "UnderWaterBase_Scene";
        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (canvas.gameObject.scene == scene) HorrorUI.Prepare(canvas, lobby);

        UpdateCameras(scene, CampaignPause.PictureQuality);
        if (!ship) Grade(stage);
        if(Playable(stage) || stage=="OpeningCutScene" || stage=="RocketLaunching_Scene")
            StartCoroutine(PrepareOptics(stage));
        if (lobby || station || stage == "RideToWork" || stage == "Pier_Scene")
        {
            var art = Resources.Load<CampaignArt>("CampaignArt");
            if (lobby || station) Loop(art.ventilation, lobby ? .055f : .115f);
            else outside=Loop(art.wind, .085f);
            if (stage == "Pier_Scene")
            {
                gameObject.AddComponent<HarbourTraffic>();
                var water = Loop(art.surf, .27f);
                water.transform.position = new Vector3(-112,0,33);
                water.spatialBlend = 1;
                water.rolloffMode = AudioRolloffMode.Linear;
                water.minDistance = 11;
                water.maxDistance = 85;
            }
        }
        if(station || ship || stage=="OpeningCutScene"){
            var room=gameObject.AddComponent<AudioReverbZone>();
            room.minDistance=260;room.maxDistance=280;
            room.reverbPreset=ship?AudioReverbPreset.Hallway:AudioReverbPreset.StoneCorridor;
        }
        if(Playable(stage) || stage=="OpeningCutScene" || stage=="RocketLaunching_Scene")EnvironmentFor(stage);
        if (!Playable(stage)) return;
        gameObject.AddComponent<CheckpointPhoto>();
        #if !ABYSS_DEMO
        PlayerPrefs.SetString(CampaignSave.Key("CampaignScene"), stage);
#endif
        PlayerPrefs.Save();
        if (dive)
        {
            var pilot = FindFirstObjectByType<SubmarineController>();
            var cockpit = FindFirstObjectByType<DiveNavigation>();
            var sub = pilot.GetComponent<Rigidbody>();
            var lens = cockpit.GetComponent<Camera>();
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = new Color(.09f,.23f,.31f);
            lens.farClipPlane = 185;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = lens.backgroundColor;
            RenderSettings.fogDensity = .014f;
            // Enter above the first rock shelf, with clearance for the hull.
            sub.position = new Vector3(0, 66, -9);
            MapBoundary.Install(sub);
            Cursor.lockState = CursorLockMode.Confined;
            Cursor.visible = false;
            var hands = cockpit.gameObject.AddComponent<FieldHands>();
            hands.Setup(sub, null, null);
            pilot.SetHelm(hands);
            Particles(cockpit.transform, true);
            Wake(sub);
            Spray(sub.transform,Vector3.back*2.35f,true);
            return;
        }

        var player = FindFirstObjectByType<Movement>();
        if (!player) return;
        var body = player.GetComponent<Rigidbody>();
        if (stage == "Pier_Scene") body.position = new Vector3(body.position.x, -.59f, body.position.z);
        MapBoundary.Install(body);
        gameObject.AddComponent<FieldStation>();
        if(stage=="Office_Scene" || station || ship)gameObject.AddComponent<SignalRelay>();
        avatar=gameObject.AddComponent<FieldBody>();
        avatar.Bind(player);
        gameObject.AddComponent<CampaignInteriors>();
        if (stage == "TheLand_Scene") gameObject.AddComponent<MorningRoutine>();
        if (stage == "Office_Scene") gameObject.AddComponent<OfficeVisit>();
        if (stage == "TheLand_Scene" || stage == "RideToWork" || stage == "Office_Scene" || stage == "Pier_Scene") gameObject.AddComponent<StreetLife>();
        if(player.View)player.View.gameObject.AddComponent<FocusLine>();
        if (ship) return; // ShipChapter owns the chapter-specific gear, lighting and poses.
        var view = player.View;
        var inventory = FindFirstObjectByType<inventory>();
        view.gameObject.AddComponent<FieldHands>().Setup(body, player, inventory);
        if (station || stage == "TheLand_Scene" || stage=="Office_Scene") Particles(view.transform, false);
        if (stage == "RideToWork")
        {
            var car = FindFirstObjectByType<Car>();
            MapBoundary.Install(car.GetComponent<Rigidbody>());
        }

        if (station)
        {
            StationLights();
            BudgetShadows(view.transform);
        }
    }

    AudioSource Loop(AudioClip clip, float gain)
    {
        var source = new GameObject(clip.name).AddComponent<AudioSource>();
        source.transform.SetParent(transform, false);
        source.clip = clip;
        source.volume = gain;
        source.loop = true;
        source.Play();
        return source;
    }

    void Grade(string stage)
    {
        bool outdoors = stage == "Pier_Scene" || stage == "RideToWork";
        bool ocean = stage == "OpeningCutScene" || stage == "UnderWaterBase_Scene" || stage == "SeaDiving_Scene";
        var volume = gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 12;
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        volume.sharedProfile = profile;
        profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
        tone = profile.Add<ColorAdjustments>();
        exposure = outdoors ? -.24f : stage=="OpeningCutScene" || stage=="UnderWaterBase_Scene" ? -.55f : ocean ? .15f : -.06f;
        tone.postExposure.Override(exposure + (SettingsManager.Instance ? SettingsManager.Instance.brightness : 0));
        tone.saturation.Override(outdoors ? -17 : -9);
        tone.contrast.Override(ocean ? 3 : 6);
        var balance = profile.Add<WhiteBalance>();
        balance.temperature.Override(ocean ? -11 : outdoors ? -6 : -3);
        profile.Add<ChromaticAberration>().intensity.Override(.014f);
        profile.Add<DepthOfField>().mode.Override(DepthOfFieldMode.Off);
        var bloom = profile.Add<Bloom>();
        bloom.intensity.Override(ocean ? .18f : .115f);
        bloom.threshold.Override(1.12f);
        bloom.clamp.Override(4f);
        bloom.highQualityFiltering.Override(!SettingsManager.Instance || SettingsManager.Instance.Preset>=2);
        var split=profile.Add<SplitToning>();
        split.shadows.Override(ocean?new Color(.449f,.494f,.535f):new Color(.478f,.493f,.51f));
        split.highlights.Override(ocean?new Color(.5f,.507f,.52f):new Color(.534f,.51f,.481f));
        var lens = profile.Add<Vignette>();
        lens.intensity.Override(ocean ? .25f : .19f);
        lens.smoothness.Override(.54f);
        var film = profile.Add<FilmGrain>();
        film.type.Override(FilmGrainLookup.Thin1);
        film.intensity.Override(ocean?.053f:.025f);
        film.response.Override(.77f);
        PictureProfile(bloom,film);
        if (outdoors)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.40f,.48f,.54f);
            RenderSettings.fogDensity = stage == "RideToWork" ? .0052f : .0082f;
        }
        foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (light.type != LightType.Directional || !light.enabled) continue;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = .79f;
        }
    }

    readonly System.Collections.Generic.List<Light> workLights = new System.Collections.Generic.List<Light>();
    readonly Light[] nearby = new Light[3];
    Transform observer;
    float nextLighting;
    void BudgetShadows(Transform view)
    {
        observer = view;
        foreach(var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (light.name != "Spotlight" || light.type != LightType.Point || light.shadows == LightShadows.None) continue;
            // Each downward fixture used to render six cubemap faces, including the ceiling void.
            light.type = LightType.Spot;
            light.transform.rotation = Quaternion.LookRotation(Vector3.down,Vector3.forward);
            light.innerSpotAngle=96;
            light.spotAngle=143;
            light.shadows = LightShadows.None;
            light.shadowStrength = 0;
            workLights.Add(light);
        }
    }

    void LateUpdate()
    {
        if(opticsReady && Time.timeScale>0)UpdateOptics();
        if (!observer) return;
        if(Time.time >= nextLighting)
        {
            nextLighting=Time.time+.2f;
            int budget = SettingsManager.Instance ? SettingsManager.Instance.Preset : 2;
            for(int i=0;i<nearby.Length;i++)
            {
                nearby[i]=null;
                if(i>=budget)continue;
                float best=144;
                foreach(var lamp in workLights)
                {
                    if(!lamp || !lamp.isActiveAndEnabled || System.Array.IndexOf(nearby,lamp,0,i)>=0)continue;
                    float score=(lamp.transform.position-observer.position).sqrMagnitude;
                    if(lamp.shadows!=LightShadows.None)score*=.82f;
                    if(score>=best)continue;
                    best=score;
                    nearby[i]=lamp;
                }
            }
        }
        foreach(var lamp in workLights)
        {
            if(!lamp)continue;
            bool selected=System.Array.IndexOf(nearby,lamp)>=0;
            if(!selected && lamp.shadows==LightShadows.None)continue;
            float strength=Mathf.MoveTowards(lamp.shadowStrength,selected?.78f:0,Time.deltaTime*4);
            var mode=strength>0?LightShadows.Soft:LightShadows.None;
            if(lamp.shadows!=mode)lamp.shadows=mode;
            if(!Mathf.Approximately(lamp.shadowStrength,strength))lamp.shadowStrength=strength;
        }
    }

    void StationLights()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.26f,.34f,.42f);
        RenderSettings.ambientEquatorColor = new Color(.17f,.22f,.28f);
        RenderSettings.ambientGroundColor = new Color(.085f,.11f,.14f);
        // Place low power pools below the ceiling fans along the service route.
        foreach (var fan in FindObjectsByType<Turn_Move>(FindObjectsSortMode.None))
        {
            if (!fan.name.StartsWith("Fan_Wings")) continue;
            var light = new GameObject("Service downlight").AddComponent<Light>();
            light.transform.SetParent(transform);
            light.transform.position = fan.transform.position - Vector3.up * .32f;
            light.transform.rotation = Quaternion.LookRotation(Vector3.down);
            light.type = LightType.Spot;
            light.spotAngle = 110;
            light.innerSpotAngle = 55;
            light.range = 6;
            light.intensity = 3.8f;
            light.color = new Color(.56f,.78f,1);
        }
    }

    public void Leak(Vector3 p)
    {
        if(Physics.Raycast(p,Vector3.down,out var floor,3.8f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            DrinkSpill.PipeLeak(transform,floor,Resources.Load<CampaignArt>("CampaignArt"));
        var drip=Spray(transform,transform.InverseTransformPoint(p),false);
        var morning=Resources.Load<MorningArt>("MorningArt");
        if(!morning||!morning.water)return;
        var source=drip.gameObject.AddComponent<AudioSource>();
        source.clip=morning.water;
        source.volume=.11f;
        source.spatialBlend=1;
        source.minDistance=1;
        source.maxDistance=7;
        source.rolloffMode=AudioRolloffMode.Linear;
        source.loop=true;
        source.Play();
    }

    ParticleSystem Spray(Transform anchor, Vector3 offset,bool bubbles)
    {
        var ps=new GameObject(bubbles?"Propeller wash":"Seepage").AddComponent<ParticleSystem>();
        ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        ps.transform.SetParent(anchor,false);
        ps.transform.localPosition=offset;
        ps.transform.localRotation=Quaternion.Euler(bubbles?180:90,0,0);
        var m=ps.main;
        m.simulationSpace=ParticleSystemSimulationSpace.World;
        m.startLifetime=bubbles?2.1f:.68f;
        m.startSpeed=bubbles?1.4f:.45f;
        m.gravityModifier=bubbles?-.18f:1;
        m.startSize=new ParticleSystem.MinMaxCurve(.025f,bubbles?.14f:.05f);
        m.startColor=new Color(.64f,.89f,1,.6f);
        var shape=ps.shape;
        shape.shapeType=ParticleSystemShapeType.Cone;
        shape.angle=bubbles?14:2;
        shape.radius=bubbles?.29f:.014f;
        var emission=ps.emission;
        emission.rateOverTime=bubbles?43:3;
        var renderer=ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial=dustMaterial;
        if(!bubbles){renderer.renderMode=ParticleSystemRenderMode.Stretch;renderer.lengthScale=2;}
        ps.Play();
        return ps;
    }

    void Particles(Transform camera, bool underwater)
    {
        var system = new GameObject(underwater ? "Marine snow" : "Airborne dust").AddComponent<ParticleSystem>();
        system.transform.SetParent(camera, false);
        system.transform.localPosition = Vector3.forward * (underwater ? 4 : 1.9f);
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = system.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = underwater ? 180 : 72;
        main.startLifetime = 5;
        main.startSpeed = 0;
        main.gravityModifier = underwater ? .007f : .002f;
        main.startSize = new ParticleSystem.MinMaxCurve(.009f, underwater ? .051f : .023f);
        main.startColor = new Color(.71f,.82f,.89f, underwater ? .27f : .16f);
        var emission = system.emission;
        emission.rateOverTime = underwater ? 34 : 12;
        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = underwater ? new Vector3(9,6,7) : new Vector3(4,3,3);
        var fade = system.colorOverLifetime;
        fade.enabled = true;
        var alpha = new Gradient();
        alpha.SetKeys(new[] {new GradientColorKey(Color.white,0), new GradientColorKey(Color.white,1)},
            new[] {new GradientAlphaKey(0,0), new GradientAlphaKey(1,.2f), new GradientAlphaKey(0,1)});
        fade.color = alpha;
        dustMaterial = new Material(Resources.Load<Shader>("AtmosphereMotes"));
        dustMaterial.mainTexture=Resources.Load<CampaignArt>("CampaignArt").airborne;
        system.GetComponent<ParticleSystemRenderer>().sharedMaterial = dustMaterial;
        system.Play();
    }

    AudioClip transmission;
    AudioSource receiver;

    // The same short-short-long signature survives changes of depth and pitch.
    public void Pulse(float pitch, float gain, float delay=0)
    {
        if(!receiver){
            const int rate=24000;
            var samples=new float[rate*2];
            for(int i=0;i<samples.Length;i++){
                float time=i/(float)rate;
                float age=time<.26f?time:time<.68f?time-.26f:time-.68f;
                float envelope=Mathf.Sin(Mathf.PI*Mathf.Clamp01(age/(time<.68f?.205f:1.26f)));
                float hz=time<.26f?438:time<.68f?432:219;
                float phase=2*Mathf.PI*hz*age;
                samples[i]=envelope*Mathf.Exp(-age*2.7f)*(.72f*Mathf.Sin(phase)+.23f*Mathf.Sin(2.013f*phase));
            }
            transmission=AudioClip.Create("Seabed return",samples.Length,1,rate,false);
            transmission.SetData(samples,0);
            receiver=new GameObject("Hydrophone").AddComponent<AudioSource>();
            receiver.transform.SetParent(transform,false);
            receiver.playOnAwake=false;
            receiver.clip=transmission;
            var echo=receiver.gameObject.AddComponent<AudioEchoFilter>();
            echo.delay=370;echo.decayRatio=.3f;echo.wetMix=.23f;
        }
        receiver.pitch=pitch;
        receiver.volume=gain;
        receiver.PlayDelayed(delay);
    }

    void OnDestroy()
    {

        if(walker)walker.Footfall-=ContactAt;
        if(wetRubber)Destroy(wetRubber);
        if(sole)Destroy(sole);
        if (dustMaterial) Destroy(dustMaterial);
        if(transmission)Destroy(transmission);
        if(innerGlass)Destroy(innerGlass);
        ReleaseOptics();
        if (!profile) return;
        foreach (var component in profile.components) Destroy(component);
        Destroy(profile);
    }
}
