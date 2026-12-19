using UnityEngine;

// The Dead Hour - fluorescent flicker (corridor) or slow pulse (red emergency light).
public class FlickerLight : MonoBehaviour
{
    public bool pulse = false;
    public float pulseSpeed = 2f;
    [Range(0f, 1f)] public float flickerChance = 0.03f;   // per frame at 60 fps
    public float baseIntensity = -1f;

    Light l;
    float burst;

    void Start()
    {
        l = GetComponent<Light>();
        if (l != null && baseIntensity < 0f) baseIntensity = l.intensity;
    }

    void Update()
    {
        if (l == null) return;
        if (pulse)
        {
            l.intensity = baseIntensity * (0.55f + 0.45f * Mathf.Sin(Time.time * pulseSpeed));
            return;
        }
        if (burst > 0f)
        {
            burst -= Time.deltaTime;
            l.intensity = Random.value < 0.5f ? baseIntensity * 0.1f : baseIntensity * 0.9f;
            if (burst <= 0f) l.intensity = baseIntensity;
        }
        else if (Random.value < flickerChance * Time.deltaTime * 60f)
        {
            burst = Random.Range(0.1f, 0.6f);
        }
    }
}