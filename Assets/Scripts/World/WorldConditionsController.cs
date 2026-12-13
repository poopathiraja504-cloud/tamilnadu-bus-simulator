using UnityEngine;

namespace TamilNaduBusSimulator.World
{
    public enum TamilNaduWeather
    {
        Sunny,
        Cloudy,
        Rain,
        HeavyRain,
        Fog,
        Storm
    }

    public sealed class WorldConditionsController : MonoBehaviour
    {
        [SerializeField] private Light sun;
        [SerializeField, Range(0f, 24f)] private float timeOfDayHours = 9f;
        [SerializeField, Min(60f)] private float fullDayDurationSeconds = 1200f;
        [SerializeField] private bool runClock = true;

        public TamilNaduWeather Weather { get; private set; }
        public float TimeOfDayHours { get { return timeOfDayHours; } }

        private void Update()
        {
            if (runClock)
                timeOfDayHours = (timeOfDayHours + Time.deltaTime * 24f / fullDayDurationSeconds) % 24f;

            if (sun != null)
            {
                float daylight = Mathf.Clamp01(Mathf.Sin((timeOfDayHours - 6f) * Mathf.PI / 12f));
                sun.intensity = Mathf.Lerp(0.08f, 1.15f, daylight);
                sun.transform.rotation = Quaternion.Euler((timeOfDayHours / 24f) * 360f - 90f, 155f, 0f);
            }
        }

        public void SetWeather(TamilNaduWeather weather)
        {
            Weather = weather;
            RenderSettings.fog =
                weather == TamilNaduWeather.Fog ||
                weather == TamilNaduWeather.HeavyRain ||
                weather == TamilNaduWeather.Storm;
            RenderSettings.fogDensity =
                weather == TamilNaduWeather.Storm ? 0.018f :
                weather == TamilNaduWeather.Fog ? 0.012f :
                weather == TamilNaduWeather.HeavyRain ? 0.009f : 0.006f;
        }

        public string TimePeriod
        {
            get
            {
                if (timeOfDayHours < 12f)
                    return "Morning";
                if (timeOfDayHours < 16f)
                    return "Afternoon";
                if (timeOfDayHours < 19f)
                    return "Evening";
                return "Night";
            }
        }
    }
}
