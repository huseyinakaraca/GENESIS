using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Genesis
{
    public sealed partial class GenesisBattle
    {
        public enum SfxEvent
        {
            UiClick = 0,
            Attack = 1,
            Kill = 2,
            Evolve = 3,
            Fusion = 4,
            ShieldForm = 5,
            ShieldBreak = 6,
            MiniBossWarn = 7,
            BossRoar = 8,
            BioPulse = 9,
            ChronoSpore = 10,
            CoreShield = 11,
            Overgrowth = 12,
            Recycle = 13,
            Victory = 14,
            Defeat = 15,
            Achievement = 16,
            Denied = 17,
            Merge = 18,
            DnaGain = 19,
            CoreDamage = 20,
            WaveClear = 21,
            MenuTransition = 22
        }

        [Header("Audio mix & tuning")]
        [SerializeField, Range(0f, 1.5f)] float masterSfxVolume = 1f;
        [SerializeField, Range(0f, 1.5f)] float attackVolumeScale = 1f;
        [SerializeField, Range(0f, 1.5f)] float uiVolumeScale = 1f;
        [SerializeField, Range(0f, 1.5f)] float eventVolumeScale = 1f;
        [SerializeField, Range(0f, 0.2f)] float attackPitchVariation = 0.065f;
        [SerializeField, Range(1, 8)] int maxSimultaneousAttacks = 4;
        [SerializeField, Range(0f, 1f)] float abyssalAmbienceVolume = 0.34f;
        [SerializeField, Range(0f, 1f)] float volcanicAmbienceVolume = 0.30f;
        [SerializeField, Range(0f, 1f)] float crystalAmbienceVolume = 0.32f;
        [SerializeField, Range(0.75f, 1.25f)] float ambiencePitchScale = 1f;

        const int AudioSampleRate = 22050;
        const int SpeciesSfxCount = 6;
        const int HybridSfxCount = 6;
        const int BiomeAmbienceCount = 3;
        const int EventSfxCount = 23;

        AudioClip[] biomeAmbienceClips;
        Task<float[]>[] pendingAmbienceTasks;
        static readonly string[] BiomeAmbienceNames = { "Ambience_Abyssal", "Ambience_Volcanic", "Ambience_Crystal" };
        AudioClip[] speciesAttackClips;
        AudioClip[] hybridAttackClips;
        AudioClip[] miniBossEntranceClips;
        AudioClip[] finalBossEntranceClips;
        AudioClip[] eventSfxClips;
        float[] lastSpeciesSfxAt;
        float[] lastHybridSfxAt;
        float[] lastEventSfxAt;
        float lastBossEntranceSfxAt = -10f;
        AudioSource sfxSource;
        AudioSource[] attackVoices;
        float[] recentAttackTimes;
        int recentAttackCursor;
        int attackVoiceCursor;
        int attackPitchStep;
        float lastGlobalAttackAt = -10f;
        float ambienceDuckTimer;
        float ambienceDuckLevel = 1f;
        static readonly float[] AttackPitchPattern = { 0f, 0.55f, -0.45f, 0.95f, -0.85f };
        int currentAmbienceBiome = -1;
        bool upgrade2AudioBuilt;

        public void BuildUpgrade2Audio()
        {
            if (upgrade2AudioBuilt) return;
            upgrade2AudioBuilt = true;

            if (!sfxSource)
            {
                sfxSource = audioSource ? audioSource : gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
            }
            if (attackVoices == null)
            {
                attackVoices = new AudioSource[4];
                for (int i = 0; i < attackVoices.Length; i++)
                {
                    var vs = gameObject.AddComponent<AudioSource>();
                    vs.playOnAwake = false;
                    vs.loop = false;
                    attackVoices[i] = vs;
                }
            }
            if (recentAttackTimes == null)
            {
                recentAttackTimes = new float[12];
                for (int i = 0; i < recentAttackTimes.Length; i++) recentAttackTimes[i] = -10f;
            }

            lastSpeciesSfxAt = new float[SpeciesSfxCount];
            lastHybridSfxAt = new float[HybridSfxCount];
            lastEventSfxAt = new float[EventSfxCount];
            for (int i = 0; i < lastSpeciesSfxAt.Length; i++) lastSpeciesSfxAt[i] = -10f;
            for (int i = 0; i < lastHybridSfxAt.Length; i++) lastHybridSfxAt[i] = -10f;
            for (int i = 0; i < lastEventSfxAt.Length; i++) lastEventSfxAt[i] = -10f;

            // Lazily synthesized per biome (off main thread during gameplay)
            biomeAmbienceClips = new AudioClip[BiomeAmbienceCount];
            pendingAmbienceTasks = new Task<float[]>[BiomeAmbienceCount];

            // 6 distinct species attack tones
            speciesAttackClips = new AudioClip[SpeciesSfxCount];
            speciesAttackClips[0] = SynthAttackTesla();     // Silyum
            speciesAttackClips[1] = SynthAttackSpore();     // Spor Zırhı
            speciesAttackClips[2] = SynthAttackFrost();     // Vesper
            speciesAttackClips[3] = SynthAttackVenom();     // Venom
            speciesAttackClips[4] = SynthAttackBurst();     // Burst
            speciesAttackClips[5] = SynthAttackGuardian();  // Guardian

            // 6 unique hybrid attack tones
            hybridAttackClips = new AudioClip[HybridSfxCount];
            hybridAttackClips[0] = SynthHybridAtkMira();      // Spor + Vesper
            hybridAttackClips[1] = SynthHybridAtkLumen();     // Silyum + Vesper
            hybridAttackClips[2] = SynthHybridAtkAster();     // Silyum + Spor
            hybridAttackClips[3] = SynthHybridAtkBioShield(); // Venom + Guardian
            hybridAttackClips[4] = SynthHybridAtkFrostBomb(); // Vesper + Burst
            hybridAttackClips[5] = SynthHybridAtkLifeSeed();  // Spor + Guardian

            // 3 biome-specific mini-boss & 3 final boss entrance SFX
            miniBossEntranceClips = new AudioClip[BiomeAmbienceCount];
            miniBossEntranceClips[0] = SynthMiniBossAbyss();
            miniBossEntranceClips[1] = SynthMiniBossVolcanic();
            miniBossEntranceClips[2] = SynthMiniBossCrystal();

            finalBossEntranceClips = new AudioClip[BiomeAmbienceCount];
            finalBossEntranceClips[0] = SynthFinalBossAbyss();
            finalBossEntranceClips[1] = SynthFinalBossVolcanic();
            finalBossEntranceClips[2] = SynthFinalBossCrystal();

            // Event SFX bank (total procedural clips: 3 ambience + 6 attack + 15 event = 24, covering all 18 required SFX + Kill)
            eventSfxClips = new AudioClip[EventSfxCount];
            eventSfxClips[(int)SfxEvent.UiClick]      = SynthUiClick();
            eventSfxClips[(int)SfxEvent.Attack]       = speciesAttackClips[0];
            eventSfxClips[(int)SfxEvent.Kill]         = SynthKillTick();
            eventSfxClips[(int)SfxEvent.Evolve]       = SynthEvolution();
            eventSfxClips[(int)SfxEvent.Fusion]       = SynthHybridFusion();
            eventSfxClips[(int)SfxEvent.ShieldForm]   = SynthShieldForm();
            eventSfxClips[(int)SfxEvent.ShieldBreak]  = SynthShieldBreak();
            // MiniBossWarn & BossRoar route to biome-specific entrance clips in PlaySfx()
            eventSfxClips[(int)SfxEvent.BioPulse]     = SynthAbilityBioPulse();
            eventSfxClips[(int)SfxEvent.ChronoSpore]  = SynthAbilityChronoSpore();
            eventSfxClips[(int)SfxEvent.CoreShield]   = SynthAbilityCoreShield();
            eventSfxClips[(int)SfxEvent.Overgrowth]   = SynthAbilityOvergrowth();
            eventSfxClips[(int)SfxEvent.Recycle]      = SynthRecycleDissolve();
            eventSfxClips[(int)SfxEvent.Victory]      = SynthVictory();
            eventSfxClips[(int)SfxEvent.Defeat]       = SynthDefeat();
            eventSfxClips[(int)SfxEvent.Achievement]  = SynthAchievementChime();
            eventSfxClips[(int)SfxEvent.Denied]       = SynthDenied();
            eventSfxClips[(int)SfxEvent.Merge]        = SynthMerge();
            eventSfxClips[(int)SfxEvent.DnaGain]      = SynthDnaGain();
            eventSfxClips[(int)SfxEvent.CoreDamage]   = SynthCoreDamage();
            eventSfxClips[(int)SfxEvent.WaveClear]      = SynthWaveClear();
            eventSfxClips[(int)SfxEvent.MenuTransition] = SynthMenuTransition();

            ApplyBiomeAmbience(region);
        }

        void ClearPendingAmbienceTasks()
        {
            if (pendingAmbienceTasks == null) return;
            for (int i = 0; i < pendingAmbienceTasks.Length; i++)
                pendingAmbienceTasks[i] = null;
        }

        bool FinalizePendingAmbience(int idx)
        {
            if (pendingAmbienceTasks == null || biomeAmbienceClips == null || idx < 0 || idx >= BiomeAmbienceCount)
                return false;
            var task = pendingAmbienceTasks[idx];
            if (task == null || !task.IsCompleted) return false;
            pendingAmbienceTasks[idx] = null;
            if (task.IsFaulted || task.IsCanceled || task.Result == null) return false;
            var clip = MakeClip(BiomeAmbienceNames[idx], task.Result);
            biomeAmbienceClips[idx] = clip;
            if (ambience && currentAmbienceBiome == idx)
            {
                ambience.clip = clip;
                ambience.loop = true;
                float baseAmbVol = idx == 1 ? volcanicAmbienceVolume : idx == 2 ? crystalAmbienceVolume : abyssalAmbienceVolume;
                ambience.volume = baseAmbVol * ambienceDuckLevel;
                ambience.pitch = ambiencePitchScale;
                if (save != null && !save.muteMusic && !ambience.isPlaying)
                    ambience.Play();
            }
            return true;
        }

        void RequestBiomeAmbience(int idx)
        {
            if (biomeAmbienceClips == null || idx < 0 || idx >= BiomeAmbienceCount) return;
            if (biomeAmbienceClips[idx]) return;
            if (pendingAmbienceTasks == null) pendingAmbienceTasks = new Task<float[]>[BiomeAmbienceCount];
            if (pendingAmbienceTasks[idx] != null)
            {
                FinalizePendingAmbience(idx);
                return;
            }
            if (testing)
            {
                biomeAmbienceClips[idx] = MakeClip(BiomeAmbienceNames[idx], BuildBiomeAmbienceSamples(idx));
                return;
            }
            int captured = idx;
            pendingAmbienceTasks[idx] = Task.Run(() => BuildBiomeAmbienceSamples(captured));
        }

        public void ApplyBiomeAmbience(int biomeRegion)
        {
            if (!upgrade2AudioBuilt) BuildUpgrade2Audio();
            if (!ambience || biomeAmbienceClips == null) return;

            int idx = Mathf.Clamp(biomeRegion, 0, BiomeAmbienceCount - 1);
            currentAmbienceBiome = idx;
            float baseAmbVol = idx == 1 ? volcanicAmbienceVolume : idx == 2 ? crystalAmbienceVolume : abyssalAmbienceVolume;
            ambience.volume = baseAmbVol * ambienceDuckLevel;
            ambience.pitch = ambiencePitchScale;

            if (save != null && save.muteMusic)
            {
                if (ambience.isPlaying) ambience.Stop();
                return;
            }

            var targetClip = biomeAmbienceClips[idx];
            if (!targetClip)
            {
                if (ambience.isPlaying) ambience.Stop();
                RequestBiomeAmbience(idx);
                targetClip = biomeAmbienceClips[idx];
                if (!targetClip) return;
            }

            if (ambience.clip != targetClip)
            {
                ambience.clip = targetClip;
                ambience.loop = true;
            }
            if (!ambience.isPlaying) ambience.Play();
        }

        public void SyncMusicMute()
        {
            if (!ambience || save == null) return;
            if (save.muteMusic)
            {
                if (ambience.isPlaying) ambience.Stop();
            }
            else
            {
                ApplyBiomeAmbience(region);
            }
        }

        public void PlayUnitAttackSfx(int speciesType, int hybridId)
        {
            if (hybridId < 0 || hybridId >= HybridSfxCount)
            {
                PlayAttackSfx(speciesType);
                return;
            }
            if (testing || save == null || !save.sound) return;
            if (!upgrade2AudioBuilt) BuildUpgrade2Audio();
            if (hybridAttackClips == null) return;

            if (visualTime - lastHybridSfxAt[hybridId] < 0.085f) return;
            lastHybridSfxAt[hybridId] = visualTime;

            var clip = hybridAttackClips[hybridId];
            if (clip) PlayPooledAttackClip(clip, hybridId == 4 ? 0.25f : 0.21f);
        }

        public void PlayAttackSfx(int speciesType)
        {
            if (testing || save == null || !save.sound) return;
            if (!upgrade2AudioBuilt) BuildUpgrade2Audio();
            if (speciesAttackClips == null) return;

            int idx = Mathf.Clamp(speciesType, 0, SpeciesSfxCount - 1);
            if (visualTime - lastSpeciesSfxAt[idx] < 0.085f) return;
            lastSpeciesSfxAt[idx] = visualTime;

            var clip = speciesAttackClips[idx];
            if (clip) PlayPooledAttackClip(clip, idx == 4 ? 0.24f : 0.19f);
        }

        void PlayPooledAttackClip(AudioClip clip, float baseVol)
        {
            if (!clip || attackVoices == null || recentAttackTimes == null) return;
            if (visualTime - lastGlobalAttackAt < 0.032f) return;

            int recent = 0;
            for (int i = 0; i < recentAttackTimes.Length; i++)
                if (visualTime - recentAttackTimes[i] < 0.24f) recent++;

            if (recent >= Mathf.Clamp(maxSimultaneousAttacks, 1, 8)) return;

            lastGlobalAttackAt = visualTime;
            recentAttackTimes[recentAttackCursor] = visualTime;
            recentAttackCursor = (recentAttackCursor + 1) % recentAttackTimes.Length;

            float atten = 1f / Mathf.Sqrt(1f + recent * 0.65f);
            float pitchOffset = AttackPitchPattern[attackPitchStep % AttackPitchPattern.Length] * attackPitchVariation;
            attackPitchStep++;

            var voice = attackVoices[attackVoiceCursor];
            attackVoiceCursor = (attackVoiceCursor + 1) % attackVoices.Length;
            voice.pitch = Mathf.Clamp(1f + pitchOffset, 0.7f, 1.35f);
            voice.volume = Mathf.Clamp01(baseVol * atten * attackVolumeScale * masterSfxVolume);
            voice.clip = clip;
            voice.Play();
        }

        public void TickAudio(float unscaledDt)
        {
            if (!upgrade2AudioBuilt || !ambience) return;
            if (currentAmbienceBiome >= 0 && biomeAmbienceClips != null && !biomeAmbienceClips[currentAmbienceBiome])
                FinalizePendingAmbience(currentAmbienceBiome);
            if (ambienceDuckTimer > 0f)
            {
                ambienceDuckTimer = Mathf.Max(0f, ambienceDuckTimer - unscaledDt);
                ambienceDuckLevel = Mathf.MoveTowards(ambienceDuckLevel, 0.42f, unscaledDt * 4.5f);
            }
            else if (ambienceDuckLevel < 0.999f)
            {
                ambienceDuckLevel = Mathf.MoveTowards(ambienceDuckLevel, 1f, unscaledDt * 0.85f);
            }
            int idx = Mathf.Clamp(currentAmbienceBiome < 0 ? region : currentAmbienceBiome, 0, BiomeAmbienceCount - 1);
            float targetVol = idx == 1 ? volcanicAmbienceVolume : idx == 2 ? crystalAmbienceVolume : abyssalAmbienceVolume;
            ambience.volume = targetVol * ambienceDuckLevel;
            if (!Mathf.Approximately(ambience.pitch, ambiencePitchScale)) ambience.pitch = ambiencePitchScale;
        }

        void OnValidate()
        {
            maxSimultaneousAttacks = Mathf.Clamp(maxSimultaneousAttacks, 1, 8);
            if (Application.isPlaying && upgrade2AudioBuilt && ambience)
            {
                int idx = Mathf.Clamp(currentAmbienceBiome < 0 ? region : currentAmbienceBiome, 0, BiomeAmbienceCount - 1);
                float targetVol = idx == 1 ? volcanicAmbienceVolume : idx == 2 ? crystalAmbienceVolume : abyssalAmbienceVolume;
                ambience.volume = targetVol * ambienceDuckLevel;
                ambience.pitch = ambiencePitchScale;
            }
        }

        public void PlayBossEntranceSfx(int biomeRegion, bool isFinalBoss)
        {
            if (testing || save == null || !save.sound) return;
            if (!upgrade2AudioBuilt) BuildUpgrade2Audio();
            if (!sfxSource) return;
            if (visualTime - lastBossEntranceSfxAt < 0.25f) return;
            lastBossEntranceSfxAt = visualTime;
            ambienceDuckTimer = isFinalBoss ? 1.8f : 1.1f;

            int idx = Mathf.Clamp(biomeRegion, 0, BiomeAmbienceCount - 1);
            var bank = isFinalBoss ? finalBossEntranceClips : miniBossEntranceClips;
            if (bank == null || idx >= bank.Length || !bank[idx]) return;
            sfxSource.PlayOneShot(bank[idx], Mathf.Clamp01((isFinalBoss ? 0.78f : 0.60f) * eventVolumeScale * masterSfxVolume));
        }

        public void PlaySfx(SfxEvent ev)
        {
            if (testing || save == null || !save.sound) return;
            if (!upgrade2AudioBuilt) BuildUpgrade2Audio();
            if (!sfxSource || eventSfxClips == null) return;

            int idx = (int)ev;
            if (idx < 0 || idx >= EventSfxCount) return;

            float minGap = ev == SfxEvent.Kill ? 0.06f
                : ev == SfxEvent.DnaGain ? 0.075f
                : ev == SfxEvent.Attack ? 0.085f
                : ev == SfxEvent.UiClick ? 0.045f
                : ev == SfxEvent.MenuTransition ? 0.14f
                : ev == SfxEvent.ShieldForm || ev == SfxEvent.ShieldBreak ? 0.12f
                : 0.10f;

            if (visualTime - lastEventSfxAt[idx] < minGap) return;
            lastEventSfxAt[idx] = visualTime;

            if (ev == SfxEvent.MiniBossWarn || ev == SfxEvent.BossRoar)
            {
                PlayBossEntranceSfx(region, ev == SfxEvent.BossRoar);
                return;
            }

            var clip = eventSfxClips[idx];
            if (!clip) return;

            float vol;
            switch (ev)
            {
                case SfxEvent.UiClick: vol = 0.34f; break;
                case SfxEvent.MenuTransition: vol = 0.28f; break;
                case SfxEvent.Attack: vol = 0.19f; break;
                case SfxEvent.Kill: vol = 0.24f; break;
                case SfxEvent.DnaGain: vol = 0.22f; break;
                case SfxEvent.Merge: vol = 0.56f; break;
                case SfxEvent.WaveClear: vol = 0.60f; break;
                case SfxEvent.CoreDamage: vol = 0.62f; break;
                case SfxEvent.Victory:
                case SfxEvent.Defeat: ambienceDuckTimer = 2.0f; vol = 0.72f; break;
                case SfxEvent.BossRoar: vol = 0.72f; break;
                case SfxEvent.Achievement:
                case SfxEvent.Fusion:
                case SfxEvent.Evolve: vol = 0.62f; break;
                case SfxEvent.MiniBossWarn: vol = 0.58f; break;
                default: vol = 0.52f; break;
            }
            bool isUi = ev == SfxEvent.UiClick || ev == SfxEvent.MenuTransition || ev == SfxEvent.Denied;
            float groupScale = isUi ? uiVolumeScale : (ev == SfxEvent.Attack ? attackVolumeScale : eventVolumeScale);
            sfxSource.PlayOneShot(clip, Mathf.Clamp01(vol * groupScale * masterSfxVolume));
#if UNITY_ANDROID || UNITY_IOS
            if (save.haptic && !Application.isEditor &&
                (ev == SfxEvent.CoreDamage || ev == SfxEvent.Evolve || ev == SfxEvent.Fusion || ev == SfxEvent.Victory || ev == SfxEvent.Defeat))
                Handheld.Vibrate();
#endif
        }

        // ---- Procedural Clip Builders (Seamless loops + crisp SFX, zero allocations at runtime) ----

        static AudioClip MakeClip(string name, float[] samples)
        {
            float peak = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float a = Mathf.Abs(samples[i]);
                if (a > peak) peak = a;
            }
            if (peak > 0.96f)
            {
                float scale = 0.92f / peak;
                for (int i = 0; i < samples.Length; i++) samples[i] *= scale;
            }
            var clip = AudioClip.Create(name, samples.Length, 1, AudioSampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static float PseudoNoise(int index)
        {
            unchecked
            {
                uint n = (uint)(index * 747796405 + 2891336453u);
                n = ((n >> (int)((n >> 28) + 4)) ^ n) * 277803737u;
                n = (n >> 22) ^ n;
                return (n & 0xFFFF) / 32767.5f - 1f;
            }
        }

        static void ApplyLoopCrossfade(float[] d, int fadeSamples = 2048)
        {
            int len = d.Length;
            int f = Mathf.Min(fadeSamples, len / 8);
            for (int i = 0; i < f; i++)
            {
                float w = (float)i / f;
                float a = d[i];
                float b = d[len - f + i];
                d[i] = Mathf.Lerp(b, a, w);
            }
        }

        // Thread-safe pure C# biome ambience synthesizer (zero UnityEngine calls, no Mathf.Pow)
        static float[] BuildBiomeAmbienceSamples(int idx)
        {
            const int len = AudioSampleRate * 8;
            const double twoPi = Math.PI * 2.0;
            var d = new float[len];

            if (idx == 1)
            {
                // Biome 1: Warm subterranean magma rumble + tectonic pulse + ember crackle (8s seamless loop)
                double lp = 0.0, prev = 0.0;
                for (int i = 0; i < len; i++)
                {
                    double t = (double)i / AudioSampleRate;
                    double pBase = 0.5 + 0.5 * Math.Sin(twoPi * t / 2.0);
                    double pulse = 0.62 + 0.38 * (pBase * Math.Sqrt(pBase));
                    double rumble = Math.Sin(twoPi * 44.0 * t) * 0.14 + Math.Sin(twoPi * 66.0 * t) * 0.09;
                    double fifth = Math.Sin(twoPi * 88.0 * t + 0.55 * Math.Sin(twoPi * t / 2.0)) * 0.06
                        + Math.Sin(twoPi * 132.0 * t) * 0.03 * (0.5 + 0.5 * Math.Cos(twoPi * t / 4.0));
                    double noise = PseudoNoise(i);
                    lp += (noise * 0.16 - lp) * 0.010;
                    double a = noise < 0.0 ? -noise : noise;
                    double a2 = a * a;
                    double a4 = a2 * a2;
                    double a8 = a4 * a4;
                    double a14 = a8 * a4 * a2;
                    double crackleGate = a14 * (noise - prev) * 0.28;
                    prev = noise;
                    double x = (rumble + fifth + lp * 0.45) * 1.15;
                    if (x > 4.0) x = 4.0; else if (x < -4.0) x = -4.0;
                    double e = Math.Exp(2.0 * x);
                    double tanh = (e - 1.0) / (e + 1.0);
                    d[i] = (float)(tanh * pulse + crackleGate);
                }
            }
            else if (idx == 2)
            {
                // Biome 2: Airy resonant crystal choir pad + delicate glass-bell shimmer (8s seamless loop)
                double[] notes = { 523.25, 659.25, 783.99, 987.77, 659.25, 587.33, 739.99, 523.25 };
                for (int i = 0; i < len; i++)
                {
                    double t = (double)i / AudioSampleRate;
                    int step = (int)t;
                    if (step >= notes.Length) step = notes.Length - 1;
                    double u = t - step;
                    double f = notes[step];
                    double env = u < 0.045 ? (u / 0.045) : Math.Exp(-(u - 0.045) * 1.75);
                    double chime = (Math.Sin(twoPi * f * u) * 0.60
                        + Math.Sin(twoPi * (f * 2.002) * u) * 0.26
                        + Math.Sin(twoPi * (f * 3.005) * u) * 0.12) * env * 0.11;
                    double choir = (Math.Sin(twoPi * 261.63 * t) * 0.036
                        + Math.Sin(twoPi * 262.13 * t) * 0.022
                        + Math.Sin(twoPi * 392.00 * t) * 0.024
                        + Math.Sin(twoPi * 493.88 * t) * 0.016)
                        * (0.72 + 0.28 * Math.Cos(twoPi * t / 8.0));
                    d[i] = (float)(chime + choir);
                }
            }
            else
            {
                // Biome 0: Deep undulating sub-oceanic organic pad + current wash (8s seamless loop)
                double lp = 0.0, lp2 = 0.0;
                for (int i = 0; i < len; i++)
                {
                    double t = (double)i / AudioSampleRate;
                    double swell = 0.68 + 0.32 * Math.Sin(twoPi * t / 8.0);
                    double sub = Math.Sin(twoPi * 55.0 * t + 0.35 * Math.Sin(twoPi * t / 4.0));
                    double detune = Math.Sin(twoPi * 82.25 * t) * 0.25 + Math.Sin(twoPi * 82.75 * t) * 0.25;
                    double pad = Math.Sin(twoPi * 110.0 * t) * 0.22
                        + Math.Sin(twoPi * 165.0 * t + 0.25 * Math.Sin(twoPi * t / 2.0)) * 0.14
                        + Math.Sin(twoPi * 220.0 * t) * 0.06 * (0.5 + 0.5 * Math.Sin(twoPi * t / 8.0 - 1.1));
                    double currentMod = 0.45 + 0.55 * Math.Sin(twoPi * t / 4.0);
                    double n = PseudoNoise(i);
                    lp += (n * 0.10 - lp) * 0.012;
                    lp2 += (lp - lp2) * 0.04;
                    d[i] = (float)((sub * 0.11 + detune * 0.09 + pad * 0.08 + lp2 * 0.55 * currentMod) * swell);
                }
            }

            int fLen = Math.Min(2048, len / 8);
            for (int i = 0; i < fLen; i++)
            {
                float w = (float)i / fLen;
                d[i] = d[len - fLen + i] * (1f - w) + d[i] * w;
            }
            return d;
        }

        static AudioClip SynthAttackTesla()
        {
            // Silyum: crisp high-voltage FM snap + brief electric crackle transient
            int n = (int)(AudioSampleRate * 0.12f);
            var d = new float[n];
            float hp = 0f, prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float u = t / 0.12f;
                float f = Mathf.Lerp(1850f, 520f, Mathf.Pow(u, 0.48f));
                float fm = Mathf.Sin(2f * Mathf.PI * 195f * t) * 420f * Mathf.Exp(-t * 32f);
                float noise = PseudoNoise(i);
                hp = noise - prev; prev = noise;
                float env = Mathf.Min(1f, t * 420f) * Mathf.Exp(-t * 32f);
                float arc = Mathf.Sin(2f * Mathf.PI * (f + fm) * t);
                float crackle = hp * 0.42f * Mathf.Exp(-t * 58f);
                d[i] = AudioMath.TanhSafe((arc * 0.68f + crackle) * 1.45f) * env * 0.24f;
            }
            return MakeClip("SFX_Atk_Tesla", d);
        }

        static AudioClip SynthAttackSpore()
        {
            // Spor Zırhı: hollow organic woody/membrane pop-thump + brief filtered spore puff
            int n = (int)(AudioSampleRate * 0.15f);
            var d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float f = t < 0.032f
                    ? Mathf.Lerp(165f, 340f, t / 0.032f)
                    : Mathf.Lerp(340f, 115f, (t - 0.032f) / 0.118f);
                float popEnv = Mathf.Min(1f, t * 280f) * Mathf.Exp(-t * 25f);
                lp += (PseudoNoise(i) - lp) * 0.14f;
                float puff = lp * Mathf.Min(1f, t * 140f) * Mathf.Exp(-t * 32f) * 0.45f;
                float body = (Mathf.Sin(2f * Mathf.PI * f * t) + 0.30f * Mathf.Sin(2f * Mathf.PI * f * 2f * t)) * popEnv;
                d[i] = (body * 0.72f + puff) * 0.30f;
            }
            return MakeClip("SFX_Atk_Spore", d);
        }

        static AudioClip SynthAttackFrost()
        {
            // Vesper: crystalline glass-ice chime triad + airy high frost whisper
            int n = (int)(AudioSampleRate * 0.20f);
            var d = new float[n];
            float prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float env = Mathf.Min(1f, t * 340f) * Mathf.Exp(-t * 17f);
                float noise = PseudoNoise(i);
                float whisper = (noise - prev) * 0.14f * Mathf.Exp(-t * 26f);
                prev = noise;
                float chime = Mathf.Sin(2f * Mathf.PI * 1318.5f * t) * 0.45f
                    + Mathf.Sin(2f * Mathf.PI * 1975.5f * t) * 0.30f
                    + Mathf.Sin(2f * Mathf.PI * 2637.0f * t) * 0.18f;
                d[i] = (chime * env + whisper) * 0.22f;
            }
            return MakeClip("SFX_Atk_Frost", d);
        }

        static AudioClip SynthAttackVenom()
        {
            // Venom: viscous acid-hiss sizzle + wet bubbling FM wobble
            int n = (int)(AudioSampleRate * 0.18f);
            var d = new float[n];
            float lp = 0f, prevLp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float env = Mathf.Min(1f, t * 180f) * Mathf.Exp(-t * 19f);
                float bubble = 355f + 85f * Mathf.Sin(2f * Mathf.PI * 28f * t) + 35f * Mathf.Sin(2f * Mathf.PI * 11f * t);
                lp += (PseudoNoise(i) - lp) * 0.26f;
                float fizz = (lp - prevLp) * 1.4f;
                prevLp = lp;
                float wet = Mathf.Sin(2f * Mathf.PI * bubble * t) * 0.56f + fizz * 0.48f;
                d[i] = AudioMath.TanhSafe(wet * 1.25f) * env * 0.24f;
            }
            return MakeClip("SFX_Atk_Venom", d);
        }

        static AudioClip SynthAttackBurst()
        {
            // Burst: deep pressurized magma-pod mortar boom + warm low-passed blast
            int n = (int)(AudioSampleRate * 0.24f);
            var d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float u = t / 0.24f;
                float f = Mathf.Lerp(185f, 44f, Mathf.Pow(u, 0.46f));
                float env = Mathf.Min(1f, t * 380f) * Mathf.Exp(-t * 14.5f);
                lp += (PseudoNoise(i) - lp) * 0.12f;
                float blast = lp * 0.55f * Mathf.Exp(-t * 22f);
                float sub = Mathf.Sin(2f * Mathf.PI * f * t) * 0.85f + Mathf.Sin(2f * Mathf.PI * f * 0.5f * t) * 0.25f;
                d[i] = AudioMath.TanhSafe((sub + blast) * 1.35f) * env * 0.34f;
            }
            return MakeClip("SFX_Atk_Burst", d);
        }

        static AudioClip SynthAttackGuardian()
        {
            // Guardian: warm resonant bio-bell barrier chord with soft attack swell
            int n = (int)(AudioSampleRate * 0.25f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float swell = Mathf.Min(1f, t * 48f);
                float env = swell * Mathf.Exp(-t * 11.5f);
                float chord = Mathf.Sin(2f * Mathf.PI * 329.63f * t) * 0.42f
                    + Mathf.Sin(2f * Mathf.PI * 493.88f * t) * 0.32f
                    + Mathf.Sin(2f * Mathf.PI * 659.25f * t) * 0.22f;
                d[i] = chord * env * 0.24f;
            }
            return MakeClip("SFX_Atk_Guardian", d);
        }

        static AudioClip SynthHybridAtkMira()
        {
            // Mira (Spor + Vesper): organic spore pop blooming into frosty crystal shimmer
            int n = (int)(AudioSampleRate * 0.20f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float popF = Mathf.Lerp(210f, 120f, Mathf.Clamp01(t / 0.09f));
                float pop = Mathf.Sin(2f * Mathf.PI * popF * t) * Mathf.Min(1f, t * 240f) * Mathf.Exp(-t * 28f) * 0.55f;
                float frost = (Mathf.Sin(2f * Mathf.PI * 1174.7f * t) * 0.42f + Mathf.Sin(2f * Mathf.PI * 1760f * t) * 0.28f)
                    * Mathf.Clamp01((t - 0.02f) * 40f) * Mathf.Exp(-t * 14f);
                d[i] = (pop + frost) * 0.26f;
            }
            return MakeClip("SFX_Hyb_Mira", d);
        }

        static AudioClip SynthHybridAtkLumen()
        {
            // Lümen (Silyum + Vesper): crisp electric arc snap + cold bell resonance
            int n = (int)(AudioSampleRate * 0.19f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float f = Mathf.Lerp(1720f, 680f, Mathf.Pow(t / 0.19f, 0.42f));
                float arc = Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Min(1f, t * 380f) * Mathf.Exp(-t * 36f) * 0.58f;
                float bell = (Mathf.Sin(2f * Mathf.PI * 1396.9f * t) * 0.40f + Mathf.Sin(2f * Mathf.PI * 2093f * t) * 0.26f)
                    * Mathf.Min(1f, t * 180f) * Mathf.Exp(-t * 14f);
                d[i] = (arc + bell) * 0.23f;
            }
            return MakeClip("SFX_Hyb_Lumen", d);
        }

        static AudioClip SynthHybridAtkAster()
        {
            // Aster (Silyum + Spor): warm spore burst + crackling plasma arc
            int n = (int)(AudioSampleRate * 0.18f);
            var d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float thump = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(320f, 115f, t / 0.18f) * t) * Mathf.Exp(-t * 20f) * 0.56f;
                float arcF = Mathf.Lerp(1480f, 460f, t / 0.18f);
                lp += (PseudoNoise(i) - lp) * 0.24f;
                float zap = (Mathf.Sin(2f * Mathf.PI * arcF * t) * 0.36f + lp * 0.32f) * Mathf.Exp(-t * 30f);
                d[i] = AudioMath.TanhSafe((thump + zap) * 1.3f) * Mathf.Min(1f, t * 320f) * 0.26f;
            }
            return MakeClip("SFX_Hyb_Aster", d);
        }

        static AudioClip SynthHybridAtkBioShield()
        {
            // BioShield (Venom + Guardian): harmonic barrier pulse layered with subtle acid sizzle
            int n = (int)(AudioSampleRate * 0.24f);
            var d = new float[n];
            float lp = 0f, prevLp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float bell = (Mathf.Sin(2f * Mathf.PI * 293.66f * t) * 0.45f + Mathf.Sin(2f * Mathf.PI * 440f * t) * 0.32f)
                    * Mathf.Min(1f, t * 55f) * Mathf.Exp(-t * 11f);
                lp += (PseudoNoise(i) - lp) * 0.24f;
                float sizzle = (lp - prevLp) * 1.1f * Mathf.Exp(-t * 22f);
                prevLp = lp;
                d[i] = (bell + sizzle * 0.32f) * 0.26f;
            }
            return MakeClip("SFX_Hyb_BioShield", d);
        }

        static AudioClip SynthHybridAtkFrostBomb()
        {
            // FrostBomb (Vesper + Burst): heavy sub-bass detonation + shattering ice-glass shards
            int n = (int)(AudioSampleRate * 0.26f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float subF = Mathf.Lerp(175f, 46f, Mathf.Pow(t / 0.26f, 0.45f));
                float boom = Mathf.Sin(2f * Mathf.PI * subF * t) * Mathf.Min(1f, t * 340f) * Mathf.Exp(-t * 13f) * 0.72f;
                float shards = (Mathf.Sin(2f * Mathf.PI * 1661f * t) * 0.28f + Mathf.Sin(2f * Mathf.PI * 2489f * t) * 0.22f
                    + PseudoNoise(i) * 0.22f * Mathf.Exp(-t * 32f)) * Mathf.Exp(-t * 16f);
                d[i] = AudioMath.TanhSafe((boom + shards) * 1.3f) * 0.30f;
            }
            return MakeClip("SFX_Hyb_FrostBomb", d);
        }

        static AudioClip SynthHybridAtkLifeSeed()
        {
            // LifeSeed (Spor + Guardian): lush ascending organic fifth-chord bloom
            int n = (int)(AudioSampleRate * 0.26f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float f = Mathf.Lerp(261.63f, 392f, Mathf.Clamp01(t / 0.14f));
                float swell = Mathf.Min(1f, t * 38f) * Mathf.Exp(-t * 9.5f);
                float chord = Mathf.Sin(2f * Mathf.PI * f * t) * 0.48f
                    + Mathf.Sin(2f * Mathf.PI * f * 1.5f * t) * 0.34f
                    + Mathf.Sin(2f * Mathf.PI * 783.99f * t) * 0.18f * Mathf.Clamp01(t * 12f);
                d[i] = chord * swell * 0.25f;
            }
            return MakeClip("SFX_Hyb_LifeSeed", d);
        }

        static AudioClip SynthUiClick()
        {
            // Tactile organic water-glass tap
            int n = (int)(AudioSampleRate * 0.075f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float env = Mathf.Min(1f, t * 520f) * Mathf.Exp(-t * 52f);
                float body = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(620f, 1080f, Mathf.Clamp01(t / 0.035f)) * t);
                float glass = Mathf.Sin(2f * Mathf.PI * 1960f * t) * 0.28f * Mathf.Exp(-t * 78f);
                d[i] = (body * 0.72f + glass) * env * 0.28f;
            }
            return MakeClip("SFX_UiClick", d);
        }

        static AudioClip SynthMenuTransition()
        {
            // Airy soft bioluminescent swell-whoosh for premium screen transitions
            int n = (int)(AudioSampleRate * 0.26f);
            var d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float u = t / 0.26f;
                float env = Mathf.Sin(Mathf.PI * u);
                lp += (PseudoNoise(i) - lp) * Mathf.Lerp(0.05f, 0.24f, u);
                float tone = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(329.63f, 659.25f, u) * t) * 0.28f;
                d[i] = (lp * 0.55f + tone) * env * 0.26f;
            }
            return MakeClip("SFX_MenuTransition", d);
        }

        static AudioClip SynthKillTick()
        {
            int n = (int)(AudioSampleRate * 0.14f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float env = Mathf.Min(1f, t * 220f) * Mathf.Exp(-t * 25f);
                d[i] = (Mathf.Sin(2f * Mathf.PI * (640f + 900f * t) * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * 1280f * t)) * env * 0.20f;
            }
            return MakeClip("SFX_Kill", d);
        }

        static AudioClip SynthEvolution()
        {
            // Organic rising DNA-helix spiral arpeggio synced with inward->outward mutation VFX
            int n = (int)(AudioSampleRate * 0.76f);
            var d = new float[n];
            float[] arp = { 293.66f, 392.00f, 493.88f, 587.33f, 783.99f };
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float sig = 0f;
                for (int k = 0; k < arp.Length; k++)
                {
                    float dt = t - k * 0.085f;
                    if (dt > 0f)
                        sig += (Mathf.Sin(2f * Mathf.PI * arp[k] * dt) + 0.32f * Mathf.Sin(2f * Mathf.PI * arp[k] * 2f * dt))
                            * Mathf.Min(1f, dt * 80f) * Mathf.Exp(-dt * 4.4f) * 0.20f;
                }
                float subBloom = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(146.8f, 293.7f, Mathf.Clamp01(t / 0.55f)) * t)
                    * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.76f)) * 0.14f;
                d[i] = sig + subBloom;
            }
            return MakeClip("SFX_Evolution", d);
        }

        static AudioClip SynthHybridFusion()
        {
            // Dual-tone helix convergence (0.22s) blooming into radiant harmonic shimmer
            int n = (int)(AudioSampleRate * 0.90f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float u = t / 0.90f;
                float rise = Mathf.Lerp(220f, 659.25f, Mathf.Clamp01(t / 0.32f));
                float fall = Mathf.Lerp(880f, 659.25f, Mathf.Clamp01(t / 0.32f));
                float converge = (Mathf.Sin(2f * Mathf.PI * rise * t) + Mathf.Sin(2f * Mathf.PI * fall * t))
                    * 0.16f * Mathf.Exp(-t * 3.8f);
                float bloomT = Mathf.Max(0f, t - 0.18f);
                float bloom = bloomT > 0f
                    ? (Mathf.Sin(2f * Mathf.PI * 523.25f * bloomT) * 0.32f
                        + Mathf.Sin(2f * Mathf.PI * 783.99f * bloomT) * 0.28f
                        + Mathf.Sin(2f * Mathf.PI * 1046.5f * bloomT) * 0.22f
                        + Mathf.Sin(2f * Mathf.PI * 1318.5f * bloomT) * 0.14f)
                        * Mathf.Min(1f, bloomT * 35f) * Mathf.Exp(-bloomT * 3.2f) * 0.42f
                    : 0f;
                d[i] = (converge + bloom) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u));
            }
            return MakeClip("SFX_HybridFusion", d);
        }

        static AudioClip SynthShieldForm()
        {
            int n = (int)(AudioSampleRate * 0.42f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float env = Mathf.Min(1f, t * 40f) * Mathf.Exp(-t * 6.5f);
                float f = Mathf.Lerp(280f, 560f, Mathf.Clamp01(t / 0.22f));
                d[i] = (Mathf.Sin(2f * Mathf.PI * f * t) + 0.4f * Mathf.Sin(2f * Mathf.PI * f * 1.5f * t)) * env * 0.24f;
            }
            return MakeClip("SFX_ShieldForm", d);
        }

        static AudioClip SynthShieldBreak()
        {
            int n = (int)(AudioSampleRate * 0.42f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float env = Mathf.Min(1f, t * 180f) * Mathf.Exp(-t * 9.5f);
                float shards = Mathf.Sin(2f * Mathf.PI * 1420f * t) * 0.25f + Mathf.Sin(2f * Mathf.PI * 1980f * t) * 0.2f + PseudoNoise(i) * 0.55f * Mathf.Exp(-t * 16f);
                d[i] = shards * env * 0.28f;
            }
            return MakeClip("SFX_ShieldBreak", d);
        }

        static AudioClip SynthMiniBossAbyss()
        {
            // Deep underwater sonar double-pulse warning
            int n = (int)(AudioSampleRate * 0.78f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float s1 = t < 0.36f ? Mathf.Sin(2f * Mathf.PI * 196f * t) * Mathf.Min(1f, t * 90f) * Mathf.Exp(-t * 7.5f) : 0f;
                float t2 = t - 0.32f;
                float s2 = t2 > 0f ? Mathf.Sin(2f * Mathf.PI * 246.94f * t2) * Mathf.Min(1f, t2 * 90f) * Mathf.Exp(-t2 * 6.5f) : 0f;
                float sub = Mathf.Sin(2f * Mathf.PI * 65.4f * t) * Mathf.Exp(-t * 2.8f) * 0.35f;
                d[i] = ((s1 + s2) * 0.55f + sub) * 0.36f;
            }
            return MakeClip("SFX_MiniBoss_Abyss", d);
        }

        static AudioClip SynthMiniBossVolcanic()
        {
            // Pressurized magma double-horn warning
            int n = (int)(AudioSampleRate * 0.76f);
            var d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float gate = t < 0.28f ? 1f : (t > 0.35f ? 1f : 0f);
                float f = t < 0.32f ? 146.83f : 174.61f;
                float env = Mathf.Min(1f, t * 45f) * Mathf.Exp(-t * 2.3f) * gate;
                lp += (PseudoNoise(i) - lp) * 0.08f;
                float horn = AudioMath.TanhSafe((Mathf.Sin(2f * Mathf.PI * f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * f * 1.5f * t)) * 1.7f);
                d[i] = (horn * 0.55f + lp * 0.38f) * env * 0.36f;
            }
            return MakeClip("SFX_MiniBoss_Volcanic", d);
        }

        static AudioClip SynthMiniBossCrystal()
        {
            // Resonant crystalline prism-shatter alarm
            int n = (int)(AudioSampleRate * 0.74f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float env1 = t < 0.28f ? Mathf.Min(1f, t * 220f) * Mathf.Exp(-t * 8f) : 0f;
                float t2 = t - 0.24f;
                float env2 = t2 > 0f ? Mathf.Min(1f, t2 * 220f) * Mathf.Exp(-t2 * 6f) : 0f;
                float c1 = (Mathf.Sin(2f * Mathf.PI * 880f * t) + 0.45f * Mathf.Sin(2f * Mathf.PI * 1318.5f * t)) * env1;
                float c2 = t2 > 0f ? (Mathf.Sin(2f * Mathf.PI * 1046.5f * t2) + 0.5f * Mathf.Sin(2f * Mathf.PI * 1568f * t2)) * env2 : 0f;
                d[i] = (c1 + c2 * 1.1f) * 0.28f;
            }
            return MakeClip("SFX_MiniBoss_Crystal", d);
        }

        static AudioClip SynthFinalBossAbyss()
        {
            // Abyssal Leviathan: massive deep ocean horn + sub plunge
            int n = (int)(AudioSampleRate * 1.35f);
            var d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float env = Mathf.Min(1f, t * 10f) * Mathf.Exp(-t * 1.65f);
                float f = Mathf.Lerp(98f, 41.2f, Mathf.Pow(t / 1.35f, 0.7f)) + 3.5f * Mathf.Sin(2f * Mathf.PI * 6f * t);
                lp += (PseudoNoise(i) - lp) * 0.055f;
                float horn = AudioMath.TanhSafe((Mathf.Sin(2f * Mathf.PI * f * t) + 0.48f * Mathf.Sin(2f * Mathf.PI * f * 1.5f * t) + 0.24f * Mathf.Sin(2f * Mathf.PI * f * 2f * t)) * 1.9f);
                d[i] = (horn * 0.65f + lp * 0.45f) * env * 0.42f;
            }
            return MakeClip("SFX_Boss_Abyss", d);
        }

        static AudioClip SynthFinalBossVolcanic()
        {
            // Volcanic Titan: seismic magma roar + warm overdrive
            int n = (int)(AudioSampleRate * 1.30f);
            var d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float env = Mathf.Min(1f, t * 18f) * Mathf.Exp(-t * 1.75f);
                float f = Mathf.Lerp(130.8f, 49f, t / 1.30f) + 9f * Mathf.Sin(2f * Mathf.PI * 18f * t);
                lp += (PseudoNoise(i) - lp) * 0.11f;
                float roar = AudioMath.TanhSafe((Mathf.Sin(2f * Mathf.PI * f * t) * 0.75f + Mathf.Sin(2f * Mathf.PI * f * 1.498f * t) * 0.42f + lp * 0.85f) * 2.0f);
                d[i] = roar * env * 0.42f;
            }
            return MakeClip("SFX_Boss_Volcanic", d);
        }

        static AudioClip SynthFinalBossCrystal()
        {
            // Crystal Sovereign: resonant harmonic shatter + deep sub boom
            int n = (int)(AudioSampleRate * 1.35f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(110f, 43.65f, Mathf.Pow(t / 1.35f, 0.55f)) * t) * Mathf.Exp(-t * 2.0f) * 0.55f;
                float glass = (Mathf.Sin(2f * Mathf.PI * 523.25f * t) * 0.30f
                    + Mathf.Sin(2f * Mathf.PI * 783.99f * t) * 0.28f
                    + Mathf.Sin(2f * Mathf.PI * 1244.5f * t) * 0.24f
                    + Mathf.Sin(2f * Mathf.PI * 1864.6f * t) * 0.18f) * Mathf.Exp(-t * 1.9f);
                float burst = PseudoNoise(i) * 0.22f * Mathf.Exp(-t * 10f);
                d[i] = (sub + glass + burst) * Mathf.Min(1f, t * 28f) * 0.38f;
            }
            return MakeClip("SFX_Boss_Crystal", d);
        }

        static AudioClip SynthAbilityBioPulse()
        {
            int n = (int)(AudioSampleRate * 0.58f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float env = Mathf.Min(1f, t * 140f) * Mathf.Exp(-t * 6f);
                float f = Mathf.Lerp(520f, 92f, Mathf.Pow(t / 0.58f, 0.5f));
                d[i] = (Mathf.Sin(2f * Mathf.PI * f * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * f * 2f * t) + 0.18f * PseudoNoise(i) * Mathf.Exp(-t * 14f)) * env * 0.34f;
            }
            return MakeClip("SFX_Ability_BioPulse", d);
        }

        static AudioClip SynthAbilityChronoSpore()
        {
            int n = (int)(AudioSampleRate * 0.64f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float env = Mathf.Min(1f, t * 40f) * Mathf.Exp(-t * 4.2f);
                float f = Mathf.Lerp(960f, 320f, t / 0.64f);
                d[i] = (Mathf.Sin(2f * Mathf.PI * f * t) + 0.45f * Mathf.Sin(2f * Mathf.PI * f * 1.498f * t)) * env * 0.24f;
            }
            return MakeClip("SFX_Ability_ChronoSpore", d);
        }

        static AudioClip SynthAbilityCoreShield()
        {
            int n = (int)(AudioSampleRate * 0.56f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float env = Mathf.Min(1f, t * 30f) * Mathf.Exp(-t * 4.8f);
                d[i] = (Mathf.Sin(2f * Mathf.PI * 392f * t) * 0.35f + Mathf.Sin(2f * Mathf.PI * 523.25f * t) * 0.32f + Mathf.Sin(2f * Mathf.PI * 783.99f * t) * 0.25f) * env * 0.28f;
            }
            return MakeClip("SFX_Ability_CoreShield", d);
        }

        static AudioClip SynthAbilityOvergrowth()
        {
            int n = (int)(AudioSampleRate * 0.68f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float env = Mathf.Min(1f, t * 24f) * Mathf.Exp(-t * 3.6f);
                float f = Mathf.Lerp(260f, 740f, t / 0.68f);
                float vib = 1f + 0.03f * Mathf.Sin(2f * Mathf.PI * 12f * t);
                d[i] = (Mathf.Sin(2f * Mathf.PI * f * vib * t) + 0.32f * Mathf.Sin(2f * Mathf.PI * f * 1.5f * t)) * env * 0.28f;
            }
            return MakeClip("SFX_Ability_Overgrowth", d);
        }

        static AudioClip SynthRecycleDissolve()
        {
            int n = (int)(AudioSampleRate * 0.38f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float env = Mathf.Min(1f, t * 90f) * Mathf.Exp(-t * 7.5f);
                float f = Mathf.Lerp(660f, 220f, t / 0.38f);
                d[i] = (Mathf.Sin(2f * Mathf.PI * f * t) * 0.5f + PseudoNoise(i) * 0.28f * Mathf.Exp(-t * 10f)) * env * 0.26f;
            }
            return MakeClip("SFX_RecycleDissolve", d);
        }

        static AudioClip SynthVictory()
        {
            // Warm layered major-9th organic victory fanfare with harmonic shimmer
            int n = (int)(AudioSampleRate * 1.45f);
            var d = new float[n];
            float[] notes = { 523.25f, 659.25f, 783.99f, 987.77f, 1174.66f };
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float sig = 0f;
                for (int k = 0; k < notes.Length; k++)
                {
                    float dt = t - k * 0.11f;
                    if (dt > 0f)
                    {
                        float env = Mathf.Min(1f, dt * 80f) * Mathf.Exp(-dt * 2.2f);
                        sig += (Mathf.Sin(2f * Mathf.PI * notes[k] * dt) * 0.62f
                            + Mathf.Sin(2f * Mathf.PI * notes[k] * 2f * dt) * 0.22f) * env * 0.20f;
                    }
                }
                float sub = Mathf.Sin(2f * Mathf.PI * 130.81f * t) * Mathf.Min(1f, t * 12f) * Mathf.Exp(-t * 1.5f) * 0.16f;
                d[i] = sig + sub;
            }
            return MakeClip("SFX_Victory", d);
        }

        static AudioClip SynthDefeat()
        {
            // Atmospheric descending minor bio-dissolve with gentle sub tail
            int n = (int)(AudioSampleRate * 1.35f);
            var d = new float[n];
            float lp = 0f;
            float[] notes = { 293.66f, 261.63f, 220.00f, 146.83f };
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float sig = 0f;
                for (int k = 0; k < notes.Length; k++)
                {
                    float dt = t - k * 0.19f;
                    if (dt > 0f)
                        sig += (Mathf.Sin(2f * Mathf.PI * notes[k] * dt) * 0.72f + Mathf.Sin(2f * Mathf.PI * notes[k] * 0.5f * dt) * 0.25f)
                            * Mathf.Min(1f, dt * 35f) * Mathf.Exp(-dt * 2.3f) * 0.22f;
                }
                lp += (PseudoNoise(i) - lp) * 0.04f;
                float tail = lp * 0.16f * Mathf.Exp(-t * 1.8f);
                d[i] = sig + tail;
            }
            return MakeClip("SFX_Defeat", d);
        }

        static AudioClip SynthAchievementChime()
        {
            int n = (int)(AudioSampleRate * 0.78f);
            var d = new float[n];
            float[] notes = { 783.99f, 987.77f, 1318.51f };
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float sig = 0f;
                for (int k = 0; k < notes.Length; k++)
                {
                    float dt = t - k * 0.09f;
                    if (dt > 0f)
                        sig += (Mathf.Sin(2f * Mathf.PI * notes[k] * dt) + 0.35f * Mathf.Sin(2f * Mathf.PI * notes[k] * 2f * dt)) * Mathf.Exp(-dt * 4.8f) * 0.24f;
                }
                d[i] = sig;
            }
            return MakeClip("SFX_AchievementChime", d);
        }

        static AudioClip SynthDenied()
        {
            int n = (int)(AudioSampleRate * 0.18f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float hz = t < 0.085f ? 195f : 148f;
                float local = t < 0.085f ? t : t - 0.085f;
                float env = Mathf.Min(1f, local * 180f) * Mathf.Exp(-local * 26f);
                d[i] = env * (Mathf.Sin(2f * Mathf.PI * hz * t) * 0.28f + Mathf.Sin(2f * Mathf.PI * hz * 1.48f * t) * 0.12f);
            }
            return MakeClip("SFX_Denied", d);
        }

        static AudioClip SynthMerge()
        {
            // Crisp ascending 2-cell convergence chime (distinct from Fusion & Evolve)
            int n = (int)(AudioSampleRate * 0.42f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float n1 = Mathf.Sin(2f * Mathf.PI * 440f * t) * Mathf.Min(1f, t * 180f) * Mathf.Exp(-t * 9f) * 0.34f;
                float t2 = t - 0.11f;
                float n2 = t2 > 0f
                    ? (Mathf.Sin(2f * Mathf.PI * 659.25f * t2) * 0.42f + Mathf.Sin(2f * Mathf.PI * 987.77f * t2) * 0.22f)
                        * Mathf.Min(1f, t2 * 180f) * Mathf.Exp(-t2 * 7f)
                    : 0f;
                d[i] = (n1 + n2) * 0.45f;
            }
            return MakeClip("SFX_Merge", d);
        }

        static AudioClip SynthDnaGain()
        {
            // Delicate golden sparkle ping (pleasant even on dense waves)
            int n = (int)(AudioSampleRate * 0.18f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float f = Mathf.Lerp(987.77f, 1480f, Mathf.Clamp01(t / 0.10f));
                float env = Mathf.Min(1f, t * 320f) * Mathf.Exp(-t * 22f);
                d[i] = (Mathf.Sin(2f * Mathf.PI * f * t) * 0.7f + Mathf.Sin(2f * Mathf.PI * f * 1.5f * t) * 0.25f) * env * 0.24f;
            }
            return MakeClip("SFX_DnaGain", d);
        }

        static AudioClip SynthCoreDamage()
        {
            // Hollow organic membrane thud + subtle low warning resonance
            int n = (int)(AudioSampleRate * 0.44f);
            var d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float f = Mathf.Lerp(155f, 52f, Mathf.Pow(t / 0.44f, 0.45f));
                lp += (PseudoNoise(i) - lp) * 0.15f;
                float env = Mathf.Min(1f, t * 240f) * Mathf.Exp(-t * 7.8f);
                float body = AudioMath.TanhSafe((Mathf.Sin(2f * Mathf.PI * f * t) * 0.85f + lp * 0.55f) * 1.6f);
                float warn = Mathf.Sin(2f * Mathf.PI * 233.08f * t) * 0.22f * Mathf.Exp(-t * 9f);
                d[i] = (body * 0.78f + warn) * env * 0.36f;
            }
            return MakeClip("SFX_CoreDamage", d);
        }

        static AudioClip SynthWaveClear()
        {
            // Warm brief 3-note mint-gold celebratory cadence synced with PlayWaveClearVfx
            int n = (int)(AudioSampleRate * 0.68f);
            var d = new float[n];
            float[] notes = { 523.25f, 659.25f, 783.99f };
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / AudioSampleRate;
                float sig = 0f;
                for (int k = 0; k < notes.Length; k++)
                {
                    float dt = t - k * 0.10f;
                    if (dt > 0f)
                        sig += (Mathf.Sin(2f * Mathf.PI * notes[k] * dt) * 0.68f + Mathf.Sin(2f * Mathf.PI * notes[k] * 2f * dt) * 0.24f)
                            * Mathf.Min(1f, dt * 110f) * Mathf.Exp(-dt * 4.5f) * 0.26f;
                }
                d[i] = sig;
            }
            return MakeClip("SFX_WaveClear", d);
        }

        static class AudioMath
        {
            public static float TanhSafe(float x)
            {
                float c = Mathf.Clamp(x, -4f, 4f);
                float e = Mathf.Exp(2f * c);
                return (e - 1f) / (e + 1f);
            }
        }
    }
}
