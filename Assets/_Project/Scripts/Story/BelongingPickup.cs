using NightShift.Audio;
using NightShift.Interaction;
using NightShift.Phone;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Story
{
    /// <summary>
    /// Keys, wallet, phone: something you pick up before leaving. Hidden while carried (Belongings flag).
    /// Keys can lie somewhere else on nights where the familiarity changes say so (fridge, bathroom, bed).
    /// </summary>
    public class BelongingPickup : Interactable
    {
        [SerializeField] private string belonging = Belongings.Keys;
        [SerializeField] private string verb = "Take";
        [SerializeField, TextArea] private string message = "";
        [Tooltip("Alternative places, used when the change key with the same index is active tonight.")]
        [SerializeField] private Transform[] altSpots;
        [SerializeField] private string[] altKeys;
        [SerializeField, TextArea] private string[] altMessages;

        private string pickedMessage;
        private Vector3 homePos; private Quaternion homeRot; private bool homeStored;

        public string Belonging => belonging;
        public bool Displaced { get; private set; }

        public override string Prompt => $"{verb} {displayName}";

        private void Awake()
        {
            homePos = transform.position; homeRot = transform.rotation; homeStored = true;
            if (belonging == Belongings.Phone) PhoneUI.PhoneProp = transform;
        }

        private void Start() => Refresh();

        /// <summary>Show or hide depending on whether it is carried, and pick tonight's place.</summary>
        public void Refresh()
        {
            bool carried = Belongings.Has(belonging);
            gameObject.SetActive(!carried);
            if (carried) return;
            pickedMessage = message;
            Displaced = false;
            if (homeStored) transform.SetPositionAndRotation(homePos, homeRot);
            if (altSpots != null && altKeys != null)
                for (int i = 0; i < altSpots.Length && i < altKeys.Length; i++)
                {
                    if (altSpots[i] == null || !DailyChanges.IsActive(altKeys[i])) continue;
                    transform.SetPositionAndRotation(altSpots[i].position, altSpots[i].rotation);
                    if (altMessages != null && i < altMessages.Length) pickedMessage = altMessages[i];
                    Displaced = true;
                    break;
                }
        }

        public override void Interact(PlayerInteractor interactor)
        {
            Belongings.Take(belonging);
            SFX.Play(belonging == Belongings.Keys ? ProceduralAudio.Keys() : ProceduralAudio.Cloth(), transform.position, 0.7f);
            if (!string.IsNullOrEmpty(pickedMessage)) HUD.Notify(pickedMessage);
            if (Displaced) { NightShift.Horror.Fear.Add(0.12f); SaveManager_SetFlag($"found_{belonging}_displaced"); }
            gameObject.SetActive(false);
        }

        private static void SaveManager_SetFlag(string f) => SaveSystem.SaveManager.SetFlag(f + "_d" + Belongings.Night);
    }
}
