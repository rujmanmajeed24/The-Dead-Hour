using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The Dead Hour - realism pass done from code:
//  real lights at Shamin's Light_* markers, corridor flicker, red emergency light,
//  reflection probes, dark ambient + low fog, and a post-processing Volume
//  (bloom, vignette, cold grading, film grain, ACES tonemapping, depth of field during interrogation).
// Also turns the player to face down the corridor at spawn. Put on "Systems".
public class LightingSetup : MonoBehaviour
{
    [Header("Lights")]
    public Color roomColor = new Color(0.85f, 0.93f, 1f);
    public float roomIntensity = 1.6f;
    public float roomRange = 7f;
    public Color coldRoomColor = new Color(0.7f, 0.85f, 1f);

    [Header("Atmosphere")]
    public Color ambient = new Color(0.05f, 0.06f, 0.08f);
    public bool fog = true;
    public float fogDensity = 0.03f;

    DepthOfField dof;

    void Start()
    {
        SetupLights();
        SetupAtmosphere();
        SetupPostFX();
        FacePlayerDownCorridor();
    }

    void Update()
    {
        // small depth of field only while interrogating
        if (dof != null)
            dof.active = DialogueRunner.Instance != null && DialogueRunner.Instance.IsOpen;
    }

    void SetupLights()
    {
        foreach (var dl in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (dl.type == LightType.Directional) dl.intensity = 0.05f;   // building is closed, no sun inside

        foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            string n = t.name;
            if (!n.StartsWith("Light_") || t.GetComponent<Light>() != null) continue;

            var l = t.gameObject.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = roomColor;
            l.intensity = roomIntensity;
            l.range = roomRange;
            l.shadows = LightShadows.None;

            if (n.StartsWith("Light_Bulb"))
            {
                l.color = new Color(1f, 0.78f, 0.5f);
                l.intensity = 2.5f;
                l.range = 5f;
                l.shadows = LightShadows.Soft;
            }
            else if (n.StartsWith("Light_Surgical"))
            {
                l.type = LightType.Spot;
                t.rotation = Quaternion.LookRotation(Vector3.down);
                l.color = new Color(0.9f, 0.97f, 1f);
                l.intensity = 5f;
                l.range = 4f;
                l.spotAngle = 60f;
                l.shadows = LightShadows.Soft;
            }
            else if (n.StartsWith("Light_ColdRoom"))
            {
                l.color = coldRoomColor;
                l.intensity = roomIntensity * 0.8f;
            }
            else if (n.StartsWith("Light_Corridor"))
            {
                var f = t.gameObject.AddComponent<FlickerLight>();
                f.flickerChance = n.EndsWith("_3") || n.Contains("_3.") ? 0.05f : 0.006f;   // one bad tube, rest subtle
            }

            // reflection probe in the middle of each room (steel + tile reflections)
            if (n.EndsWith("_1") || n.Contains("_1."))
            {
                var probeGO = new GameObject("Probe_" + n);
                probeGO.transform.position = t.position + Vector3.down * 1.3f;
                var p = probeGO.AddComponent<ReflectionProbe>();
                p.mode = ReflectionProbeMode.Realtime;
                p.refreshMode = ReflectionProbeRefreshMode.OnAwake;
                p.size = n.Contains("Corridor") ? new Vector3(22f, 3f, 3f) : new Vector3(10f, 3f, 6f);
                p.boxProjection = true;
                p.resolution = 128;
            }
        }

        // red emergency light over the back door
        Transform back = PlayerController.FindByPrefix("P_DoorFrame_Back");
        Transform start = PlayerController.FindByPrefix("PlayerStart");
        if (back != null)
        {
            Vector3 toCorridor = start != null ? (start.position - back.position) : -back.forward;
            toCorridor.y = 0f; toCorridor.Normalize();
            var red = new GameObject("Light_EmergencyRed");
            red.transform.position = back.position + toCorridor * 0.6f + Vector3.up * 2.6f;
            var rl = red.AddComponent<Light>();
            rl.type = LightType.Point;
            rl.color = new Color(1f, 0.08f, 0.05f);
            rl.intensity = 2f;
            rl.range = 5f;
            var f = red.AddComponent<FlickerLight>();
            f.pulse = true;
            f.pulseSpeed = 2.2f;
        }
    }

    void SetupAtmosphere()
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = ambient;
        RenderSettings.fog = fog;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = fogDensity;
        RenderSettings.fogColor = new Color(0.04f, 0.05f, 0.07f);
    }

    void SetupPostFX()
    {
        var cam = Camera.main;
        if (cam != null)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        }

        var go = new GameObject("PostFX_Volume");
        var vol = go.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 10f;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        vol.profile = profile;

        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(0.9f);
        bloom.intensity.Override(0.8f);
        bloom.scatter.Override(0.7f);

        var vig = profile.Add<Vignette>(true);
        vig.intensity.Override(0.38f);
        vig.smoothness.Override(0.45f);

        var ca = profile.Add<ColorAdjustments>(true);
        ca.postExposure.Override(0.3f);
        ca.contrast.Override(12f);
        ca.saturation.Override(-18f);
        ca.colorFilter.Override(new Color(0.88f, 0.95f, 1f));

        var tone = profile.Add<Tonemapping>(true);
        tone.mode.Override(TonemappingMode.ACES);

        var grain = profile.Add<FilmGrain>(true);
        grain.type.Override(FilmGrainLookup.Thin1);
        grain.intensity.Override(0.25f);

        dof = profile.Add<DepthOfField>(true);
        dof.mode.Override(DepthOfFieldMode.Gaussian);
        dof.gaussianStart.Override(3f);
        dof.gaussianEnd.Override(9f);
        dof.active = false;
    }

    void FacePlayerDownCorridor()
    {
        var pc = PlayerController.Instance;
        Transform back = PlayerController.FindByPrefix("P_DoorFrame_Back");
        if (pc == null || back == null) return;
        Vector3 dir = back.position - pc.transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f) pc.transform.rotation = Quaternion.LookRotation(dir);
    }
}
