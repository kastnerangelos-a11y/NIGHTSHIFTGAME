using System.Collections;
using UnityEngine;

namespace NightShift.Apartment
{
    /// <summary>
    /// Dying fluorescent tube: mostly steady, with occasional bursts of stutter.
    /// Coroutine-driven so it costs nothing between bursts. Respects the light being switched off.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class FlickerLight : MonoBehaviour
    {
        [SerializeField] private Vector2 calmSeconds = new Vector2(6f, 20f);
        [SerializeField] private Vector2 burstFlickers = new Vector2(2, 7);
        [SerializeField, Range(0, 1)] private float dimFactor = 0.15f;
        [SerializeField] private AudioSource buzz;

        private Light lt;
        private float baseIntensity;
        public float Instability = 1f; // horror system can raise this to flicker more often

        private void Awake() { lt = GetComponent<Light>(); baseIntensity = lt.intensity; }
        private void OnEnable() => StartCoroutine(Run());

        private IEnumerator Run()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(calmSeconds.x, calmSeconds.y) / Mathf.Max(0.1f, Instability));
                int n = Mathf.RoundToInt(Random.Range(burstFlickers.x, burstFlickers.y));
                for (int i = 0; i < n; i++)
                {
                    lt.intensity = baseIntensity * Random.Range(0f, dimFactor);
                    if (buzz) buzz.volume *= 0.5f;
                    yield return new WaitForSeconds(Random.Range(0.03f, 0.12f));
                    lt.intensity = baseIntensity * Random.Range(0.8f, 1.05f);
                    if (buzz) buzz.volume *= 2f;
                    yield return new WaitForSeconds(Random.Range(0.04f, 0.25f));
                }
                lt.intensity = baseIntensity;
            }
        }
    }
}
