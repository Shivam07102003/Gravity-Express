using UnityEngine;

public sealed class GameAudio : MonoBehaviour
{
    private const int SampleRate = 22050;

    private static GameAudio instance;

    private AudioSource musicSource;
    private AudioSource effectsSource;
    private AudioClip pickupClip;
    private AudioClip footstepClip;
    private AudioClip dropClip;
    private AudioClip launchClip;
    private AudioClip chargeClip;
    private AudioClip boostClip;
    private AudioClip warningClip;
    private AudioClip recoveryClip;
    private AudioClip landingClip;
    private AudioClip damageClip;
    private AudioClip asteroidClip;
    private AudioClip deliveryClip;
    private AudioClip uiClip;
    private int footstepIndex;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null)
            return;

        GameAudio existing = FindAnyObjectByType<GameAudio>();
        if (existing != null)
        {
            instance = existing;
            return;
        }

        new GameObject("Game Audio").AddComponent<GameAudio>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicSource.volume = 0.45f;

        effectsSource = gameObject.AddComponent<AudioSource>();
        effectsSource.playOnAwake = false;
        effectsSource.volume = 0.8f;

        CreateClips();
        musicSource.clip = CreateMusic();
        musicSource.Play();
    }

    private void CreateClips()
    {
        pickupClip = CreateTone("Package pickup", 480f, 820f, 0.18f, 0.45f, 0f);
        footstepClip = CreateTone("Astronaut footstep", 125f, 68f, 0.13f, 0.42f, 0.42f);
        dropClip = CreateTone("Package drop", 180f, 80f, 0.25f, 0.5f, 0.05f);
        launchClip = CreateTone("Power Boots launch", 90f, 440f, 0.55f, 0.55f, 0.08f);
        chargeClip = CreateTone("Boot capacitor", 175f, 640f, .28f, .32f, .025f);
        boostClip = CreateTone("Thruster burst", 260f, 52f, .46f, .50f, .38f);
        warningClip = CreateTone("Suit warning", 740f, 695f, .12f, .32f, 0f);
        recoveryClip = CreateChord("Checkpoint return", new[] { 330f, 440f, 550f }, .7f);
        landingClip = CreateTone("Landing", 150f, 65f, 0.2f, 0.45f, 0.08f);
        damageClip = CreateTone("Package damage", 105f, 38f, 0.38f, 0.65f, 0.22f);
        asteroidClip = CreateTone("Asteroid hit", 75f, 30f, 0.45f, 0.7f, 0.38f);
        deliveryClip = CreateChord("Delivery complete", new[] { 392f, 493.88f, 587.33f, 783.99f }, 1.3f);
        uiClip = CreateTone("UI click", 650f, 850f, 0.08f, 0.25f, 0f);
    }

    private static AudioClip CreateMusic()
    {
        const float duration = 16f;
        int sampleCount = Mathf.RoundToInt(duration * SampleRate);
        float[] data = new float[sampleCount];
        float[] roots = { 110f, 130.81f, 98f, 123.47f };

        for (int i = 0; i < sampleCount; i++)
        {
            float time = i / (float)SampleRate;
            int section = Mathf.Min(roots.Length - 1, Mathf.FloorToInt(time / 4f));
            float localTime = time - section * 4f;
            float envelope = Mathf.Sin(Mathf.PI * localTime / 4f);
            envelope *= envelope;
            float root = roots[section];

            float pad = Mathf.Sin(2f * Mathf.PI * root * time);
            pad += 0.55f * Mathf.Sin(2f * Mathf.PI * root * 1.5f * time);
            pad += 0.35f * Mathf.Sin(2f * Mathf.PI * root * 2f * time);

            float beatTime = time - Mathf.Floor(time);
            float pulse = Mathf.Sin(2f * Mathf.PI * root * 3f * beatTime)
                * Mathf.Exp(-5f * beatTime);

            data[i] = (pad * 0.075f + pulse * 0.035f) * envelope;
        }

        AudioClip clip = AudioClip.Create("Gravity Express ambient", sampleCount, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip CreateTone(
        string name,
        float startFrequency,
        float endFrequency,
        float duration,
        float volume,
        float noiseAmount)
    {
        int sampleCount = Mathf.RoundToInt(duration * SampleRate);
        float[] data = new float[sampleCount];
        uint noiseState = 2463534242;
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float progress = i / (float)Mathf.Max(1, sampleCount - 1);
            float frequency = Mathf.Lerp(startFrequency, endFrequency, progress);
            phase += 2f * Mathf.PI * frequency / SampleRate;
            float envelope = Mathf.Sin(Mathf.PI * progress);

            noiseState ^= noiseState << 13;
            noiseState ^= noiseState >> 17;
            noiseState ^= noiseState << 5;
            float noise = (noiseState / (float)uint.MaxValue) * 2f - 1f;

            data[i] = (Mathf.Sin(phase) * (1f - noiseAmount) + noise * noiseAmount)
                * envelope * volume;
        }

        AudioClip clip = AudioClip.Create(name, sampleCount, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip CreateChord(string name, float[] frequencies, float duration)
    {
        int sampleCount = Mathf.RoundToInt(duration * SampleRate);
        float[] data = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float time = i / (float)SampleRate;
            float progress = i / (float)Mathf.Max(1, sampleCount - 1);
            float envelope = Mathf.Sin(Mathf.PI * progress);
            float value = 0f;

            for (int note = 0; note < frequencies.Length; note++)
            {
                float startDelay = note * 0.11f;
                if (time >= startDelay)
                    value += Mathf.Sin(2f * Mathf.PI * frequencies[note] * (time - startDelay));
            }

            data[i] = value / frequencies.Length * envelope * 0.55f;
        }

        AudioClip clip = AudioClip.Create(name, sampleCount, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private void Play(AudioClip clip, float pitch = 1f)
    {
        if (clip == null)
            return;

        effectsSource.pitch = pitch;
        effectsSource.PlayOneShot(clip);
    }

    public static void PlayPickup() => instance?.Play(instance.pickupClip);
    public static void PlayFootstep()
    {
        if (instance == null)
            return;

        instance.footstepIndex++;
        float pitch = instance.footstepIndex % 2 == 0 ? 0.94f : 1.04f;
        instance.Play(instance.footstepClip, pitch);
    }
    public static void PlayDrop() => instance?.Play(instance.dropClip);
    public static void PlayLaunch() => instance?.Play(instance.launchClip);
    public static void PlayCharge() => instance?.Play(instance.chargeClip);
    public static void PlayBoost() => instance?.Play(instance.boostClip);
    public static void PlayWarning() => instance?.Play(instance.warningClip);
    public static void PlayRecovery() => instance?.Play(instance.recoveryClip);
    public static void PlayLanding() => instance?.Play(instance.landingClip);
    public static void PlayDamage() => instance?.Play(instance.damageClip);
    public static void PlayAsteroidHit() => instance?.Play(instance.asteroidClip);
    public static void PlayDelivery() => instance?.Play(instance.deliveryClip);
    public static void PlayUi() => instance?.Play(instance.uiClip);
}
