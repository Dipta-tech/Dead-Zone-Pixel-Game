using System.Collections.Generic;
using UnityEngine;

namespace DeadZone
{
    // BGM, lapisan combat, ambience, dan SFX dengan batas suara bersamaan (GDD 20.3).
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager I;
        internal static void ResetStatics() { I = null; }
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, int> variants = new Dictionary<string, int>();
        AudioSource[] pool;
        string[] poolGroup;
        AudioSource musA, musB, layer, amb, alarm; float alarmVol;
        AudioSource musCur;
        string curMusic;
        float layerTarget, layerVol;
        float fadeT;
        public Transform listener;

        public static void Create(Transform parent)
        {
            var go = new GameObject("Audio");
            go.transform.SetParent(parent, false);
            I = go.AddComponent<AudioManager>();
            I.Init();
        }

        void Init()
        {
            pool = new AudioSource[28];
            poolGroup = new string[pool.Length];
            for (int i = 0; i < pool.Length; i++) pool[i] = NewSource("sfx" + i, false);
            musA = NewSource("musicA", true);
            musB = NewSource("musicB", true);
            layer = NewSource("combatLayer", true);
            amb = NewSource("ambience", true);
            alarm = NewSource("campAlarm", true);
            musCur = musA;
            Settings.OnChanged += ApplyVolumes;
        }

        void OnDestroy() { Settings.OnChanged -= ApplyVolumes; }

        AudioSource NewSource(string n, bool loop)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = loop; s.spatialBlend = 0f;
            s.ignoreListenerPause = true;
            return s;
        }

        static float Master => Settings.Master / 100f;
        static float MusicVol => Master * Settings.Music / 100f;
        static float SfxVol => Master * Settings.Sfx / 100f;

        public AudioClip Clip(string key)
        {
            if (clips.TryGetValue(key, out var c)) return c;
            c = Resources.Load<AudioClip>("Audio/" + key);
            if (!c)
            {
                // varian bernomor: sfx_hit_flesh -> sfx_hit_flesh_1.._n
                int n = 0;
                while (Resources.Load<AudioClip>("Audio/" + key + "_" + (n + 1))) n++;
                variants[key] = n;
                if (n == 0) Debug.LogWarning("[DeadZone] Audio tidak ada: " + key);
            }
            clips[key] = c;
            return c;
        }

        AudioClip Pick(string key)
        {
            var c = Clip(key);
            if (c) return c;
            if (variants.TryGetValue(key, out var n) && n > 0) return Clip(key + "_" + Random.Range(1, n + 1));
            return null;
        }

        static string GroupOf(string key)
        {
            if (key.Contains("groan") || key.Contains("screech") || key.Contains("roar")) return "voice";
            if (key.Contains("_lamp_")) return "lamp";
            if (key.Contains("enemy_death") || key.Contains("crawler_death")) return "scream";
            if (key.Contains("hit_")) return "hit";
            if (key.Contains("_fire")) return "fire";
            return "";
        }

        static int LimitOf(string g) => g == "voice" ? 4 : g == "hit" ? 6 : g == "fire" ? 8 : g == "scream" ? 4 : g == "lamp" ? 2 : 99;

        // pos: sumber di dunia (volume turun menurut jarak: penuh <= 6, hening >= 16)
        public void Play(string key, float vol = 1f, float pitchVar = 0.06f, Vector2? pos = null, float pitch = 1f)
        {
            if (string.IsNullOrEmpty(key)) return;
            if (pos.HasValue && listener)
            {
                float d = Vector2.Distance(pos.Value, listener.position);
                vol *= 1f - Mathf.Clamp01((d - 6f) / 10f);
                if (vol <= 0.01f) return;
            }
            var clip = Pick(key);
            if (!clip) return;
            string g = GroupOf(key);
            int active = 0, free = -1, oldest = -1;
            float oldestT = -1;
            for (int i = 0; i < pool.Length; i++)
            {
                var s = pool[i];
                if (!s.isPlaying) { if (free < 0) free = i; continue; }
                if (g != "" && poolGroup[i] == g)
                {
                    active++;
                    if (s.time > oldestT) { oldestT = s.time; oldest = i; }
                }
            }
            int slot = free;
            if (g != "" && active >= LimitOf(g)) slot = oldest;
            if (slot < 0) return;
            var src = pool[slot];
            src.Stop();
            src.clip = clip;
            src.volume = vol * SfxVol;
            src.pitch = pitch * (1f + Random.Range(-pitchVar, pitchVar));
            poolGroup[slot] = g;
            src.Play();
        }

        // hentikan suara yang sedang diputar dengan awalan nama ini
        public void Stop(string prefix)
        {
            foreach (var s in pool) if (s.isPlaying && s.clip && s.clip.name.StartsWith(prefix)) s.Stop();
        }

        public void PlayMusic(string key, bool withCombatLayer = false, float fade = 0.8f)
        {
            if (curMusic == key) return;
            curMusic = key;
            var next = musCur == musA ? musB : musA;
            next.clip = string.IsNullOrEmpty(key) ? null : Clip(key);
            next.volume = 0;
            next.loop = key != "mus_victory" && key != "mus_gameover";
            if (next.clip) next.Play();
            musCur = next;
            fadeT = fade;
            if (withCombatLayer)
            {
                layer.clip = Clip("mus_combat");
                layer.volume = 0; layerVol = 0; layerTarget = 0;
                if (layer.clip) { layer.Play(); layer.timeSamples = 0; next.timeSamples = 0; }
            }
            else { layer.Stop(); layerTarget = 0; }
        }

        public void StopMusic() => PlayMusic(null);

        public void SetCombat(bool on) => layerTarget = on ? 1f : 0f;

        public void Ambience(bool on)
        {
            if (on && !amb.isPlaying) { amb.clip = Clip("amb_facility"); if (amb.clip) amb.Play(); }
            else if (!on) amb.Stop();
        }

        public void PauseWorld(bool paused)
        {
            foreach (var s in pool) { if (paused) s.Pause(); else s.UnPause(); }
            if (paused) alarm.Pause(); else alarm.UnPause();
        }

        void ApplyVolumes() { }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            var other = musCur == musA ? musB : musA;
            float target = MusicVol * 0.8f;
            musCur.volume = Mathf.MoveTowards(musCur.volume, target, dt / Mathf.Max(0.05f, fadeT) * Mathf.Max(target, 0.01f));
            if (other.isPlaying)
            {
                other.volume = Mathf.MoveTowards(other.volume, 0, dt / Mathf.Max(0.05f, fadeT));
                if (other.volume <= 0.001f) other.Stop();
            }
            layerVol = Mathf.MoveTowards(layerVol, layerTarget, dt); // crossfade 1 dtk
            layer.volume = layerVol * MusicVol * 0.85f;
            if (layer.isPlaying && musCur.isPlaying && musCur.clip && layer.clip && Mathf.Abs(layer.timeSamples - musCur.timeSamples) > 2048 && musCur.timeSamples < layer.clip.samples)
                layer.timeSamples = musCur.timeSamples; // jaga lapisan combat tetap sinkron
            amb.volume = SfxVol * 0.35f;

            // alarm darurat pos militer: berputar selama serbuan kiamat (Level.AlarmLevel), berhenti sendiri saat mati / misi selesai / ke menu
            var st = Game.I ? Game.I.State : GameState.Boot;
            if (st == GameState.Paused || st == GameState.Inventory) return; // dijeda bersama suara dunia
            if (st != GameState.Playing) { alarmVol = 0f; alarm.Stop(); return; }
            float want = Level.I ? Level.I.AlarmLevel : 0f;
            alarmVol = Mathf.MoveTowards(alarmVol, want, dt * (want > alarmVol ? 0.8f : 0.5f));
            if (alarmVol > 0f && !alarm.isPlaying) { alarm.clip = Clip("amb_camp_alarm"); if (alarm.clip) alarm.Play(); }
            else if (alarmVol <= 0f && alarm.isPlaying) alarm.Stop();
            alarm.volume = alarmVol * SfxVol;
        }
    }
}
