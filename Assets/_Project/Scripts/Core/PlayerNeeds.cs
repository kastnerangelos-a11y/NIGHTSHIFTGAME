using System;
using UnityEngine;

namespace NightShift.Core
{
    /// <summary>Simple hunger meter. 100 = full, 0 = starving.</summary>
    public class PlayerNeeds : MonoBehaviour
    {
        public static PlayerNeeds Instance { get; private set; }

        [SerializeField, Range(0, 100)] private float hunger = 45f;
        [SerializeField] private float hungerLossPerRealMinute = 1.5f;

        public float Hunger => hunger;
        public event Action<float> HungerChanged;

        private float nextWarning;

        private void Awake() { Instance = this; }

        private void Update()
        {
            hunger = Mathf.Max(0f, hunger - hungerLossPerRealMinute / 60f * Time.deltaTime);
            if (hunger < 20f && Time.time > nextWarning)
            {
                nextWarning = Time.time + 90f;
                UI.HUD.Notify("Your stomach aches. You should eat something.");
            }
        }

        public void Eat(float amount)
        {
            hunger = Mathf.Clamp(hunger + amount, 0f, 100f);
            HungerChanged?.Invoke(hunger);
        }

        public void Load(float value) => hunger = Mathf.Clamp(value, 0f, 100f);
    }
}
