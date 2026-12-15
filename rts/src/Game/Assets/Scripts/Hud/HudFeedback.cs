// HUD-local presentation. Audio and accessibility preferences never enter the simulation.
using UnityEngine;
using UnityEngine.UI;

namespace Rts.Game.Hud
{
    internal enum HudCue
    {
        Skai, Water, Earth, Fire, Press, Target, Build, Cancel, Denied,
        Complete, Research, Attack, Core, Cycle, Ready
    }

    [DisallowMultipleComponent]
    public sealed class HudFeedback : MonoBehaviour
    {
        private const string VolumeKey = "Solstice.Hud.Volume", MotionKey = "Solstice.Hud.ReduceMotion";
        private static readonly float[] Gains = { 0f, .24f, .47f, .70f };
        private static readonly string[] Levels = { "Off", "Low", "Medium", "High" };
        private readonly AudioSource[] _voices = new AudioSource[5];
        private readonly float[] _next = new float[5];
        private AudioClip[] _clips;
        private int _volume;
        private Text _soundLabel, _motionLabel;
        internal static bool Reduced { get; private set; }

        private void Awake()
        {
            _volume = Mathf.Clamp(PlayerPrefs.GetInt(VolumeKey, 2), 0, 3);
            Reduced = PlayerPrefs.GetInt(MotionKey, 0) == 1;
            string[] names = System.Enum.GetNames(typeof(HudCue));
            _clips = new AudioClip[names.Length];
            for (int i = 0; i < names.Length; i++)
                _clips[i] = Resources.Load<AudioClip>("Solstice/Sounds/" + names[i]);
            for (int i = 0; i < _voices.Length; i++)
            {
                AudioSource voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 0;
                voice.volume = Gains[_volume];
                _voices[i] = voice;
            }
        }

        internal static HudCue Selection(string faction) => faction switch
        {
            "water" => HudCue.Water, "earth" => HudCue.Earth, "fire" => HudCue.Fire, _ => HudCue.Skai
        };

        // One source per channel bounds polyphony. A training burst cannot steal an attack warning.
        internal void Play(HudCue cue)
        {
            if (_volume == 0 || _clips == null || _clips[(int)cue] == null) return;
            int channel;
            float hold;
            switch (cue)
            {
                case HudCue.Skai: case HudCue.Water: case HudCue.Earth: case HudCue.Fire:
                    channel = 0; hold = .16f; break;
                case HudCue.Ready: case HudCue.Complete:
                    channel = 2; hold = .65f; break;
                case HudCue.Core: case HudCue.Cycle: case HudCue.Research:
                    channel = 3; hold = 1.1f; break;
                case HudCue.Attack:
                    channel = 4; hold = 2f; break;
                default:
                    channel = 1; hold = cue == HudCue.Denied ? .28f : .055f; break;
            }
            float now = Time.unscaledTime;
            // A refusal supersedes a button click in the same frame.
            if (now < _next[channel] && (cue != HudCue.Denied || _voices[channel].clip == _clips[(int)cue])) return;
            _next[channel] = now + hold;
            _voices[channel].clip = _clips[(int)cue];
            _voices[channel].Play();
        }

        internal void AddSettings(Transform menu)
        {
            _soundLabel = MenuArt.Choice(menu, "HUD sound", 54, 516, 214, 56, ChangeVolume).GetComponentInChildren<Text>(true);
            _motionLabel = MenuArt.Choice(menu, "HUD motion", 282, 516, 214, 56, ChangeMotion).GetComponentInChildren<Text>(true);
            Labels();
        }

        private void Labels()
        {
            _soundLabel.text = "HUD sound  " + Levels[_volume];
            _motionLabel.text = Reduced ? "Motion  Reduced" : "Motion  Full";
        }

        private void ChangeVolume()
        {
            _volume = (_volume + 1) % Gains.Length;
            foreach (AudioSource voice in _voices)
            {
                voice.volume = Gains[_volume];
                if (_volume == 0) voice.Stop();
            }
            Labels();
            PlayerPrefs.SetInt(VolumeKey, _volume);
            PlayerPrefs.Save();
            Play(HudCue.Press);
        }

        private void ChangeMotion()
        {
            Reduced = !Reduced;
            Labels();
            PlayerPrefs.SetInt(MotionKey, Reduced ? 1 : 0);
            PlayerPrefs.Save();
            Play(HudCue.Press);
        }

        internal static float Fade(float started, float duration)
        {
            if (Reduced) return 0;
            float left = Mathf.Clamp01(1f - (Time.unscaledTime - started) / duration);
            return left * left;
        }
    }
}
