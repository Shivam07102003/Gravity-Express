using UnityEngine;

public sealed class GameAudio : MonoBehaviour
{
    private const int SampleRate = 22050;

    private static GameAudio instance;

    private AudioSource musicSource;
    private AudioSource effectsSource;
    private AudioClip pickupClip;
    private AudioClip[] footsteps;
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
        footsteps = new AudioClip[4];
        for (int i = 0; i < footsteps.Length; i++)
            footsteps[i] = CreateBootStep(i);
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
        float[] arpeggio = { 2f, 3f, 4f, 3f, 2.5f, 3f, 4.5f, 3f };
        float[] voiceNotes = { 220f, 261.63f, 293.66f, 246.94f, 196f, 246.94f, 293.66f, 220f };
        float voicePhase = 0f;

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

            int beat = Mathf.FloorToInt(time * 2f);
            float beatTime = time - beat * .5f;
            float pulse = Mathf.Sin(2f * Mathf.PI * root * beatTime)
                * Mathf.Exp(-8f * beatTime) * Mathf.Clamp01(beatTime / .008f);
            float kick = Mathf.Sin(2f * Mathf.PI * (48f * beatTime +
                1.4f * (1f - Mathf.Exp(-32f * beatTime)))) * Mathf.Exp(-21f * beatTime);
            float hatTime = time % .25f;
            float hat = Mathf.Sin(2f * Mathf.PI * 3107f * hatTime)
                * Mathf.Sin(2f * Mathf.PI * 4789f * hatTime) * Mathf.Exp(-65f * hatTime);

            // A sustained A/E drone spans chord changes and wraps on whole cycles.
            float drone = .065f * Mathf.Sin(2f * Mathf.PI * 110f * time)
                + .04f * Mathf.Sin(2f * Mathf.PI * 165f * time);
            int step = Mathf.FloorToInt(localTime * 2f);
            float noteTime = localTime - step * .5f;
            float pluck = Mathf.Sin(2f * Mathf.PI * root * arpeggio[step % arpeggio.Length] * noteTime)
                * Mathf.Sin(2f * Mathf.PI * noteTime) * Mathf.Exp(-6f * noteTime);
            int phrase = (beat + (section % 2) * 2) % voiceNotes.Length;
            float phraseTime = beatTime - (beat % 2 == 0 ? .08f : .18f);
            float voiceFrequency = voiceNotes[phrase] * (1f + .003f * Mathf.Sin(2f * Mathf.PI * 4.8f * time));
            voicePhase = (voicePhase + voiceFrequency / SampleRate) % 1f;
            float angle = 2f * Mathf.PI * voicePhase;
            float vowel = Mathf.Sin(angle) + .48f * Mathf.Sin(2f * angle)
                + (.24f + .14f * envelope) * Mathf.Sin(3f * angle) + .12f * Mathf.Sin(5f * angle);
            float breath = Mathf.SmoothStep(0f, 1f, phraseTime / .045f)
                * Mathf.SmoothStep(0f, 1f, (.28f - phraseTime) / .11f);
            data[i] = drone * .75f + pad * .06f * envelope + .10f * pulse
                + .11f * pluck + .10f * vowel * breath + .15f * kick + .065f * hat;
        }

        AudioClip clip = AudioClip.Create("Gravity Express ambient", sampleCount, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip CreateBootStep(int variation)
    {
        var random = new System.Random(517 + variation);
        float[] data = new float[SampleRate / 4];
        float filtered = 0f;
        float phase = 0f;
        float toeDelay = .045f + variation * .006f;
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)SampleRate;
            float noise = (float)random.NextDouble() * 2f - 1f;
            filtered += .12f * (noise - filtered);
            phase += 2f * Mathf.PI * (58f + variation * 2f + 62f * Mathf.Exp(-40f * t)) / SampleRate;
            float heel = Mathf.Sin(phase) * Mathf.Exp(-31f * t);
            float toe = Mathf.Max(0f, t - toeDelay);
            float scuff = filtered * (Mathf.Exp(-58f * t) + 1.9f * (1f - Mathf.Exp(-130f * toe)) * Mathf.Exp(-28f * toe));
            data[i] = (.32f * heel + .30f * scuff) * Mathf.Clamp01(t / .009f) * Mathf.Clamp01((.25f - t) / .015f);
        }
        var clip = AudioClip.Create("Boot step " + variation, data.Length, 1, SampleRate, false);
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

        instance.Play(instance.footsteps[instance.footstepIndex]);
        instance.footstepIndex = (instance.footstepIndex + 1) % instance.footsteps.Length;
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
