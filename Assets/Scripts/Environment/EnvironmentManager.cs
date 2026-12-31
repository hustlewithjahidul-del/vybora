using UnityEngine;

namespace Vybora.Environment
{
    public enum TimeOfDayPreset
    {
        Morning,
        Afternoon,
        GoldenHour,
        Night
    }

    /// <summary>
    /// Controls URP-friendly daylight/sunset/night lighting, fog, ambient colors,
    /// streetlights, and reflection probe updates without expensive mobile post-FX.
    /// </summary>
    public class EnvironmentManager : MonoBehaviour
    {
        public static EnvironmentManager Instance { get; private set; }

        [SerializeField] private Light sunLight;
        [SerializeField] private TimeOfDayPreset startingPreset = TimeOfDayPreset.Afternoon;
        [SerializeField] private Light[] streetLights;
        [SerializeField] private ReflectionProbe cityProbe;

        public TimeOfDayPreset CurrentPreset { get; private set; }

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            ApplyPreset(startingPreset);
        }

        public void SetLightingRefs(Light sun, Light[] lamps, ReflectionProbe probe)
        {
            sunLight = sun;
            streetLights = lamps;
            cityProbe = probe;
        }

        public void CycleTimeOfDay()
        {
            TimeOfDayPreset next = CurrentPreset switch
            {
                TimeOfDayPreset.Morning => TimeOfDayPreset.Afternoon,
                TimeOfDayPreset.Afternoon => TimeOfDayPreset.GoldenHour,
                TimeOfDayPreset.GoldenHour => TimeOfDayPreset.Night,
                _ => TimeOfDayPreset.Morning
            };
            ApplyPreset(next);
        }

        public void ApplyPreset(TimeOfDayPreset preset)
        {
            CurrentPreset = preset;
            bool isNight = preset == TimeOfDayPreset.Night;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;

            if (sunLight != null)
            {
                switch (preset)
                {
                    case TimeOfDayPreset.Morning:
                        sunLight.transform.rotation = Quaternion.Euler(24f, -40f, 0f);
                        sunLight.color = new Color(1.0f, 0.94f, 0.86f);
                        sunLight.intensity = 1.65f;
                        RenderSettings.ambientLight = new Color(0.55f, 0.62f, 0.72f);
                        RenderSettings.fogColor = new Color(0.76f, 0.84f, 0.93f);
                        RenderSettings.fogDensity = 0.0022f;
                        break;

                    case TimeOfDayPreset.Afternoon:
                        sunLight.transform.rotation = Quaternion.Euler(48f, -28f, 0f);
                        sunLight.color = new Color(1.0f, 0.98f, 0.94f);
                        sunLight.intensity = 2.0f;
                        RenderSettings.ambientLight = new Color(0.56f, 0.65f, 0.76f);
                        RenderSettings.fogColor = new Color(0.70f, 0.82f, 0.95f);
                        RenderSettings.fogDensity = 0.0018f;
                        break;

                    case TimeOfDayPreset.GoldenHour:
                        sunLight.transform.rotation = Quaternion.Euler(14f, 52f, 0f);
                        sunLight.color = new Color(1.0f, 0.74f, 0.46f);
                        sunLight.intensity = 1.5f;
                        RenderSettings.ambientLight = new Color(0.48f, 0.40f, 0.36f);
                        RenderSettings.fogColor = new Color(0.86f, 0.66f, 0.50f);
                        RenderSettings.fogDensity = 0.0028f;
                        break;

                    case TimeOfDayPreset.Night:
                        sunLight.transform.rotation = Quaternion.Euler(35f, 140f, 0f);
                        sunLight.color = new Color(0.45f, 0.56f, 0.82f);
                        sunLight.intensity = 0.35f;
                        RenderSettings.ambientLight = new Color(0.11f, 0.14f, 0.22f);
                        RenderSettings.fogColor = new Color(0.06f, 0.08f, 0.14f);
                        RenderSettings.fogDensity = 0.0045f;
                        break;
                }
            }

            if (streetLights != null)
            {
                foreach (Light lamp in streetLights)
                {
                    if (lamp != null) lamp.enabled = isNight || preset == TimeOfDayPreset.GoldenHour;
                }
            }

            if (cityProbe != null)
            {
                cityProbe.RenderProbe();
            }
        }
    }
}
