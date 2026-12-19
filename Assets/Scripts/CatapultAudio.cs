using UnityEngine;

/// <summary>Creates short sound effects at runtime so the prototype needs no audio files.</summary>
public sealed class CatapultAudio : MonoBehaviour
{
    private const int SampleRate = 22050;

    private AudioSource audioSource;
    private AudioClip launchClip;
    private AudioClip impactClip;
    private AudioClip breakClip;
    private AudioClip missClip;
    private AudioClip victoryClip;
    private AudioClip selectClip;
    private float volume = 0.65f;

    public float Volume
    {
        get { return volume; }
        set { volume = Mathf.Clamp01(value); }
    }

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        audioSource.dopplerLevel = 0f;
    }

    public void Initialize(float initialVolume)
    {
        Volume = initialVolume;
        if (launchClip != null)
        {
            return;
        }

        launchClip = CreateTone("Launch", 0.34f, new[] { 460f, 330f, 170f }, 0.10f);
        impactClip = CreateTone("Impact", 0.20f, new[] { 240f, 100f }, 0.34f);
        breakClip = CreateTone("Break", 0.42f, new[] { 280f, 180f, 90f, 55f }, 0.42f);
        missClip = CreateTone("Miss", 0.24f, new[] { 210f, 150f, 120f }, 0.05f);
        victoryClip = CreateTone("Victory", 0.85f, new[] { 523f, 659f, 784f }, 0.01f);
        selectClip = CreateTone("Menu Select", 0.12f, new[] { 600f, 820f }, 0.01f);
    }

    public void PlayLaunch() { Play(launchClip); }
    public void PlayImpact() { Play(impactClip); }
    public void PlayBreak() { Play(breakClip); }
    public void PlayMiss() { Play(missClip); }
    public void PlayVictory() { Play(victoryClip); }
    public void PlayMenuSelect() { Play(selectClip); }

    private void Play(AudioClip clip)
    {
        if (clip != null && audioSource != null && volume > 0.001f)
        {
            audioSource.PlayOneShot(clip, volume);
        }
    }

    private static AudioClip CreateTone(string clipName, float duration, float[] notes, float noiseAmount)
    {
        int sampleCount = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
        float[] samples = new float[sampleCount];
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float progress = i / (float)sampleCount;
            float notePosition = progress * notes.Length;
            int noteIndex = Mathf.Min(notes.Length - 1, Mathf.FloorToInt(notePosition));
            float noteBlend = notePosition - noteIndex;
            float frequency = noteIndex < notes.Length - 1
                ? Mathf.Lerp(notes[noteIndex], notes[noteIndex + 1], noteBlend)
                : notes[noteIndex];
            phase += Mathf.PI * 2f * frequency / SampleRate;

            float attack = Mathf.Clamp01(progress * 35f);
            float envelope = attack * Mathf.Pow(1f - progress, 1.8f);
            float tone = Mathf.Sin(phase) * (1f - noiseAmount);
            float noise = Random.Range(-1f, 1f) * noiseAmount;
            samples[i] = (tone + noise) * envelope * 0.32f;
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
