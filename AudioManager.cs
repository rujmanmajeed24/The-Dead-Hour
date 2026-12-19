using UnityEngine;

// The Dead Hour - all sound in one place. Drag Shamin's clips into the slots (any can stay empty).
// Hooks itself to evidence pickup (shutter), gloves (snap), footsteps, low-time tension and endings.
// Put on "Systems".
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Loops")]
    public AudioClip labHum;
    public AudioClip rain;
    public AudioClip tensionLoop;
    [Range(0f, 1f)] public float ambienceVolume = 0.35f;

    [Header("Effects")]
    public AudioClip gloveSnap;
    public AudioClip cameraShutter;
    public AudioClip intercomCrackle;
    public AudioClip doorSound;
    public AudioClip[] footsteps;
    public AudioClip stingerGood;
    public AudioClip stingerBad;
    [Range(0f, 1f)] public float sfxVolume = 0.8f;

    [Header("Voice lines (optional)")]
    public AudioClip marshIntercomLine;

    AudioSource humSrc, rainSrc, tensionSrc, sfxSrc;
    bool lastGloves;
    Vector3 lastPos;
    float stepTimer;

    void Awake()
    {
        Instance = this;
        humSrc = MakeSource(labHum, true, ambienceVolume);
        rainSrc = MakeSource(rain, true, ambienceVolume * 0.7f);
        tensionSrc = MakeSource(tensionLoop, true, 0f);
        sfxSrc = MakeSource(null, false, sfxVolume);
    }

    void OnEnable()
    {
        EvidenceItem.OnCollected += OnEvidence;
        GameManager.OnGameEnded += OnEnded;
    }

    void OnDisable()
    {
        EvidenceItem.OnCollected -= OnEvidence;
        GameManager.OnGameEnded -= OnEnded;
    }

    AudioSource MakeSource(AudioClip clip, bool loop, float vol)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = loop;
        s.volume = vol;
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        if (clip != null && loop) s.Play();
        return s;
    }

    void Update()
    {
        // gloves on/off snap
        if (Gloves.On != lastGloves) { lastGloves = Gloves.On; Play(gloveSnap); }

        // tension rises in the last 10 minutes
        var gm = GameManager.Instance;
        if (tensionSrc.clip != null && gm != null)
        {
            float target = gm.State == GameState.Ending ? 0f : (gm.MinutesLeft < 10f ? 0.5f : 0.12f);
            tensionSrc.volume = Mathf.MoveTowards(tensionSrc.volume, target, Time.deltaTime * 0.1f);
            if (!tensionSrc.isPlaying && gm.State != GameState.Intro) tensionSrc.Play();
        }

        // footsteps
        var pc = PlayerController.Instance;
        if (pc != null && footsteps != null && footsteps.Length > 0)
        {
            Vector3 p = pc.transform.position;
            float speed = new Vector2(p.x - lastPos.x, p.z - lastPos.z).magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            lastPos = p;
            if (speed > 0.5f)
            {
                stepTimer -= Time.deltaTime;
                if (stepTimer <= 0f)
                {
                    Play(footsteps[Random.Range(0, footsteps.Length)], 0.5f);
                    stepTimer = speed > 3.5f ? 0.33f : 0.5f;
                }
            }
        }
    }

    void OnEvidence(string id) { Play(cameraShutter); }

    void OnEnded(EndingType e, string reason) { Play(e == EndingType.CaseClosed ? stingerGood : stingerBad); }

    public void Play(AudioClip clip, float volumeScale = 1f)
    {
        if (clip != null && sfxSrc != null) sfxSrc.PlayOneShot(clip, volumeScale);
    }

    // Hook these from SimpleInteractable's On Interact list in the Inspector
    public void PlayIntercom()
    {
        Play(intercomCrackle);
        if (marshIntercomLine != null) Play(marshIntercomLine);
    }

    public void PlayDoor() { Play(doorSound); }
}
