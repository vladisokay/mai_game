using UnityEngine;

namespace MaiGame
{
    public sealed class GameAudioController : MonoBehaviour
    {
        [Header("Sources")]
        [SerializeField] private AudioSource playerSource;
        [SerializeField] private AudioSource uiSource;

        private AudioClip primaryFireClip;
        private AudioClip impactClip;
        private AudioClip jumpClip;
        private AudioClip playerHurtClip;
        private AudioClip playerDeathClip;
        private AudioClip enemyHitClip;
        private AudioClip enemyDeathClip;
        private AudioClip enemyAttackClip;
        private AudioClip waveStartClip;
        private AudioClip pauseClip;

        public static GameAudioController Instance { get; private set; }

        private void Awake()
        {
            Instance = this;

            if (playerSource == null)
            {
                playerSource = EnsureSource("PlayerSfxSource");
            }

            if (uiSource == null)
            {
                uiSource = EnsureSource("UiSfxSource");
            }

            ConfigureSource(playerSource, 0f, 1f);
            ConfigureSource(uiSource, 0f, 0.8f);

            BuildClips();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void PlayPrimaryFire(float speed01)
        {
            PlayLocal(playerSource, primaryFireClip, Mathf.Lerp(0.55f, 0.85f, speed01), Mathf.Lerp(0.98f, 1.08f, speed01));
        }

        public void PlayImpact(float speed01)
        {
            PlayLocal(playerSource, impactClip, Mathf.Lerp(0.7f, 1f, speed01), Mathf.Lerp(0.9f, 1.02f, speed01));
        }

        public void PlayJump()
        {
            PlayLocal(playerSource, jumpClip, 0.42f, 1.08f);
        }

        public void PlayPlayerHurt(float health01)
        {
            PlayLocal(playerSource, playerHurtClip, Mathf.Lerp(0.82f, 0.48f, Mathf.Clamp01(health01)), 1f);
        }

        public void PlayPlayerDeath()
        {
            PlayLocal(playerSource, playerDeathClip, 0.95f, 0.9f);
        }

        public void PlayEnemyHit(Vector3 worldPosition, float intensity01)
        {
            PlayWorld(enemyHitClip, worldPosition, Mathf.Lerp(0.35f, 0.75f, Mathf.Clamp01(intensity01)), 1f);
        }

        public void PlayEnemyDeath(Vector3 worldPosition)
        {
            PlayWorld(enemyDeathClip, worldPosition, 0.82f, 0.92f);
        }

        public void PlayEnemyAttack(Vector3 worldPosition)
        {
            PlayWorld(enemyAttackClip, worldPosition, 0.55f, 1f);
        }

        public void PlayWaveStart(int wave)
        {
            var wavePitch = 1f + (Mathf.Clamp(wave, 1, 6) - 1) * 0.035f;
            PlayLocal(uiSource, waveStartClip, 0.52f, wavePitch);
        }

        public void PlayPauseToggle(bool paused)
        {
            PlayLocal(uiSource, pauseClip, paused ? 0.44f : 0.36f, paused ? 0.82f : 1.08f);
        }

        private void BuildClips()
        {
            primaryFireClip = CreateToneClip("PrimaryFire", 0.11f, 720f, 220f, Waveform.Saw);
            impactClip = CreateToneClip("Impact", 0.16f, 180f, 70f, Waveform.Square);
            jumpClip = CreateToneClip("Jump", 0.08f, 420f, 620f, Waveform.Sine);
            playerHurtClip = CreateToneClip("PlayerHurt", 0.12f, 210f, 150f, Waveform.Square);
            playerDeathClip = CreateNoiseClip("PlayerDeath", 0.42f, 0.28f, 0.08f);
            enemyHitClip = CreateToneClip("EnemyHit", 0.09f, 160f, 110f, Waveform.Square);
            enemyDeathClip = CreateNoiseClip("EnemyDeath", 0.25f, 0.22f, 0.04f);
            enemyAttackClip = CreateToneClip("EnemyAttack", 0.1f, 250f, 170f, Waveform.Saw);
            waveStartClip = CreateToneClip("WaveStart", 0.18f, 420f, 690f, Waveform.Sine);
            pauseClip = CreateToneClip("Pause", 0.09f, 510f, 350f, Waveform.Sine);
        }

        private AudioSource EnsureSource(string name)
        {
            var child = transform.Find(name);
            GameObject sourceObject;
            if (child != null)
            {
                sourceObject = child.gameObject;
            }
            else
            {
                sourceObject = new GameObject(name);
                sourceObject.transform.SetParent(transform, false);
            }

            var source = sourceObject.GetComponent<AudioSource>();
            if (source == null)
            {
                source = sourceObject.AddComponent<AudioSource>();
            }

            return source;
        }

        private static void ConfigureSource(AudioSource source, float spatialBlend, float volume)
        {
            if (source == null)
            {
                return;
            }

            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = spatialBlend;
            source.volume = volume;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 2f;
            source.maxDistance = 18f;
        }

        private static void PlayLocal(AudioSource source, AudioClip clip, float volume, float pitch)
        {
            if (source == null || clip == null)
            {
                return;
            }

            source.pitch = pitch;
            source.PlayOneShot(clip, volume);
        }

        private static void PlayWorld(AudioClip clip, Vector3 position, float volume, float pitch)
        {
            if (clip == null)
            {
                return;
            }

            var temp = new GameObject($"OneShot_{clip.name}");
            temp.transform.position = position;

            var source = temp.AddComponent<AudioSource>();
            ConfigureSource(source, 1f, 1f);
            source.pitch = pitch;
            source.clip = clip;
            source.PlayOneShot(clip, volume);

            Destroy(temp, clip.length + 0.15f);
        }

        private static AudioClip CreateToneClip(string clipName, float duration, float startFrequency, float endFrequency, Waveform waveform)
        {
            const int sampleRate = 44100;
            var sampleCount = Mathf.CeilToInt(duration * sampleRate);
            var samples = new float[sampleCount];
            var phase = 0f;

            for (var i = 0; i < sampleCount; i++)
            {
                var progress = sampleCount <= 1 ? 1f : (float)i / (sampleCount - 1);
                var frequency = Mathf.Lerp(startFrequency, endFrequency, progress);
                phase += frequency / sampleRate;
                var value = SampleWave(phase, waveform) * EvaluateEnvelope(progress);
                samples[i] = value * 0.7f;
            }

            var clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateNoiseClip(string clipName, float duration, float startAmplitude, float endAmplitude)
        {
            const int sampleRate = 44100;
            var sampleCount = Mathf.CeilToInt(duration * sampleRate);
            var samples = new float[sampleCount];
            var seed = clipName.GetHashCode();

            for (var i = 0; i < sampleCount; i++)
            {
                var progress = sampleCount <= 1 ? 1f : (float)i / (sampleCount - 1);
                seed = (seed * 1103515245) + 12345;
                var random = ((seed >> 16) & 0x7fff) / 16384f - 1f;
                var amplitude = Mathf.Lerp(startAmplitude, endAmplitude, progress) * EvaluateEnvelope(progress);
                samples[i] = random * amplitude;
            }

            var clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static float EvaluateEnvelope(float progress)
        {
            if (progress < 0.08f)
            {
                return progress / 0.08f;
            }

            return 1f - Mathf.Pow(progress, 1.35f);
        }

        private static float SampleWave(float phase, Waveform waveform)
        {
            var cycle = phase - Mathf.Floor(phase);

            return waveform switch
            {
                Waveform.Sine => Mathf.Sin(cycle * Mathf.PI * 2f),
                Waveform.Square => cycle < 0.5f ? 1f : -1f,
                Waveform.Saw => (cycle * 2f) - 1f,
                _ => 0f
            };
        }

        private enum Waveform
        {
            Sine,
            Square,
            Saw
        }
    }
}

