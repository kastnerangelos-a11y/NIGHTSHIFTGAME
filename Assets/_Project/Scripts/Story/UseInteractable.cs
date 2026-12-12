using NightShift.Audio;
using NightShift.Core;
using NightShift.Interaction;
using NightShift.SaveSystem;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Story
{
    /// <summary>
    /// Small everyday action: drink a glass of water, look at an old photo, read the post.
    /// Optional sound, hunger, story flag, and a different text on later nights.
    /// </summary>
    public class UseInteractable : Interactable
    {
        public enum Sound { None, Water, Cloth, Click, Keys }
        [SerializeField] private string verb = "Use";
        [SerializeField, TextArea] private string message = "";
        [SerializeField, TextArea] private string laterMessage = "";   // from night `laterFromNight` on
        [SerializeField] private int laterFromNight = 3;
        [SerializeField] private Sound sound = Sound.None;
        [SerializeField] private float nutrition;
        [SerializeField] private string storyFlag = "";
        [SerializeField] private float cooldown = 2f;

        private float lastUse = -99f;

        public override string Prompt => $"{verb} {displayName}";
        public override bool CanInteract(PlayerInteractor interactor) => Time.time - lastUse > cooldown;

        public void Configure(string name, string v, string msg, Sound s = Sound.None, string later = "", int laterNight = 3, float food = 0f, string flag = "")
        {
            displayName = name; verb = v; message = msg; sound = s; laterMessage = later; laterFromNight = laterNight; nutrition = food; storyFlag = flag;
        }

        public override void Interact(PlayerInteractor interactor)
        {
            lastUse = Time.time;
            switch (sound)
            {
                case Sound.Water: SFX.Play(ProceduralAudio.Water(), transform.position, 0.6f); break;
                case Sound.Cloth: SFX.Play(ProceduralAudio.Cloth(), transform.position, 0.6f); break;
                case Sound.Click: SFX.Play(ProceduralAudio.Click(), transform.position, 0.6f); break;
                case Sound.Keys: SFX.Play(ProceduralAudio.Keys(), transform.position, 0.6f); break;
            }
            int night = GameClock.Instance != null ? GameClock.Instance.Day : 1;
            HUD.Notify(!string.IsNullOrEmpty(laterMessage) && night >= laterFromNight ? laterMessage : message);
            if (nutrition > 0f) PlayerNeeds.Instance?.Eat(nutrition);
            if (!string.IsNullOrEmpty(storyFlag)) SaveManager.SetFlag(storyFlag);
        }
    }
}
