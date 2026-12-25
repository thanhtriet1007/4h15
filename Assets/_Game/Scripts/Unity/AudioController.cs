using UnityEngine;
using Game4h15.Domain;

namespace Game4h15.Unity
{
    public class AudioController : MonoBehaviour
    {
        private AudioSource _ambientSource;
        private AudioSource _bgmSource;
        private AudioSource _sfxSource;
        private string _currentAmbientKey = "";
        public bool IsMuted { get; private set; }

        public void Initialize()
        {
            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.loop = true;
            _ambientSource.volume = 0.40f;

            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.loop = true;
            _bgmSource.volume = 0.26f;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.loop = false;
            _sfxSource.volume = 0.78f;

            var bgm = AssetRegistry.LoadAudio("Audio/bgm_mekong_pentatonic");
            if (bgm != null)
            {
                _bgmSource.clip = bgm;
                _bgmSource.Play();
            }

            SetAmbientForWeather(WeatherType.Clear, false);
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            AudioListener.volume = IsMuted ? 0f : 1f;
        }

        public void SetAmbientForWeather(WeatherType weather, bool isNight)
        {
            string key;
            if (weather == WeatherType.OccultMist || isNight)
                key = "Audio/amb_occult_night";
            else if (weather == WeatherType.TropicalRain)
                key = "Audio/amb_rain_tinroof";
            else
                key = "Audio/amb_river_day";

            if (_currentAmbientKey == key) return;
            _currentAmbientKey = key;

            var clip = AssetRegistry.LoadAudio(key);
            if (clip != null && _ambientSource != null)
            {
                _ambientSource.clip = clip;
                _ambientSource.Play();
            }
        }

        public void PlaySfx(string clipName, float volumeScale = 1f)
        {
            if (IsMuted || _sfxSource == null) return;
            var clip = AssetRegistry.LoadAudio("Audio/" + clipName);
            if (clip != null)
                _sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }
    }
}
