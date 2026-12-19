using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class CoastalSkyLighting : MonoBehaviour
{
    [SerializeField] private Material skyTemplate = null;
    [Tooltip("Peak daylight intensity in this scene's exposure.")]
    [SerializeField, Min(0f)] private float daylightIntensity = 1.45f;
    [SerializeField, Min(0f)] private float fullMoonIntensity = 0.032f;

    public static float Dusk { get; private set; }
    private static readonly int CycleState = Shader.PropertyToID("_CoastalSkyClock");
    private static readonly int WeatherState = Shader.PropertyToID("_CoastalSkyWeather");
    private static readonly int StartHour = Shader.PropertyToID("_StartHour");
    private static readonly int CycleMinutes = Shader.PropertyToID("_CycleMinutes");
    private static readonly int Animate = Shader.PropertyToID("_Animate");
    private static readonly int MoonAge = Shader.PropertyToID("_MoonAge");
    private static readonly int Azimuth = Shader.PropertyToID("_Azimuth");
    private static readonly int CloudCover = Shader.PropertyToID("_CloudCover");
    private static readonly int Variation = Shader.PropertyToID("_WeatherVariation");
    private static readonly int WeatherMinutes = Shader.PropertyToID("_WeatherMinutes");
    private static readonly int Wind = Shader.PropertyToID("_Wind");
    private const double LunarMonth = 29.53059;

    private Texture2D cloudMap;
    private Texture2D cumulusMap;
    private readonly List<SceneSun> scenes = new List<SceneSun>();
    private readonly List<GameObject> roots = new List<GameObject>();
    private readonly List<Light> lights = new List<Light>();
    private SceneSun active;
    private float nextScan;
    private System.Random random;
    private Vector2 cloudOrigin;
    private float weatherFrom, weatherTo, weatherProgress;
    private double elapsedDays, elapsedSeconds;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void StartSky()
    {
        var prefab = Resources.Load<GameObject>("CoastalSkyRuntime");
        if (prefab) DontDestroyOnLoad(Instantiate(prefab));
    }

    private sealed class SceneSun
    {
        public Scene scene;
        public Light light;
        public Light previousSun;
        public AmbientMode ambient;
        public Color skyColor, equatorColor, groundColor;
        public bool hasEnvironment;
        private Quaternion rotation;
        private Color color;
        private float intensity;
        private bool temperature;
        private LightBakingOutput baking;
        private LightShadows shadows;

        public void Bind(Light selected)
        {
            if (light == selected) return;
            RestoreLight();
            light = selected;
            if (!light) return;
            rotation = light.transform.rotation;
            color = light.color;
            intensity = light.intensity;
            temperature = light.useColorTemperature;
            baking = light.bakingOutput;
            shadows = light.shadows;
            var realtime = baking;
            realtime.lightmapBakeType = LightmapBakeType.Realtime;
            realtime.isBaked = false;
            light.bakingOutput = realtime;
            if (shadows == LightShadows.None) light.shadows = LightShadows.Soft;
            light.useColorTemperature = false;
        }

        public void RestoreLight()
        {
            if (!light) return;
            light.transform.rotation = rotation;
            light.color = color;
            light.intensity = intensity;
            light.useColorTemperature = temperature;
            light.bakingOutput = baking;
            light.shadows = shadows;
            light = null;
        }

        public void Activate()
        {
            if (!hasEnvironment)
            {
                previousSun = RenderSettings.sun;
                ambient = RenderSettings.ambientMode;
                skyColor = RenderSettings.ambientSkyColor;
                equatorColor = RenderSettings.ambientEquatorColor;
                groundColor = RenderSettings.ambientGroundColor;
                hasEnvironment = true;
            }
            RenderSettings.sun = light;
            RenderSettings.ambientMode = AmbientMode.Trilight;
        }

        public void RestoreEnvironment()
        {
            if (!hasEnvironment) return;
            RenderSettings.sun = previousSun;
            RenderSettings.ambientSkyColor = skyColor;
            RenderSettings.ambientEquatorColor = equatorColor;
            RenderSettings.ambientGroundColor = groundColor;
            RenderSettings.ambientMode = ambient;
            hasEnvironment = false;
        }
    }

    private void OnEnable()
    {
        if (!skyTemplate) return;
        cloudMap = skyTemplate.GetTexture("_CloudMap") as Texture2D;
        cumulusMap = skyTemplate.GetTexture("_CumulusMap") as Texture2D;
        SceneManager.sceneLoaded += SceneLoaded;
        SceneManager.sceneUnloaded += SceneUnloaded;
        SceneManager.activeSceneChanged += ActiveSceneChanged;
        random = new System.Random(Guid.NewGuid().GetHashCode());
        cloudOrigin = new Vector2((float)random.NextDouble(), (float)random.NextDouble());
        weatherFrom = NextWeather();
        weatherTo = NextWeather();
        elapsedDays = elapsedSeconds = 0;
        weatherProgress = 0;
        RefreshActiveScene();
        Apply(0);
    }

    private void SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene == SceneManager.GetActiveScene()) RefreshActiveScene();
    }

    private void ActiveSceneChanged(Scene previous, Scene current) => RefreshActiveScene();

    private void RefreshActiveScene()
    {
        Scene current = SceneManager.GetActiveScene();
        bool eligible = current.IsValid() && current.isLoaded && RenderSettings.skybox == skyTemplate;
        if (active != null && (active.scene != current || !eligible))
        {
            // Unity has already switched RenderSettings when activeSceneChanged fires.
            // Restore the old light directly, but never write its environment into the new scene.
            if (active.scene == current) active.RestoreEnvironment();
            active.RestoreLight();
            active = null;
            ClearShaderClock();
        }
        if (!eligible) return;
        if (active == null)
        {
            foreach (var entry in scenes)
                if (entry.scene == current) { active = entry; break; }
            if (active == null)
            {
                active = new SceneSun { scene = current };
                scenes.Add(active);
            }
            SelectSun(active);
            nextScan = Time.unscaledTime + 2f;
        }
        else if ((!active.light || !active.light.isActiveAndEnabled || active.light.type != LightType.Directional
                 || active.light.gameObject.scene != current) && Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + 2f;
            SelectSun(active);
        }
    }

    private void SelectSun(SceneSun entry)
    {
        Light selected = RenderSettings.sun;
        if (!selected || !selected.isActiveAndEnabled || selected.gameObject.scene != entry.scene
                      || selected.type != LightType.Directional)
        {
            selected = null;
            entry.scene.GetRootGameObjects(roots);
            foreach (var root in roots)
            {
                root.GetComponentsInChildren(false, lights);
                foreach (var light in lights)
                    if (light.type == LightType.Directional && light.isActiveAndEnabled
                        && (!selected || light.intensity > selected.intensity)) selected = light;
            }
            roots.Clear();
            lights.Clear();
        }
        entry.Bind(selected);
        if (entry.light) entry.Activate();
        else entry.RestoreEnvironment();
    }

    private void SceneUnloaded(Scene scene)
    {
        for (int i = scenes.Count - 1; i >= 0; --i)
            if (scenes[i].scene == scene)
            {
                if (active == scenes[i])
                {
                    active = null;
                    ClearShaderClock();
                }
                scenes.RemoveAt(i);
            }
    }

    private float NextWeather() => (float)random.NextDouble() * 2f - 1f;

    private void Update()
    {
        if (!skyTemplate) return;
        RefreshActiveScene();
        Apply(Time.deltaTime);
    }

    private void Apply(float delta)
    {
        elapsedSeconds += delta;
        elapsedDays += delta * skyTemplate.GetFloat(Animate) / (60.0 * Mathf.Max(0.25f, skyTemplate.GetFloat(CycleMinutes)));
        float day = (float)((skyTemplate.GetFloat(StartHour) / 24.0 + elapsedDays) % 1.0);
        float lunation = (float)(((skyTemplate.GetFloat(MoonAge) + elapsedDays) / LunarMonth) % 1.0);
        float seconds = (float)elapsedSeconds;

        weatherProgress += delta / Mathf.Max(15f, 60f * skyTemplate.GetFloat(WeatherMinutes));
        while (weatherProgress >= 1f)
        {
            weatherFrom = weatherTo;
            weatherTo = NextWeather();
            weatherProgress -= 1f;
        }
        float weather = Mathf.SmoothStep(weatherFrom, weatherTo, weatherProgress);
        if (active == null) return;
        Shader.SetGlobalVector(CycleState, new Vector4(day, lunation, seconds, 1f));
        Shader.SetGlobalVector(WeatherState, new Vector4(cloudOrigin.x, cloudOrigin.y, weather, 0f));

        Light source = active.light;
        if (!source || !source.isActiveAndEnabled || source.type != LightType.Directional
                    || source.gameObject.scene != active.scene) return;

        float phase = 2f * Mathf.PI * (day - 0.25f);
        float elongation = 2f * Mathf.PI * lunation;
        Vector3 sun = OrbitDirection(phase);
        Dusk=1f-SmoothRange(-.075f,.13f,sun.y);
        float latitude = 0.089f * Mathf.Sin(elongation + 0.82f);
        Vector3 moon = Mathf.Cos(latitude) * OrbitDirection(phase - elongation)
                     + Mathf.Sin(latitude) * new Vector3(0, -0.43589f, 0.90f);
        float illumination = Mathf.Clamp01(0.5f - 0.5f * Vector3.Dot(sun, moon));
        bool solar = sun.y > -0.009f;
        Vector3 disk = solar ? sun : moon;
        Vector3 worldDirection = Quaternion.AngleAxis(skyTemplate.GetFloat(Azimuth), Vector3.up) * disk;
        Quaternion rotation = Quaternion.LookRotation(-worldDirection, Vector3.up);

        float baseCover = skyTemplate.GetFloat(CloudCover);
        float variation = skyTemplate.GetFloat(Variation);
        float cover = Mathf.Clamp01(baseCover + variation * weather * 0.43f * 4f * baseCover * (1f - baseCover));
        float clouds = CloudOpacity(disk, seconds, cover, variation, weather);
        float transmission = 1f - 0.90f * clouds;
        Color directColor;
        float intensity;
        if (solar)
        {
            float altitude = Mathf.Max(0f, sun.y);
            float airMass = 1f / Mathf.Sqrt(altitude * altitude + 0.0025f);
            float red = Mathf.Exp(-0.065f * airMass);
            directColor = new Color(1f, Mathf.Exp(-0.135f * airMass) / red,
                                     Mathf.Exp(-0.255f * airMass) / red).gamma;
            intensity = daylightIntensity * red * SmoothRange(-0.009f, 0.009f, sun.y) * transmission;
        }
        else
        {
            directColor = new Color(0.72f, 0.80f, 1f);
            intensity = fullMoonIntensity * illumination * SmoothRange(0f, 0.22f, moon.y)
                             * (1f - SmoothRange(-0.16f, -0.009f, sun.y)) * transmission;
        }

        source.transform.rotation = rotation;
        source.color = directColor;
        source.intensity = intensity;
        float daylight = SmoothRange(-0.15f, 0.30f, sun.y);
        float twilight = 1f - SmoothRange(0.01f, 0.24f, Mathf.Abs(sun.y));
        Color ambientSky = Color.Lerp(new Color(0.065f,0.083f,0.14f), new Color(0.63f,0.74f,0.90f), daylight);
        Color horizon = Color.Lerp(new Color(0.057f,0.066f,0.098f), new Color(0.68f,0.73f,0.78f), daylight);
        float blueHour = 1f - SmoothRange(0.025f,0.16f,Mathf.Abs(sun.y + 0.12f));
        Color afterglow = Color.Lerp(new Color(0.79f,0.44f,0.28f),new Color(0.84f,0.55f,0.48f),
                                    SmoothRange(-0.35f,0.35f,sun.x));
        Color twilightSky = Color.Lerp(ambientSky,new Color(0.42f,0.38f,0.53f),twilight*0.65f);
        RenderSettings.ambientSkyColor = Color.Lerp(twilightSky,new Color(0.19f,0.26f,0.42f),blueHour*0.74f);
        RenderSettings.ambientEquatorColor = Color.Lerp(horizon,afterglow,twilight*0.75f);
        RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.026f,0.03f,0.05f), new Color(0.32f,0.31f,0.30f), daylight);
    }

    private static Vector3 OrbitDirection(float angle)
    {
        float s = Mathf.Sin(angle);
        return new Vector3(Mathf.Cos(angle), 0.90f * s, 0.43589f * s);
    }

    private static float SmoothRange(float lower, float upper, float value) =>
        Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(lower, upper, value));

    // Sample the same cloud layers the sky shader places in front of the disk.
    private float CloudOpacity(Vector3 disk, float seconds, float cover, float variation, float weather)
    {
        if (!cloudMap || !cloudMap.isReadable) return cover;
        float h = Mathf.Max(0f, disk.y);
        Vector2 cloudUV = new Vector2(disk.x, disk.z) * (0.42f / (h + Mathf.Sqrt(h*h + 0.036f)));
        Vector2 drift = new Vector2(0.00055f, 0.00019f) * (seconds * skyTemplate.GetFloat(Wind));
        Vector2 layer = new Vector2(cloudUV.y, -cloudUV.x) * 0.71f - drift * 0.67f
                      + new Vector2(cloudOrigin.y, cloudOrigin.x) + Vector2.one * 0.41f;
        Color warp = cloudMap.GetPixelBilinear(layer.x * 0.61f, layer.y * 0.61f);
        Vector2 uv = cloudUV + drift + cloudOrigin + new Vector2(warp.r-0.5f,warp.g-0.5f) * (0.06f * variation);
        float density = Mathf.Lerp(cloudMap.GetPixelBilinear(uv.x,uv.y).r, cloudMap.GetPixelBilinear(layer.x,layer.y).r,
                                   (0.19f + 0.09f * weather) * variation);
        float threshold = Mathf.Lerp(0.87f, 0.27f, cover);
        float overhead = SmoothRange(threshold-0.06f, threshold+0.12f, density)
                       * SmoothRange(-0.004f,0.041f,disk.y) * SmoothRange(0f,0.10f,cover);
        float bankV = (disk.y + 0.018f) / Mathf.Lerp(0.21f,0.43f,cover);
        if (!cumulusMap || !cumulusMap.isReadable || bankV >= 1f) return overhead;
        float bankU = Mathf.Atan2(disk.z,disk.x)/(2f*Mathf.PI) + cloudOrigin.x + seconds*skyTemplate.GetFloat(Wind)*0.000035f;
        float bank = cumulusMap.GetPixelBilinear(bankU,Mathf.Clamp01(bankV)).a
                   * SmoothRange(0f,0.46f,cover) * SmoothRange(0f,0.09f,bankV) * (1f-SmoothRange(0.94f,1f,bankV));
        return overhead + (1f-overhead)*bank;
    }

    private static void ClearShaderClock()
    {
        Shader.SetGlobalVector(CycleState, Vector4.zero);
        Shader.SetGlobalVector(WeatherState, Vector4.zero);
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= SceneLoaded;
        SceneManager.sceneUnloaded -= SceneUnloaded;
        SceneManager.activeSceneChanged -= ActiveSceneChanged;
        if (active != null && active.scene == SceneManager.GetActiveScene()) active.RestoreEnvironment();
        foreach (var entry in scenes) entry.RestoreLight();
        scenes.Clear();
        active = null;
        ClearShaderClock();
    }
}
