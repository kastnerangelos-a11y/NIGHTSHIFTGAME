using NightShift.UI;
using UnityEngine;

namespace NightShift.Interaction
{
    /// <summary>Notes, receipts, letters. Opens the full-screen reader; any key / E closes it.</summary>
    public class Readable : Interactable
    {
        [SerializeField] private string title = "Note";
        [SerializeField, TextArea(4, 14)] private string body = "...";
        [SerializeField] private string storyFlag; // set in the save when read
        [Tooltip("Optional: replaces the body from night laterFromNight on (the same paper, changed).")]
        [SerializeField, TextArea(4, 14)] private string laterBody = "";
        [SerializeField] private int laterFromNight = 3;
        [Tooltip("Journal entry discovered by reading (optional), from night journalFromNight on.")]
        [SerializeField] private string journalId;
        [SerializeField] private int journalFromNight = 1;

        public override string Prompt => $"Read {displayName}";

        public string CurrentBody
        {
            get
            {
                int night = Core.GameClock.Instance != null ? Core.GameClock.Instance.Day : 1;
                return !string.IsNullOrEmpty(laterBody) && night >= laterFromNight ? laterBody : body;
            }
        }

        public override void Interact(PlayerInteractor interactor)
        {
            HUD.ShowReader(title, CurrentBody, interactor.Controller);
            if (!string.IsNullOrEmpty(storyFlag)) SaveSystem.SaveManager.SetFlag(storyFlag);
            int night = Core.GameClock.Instance != null ? Core.GameClock.Instance.Day : 1;
            if (!string.IsNullOrEmpty(journalId) && night >= journalFromNight) Story.Journal.Discover(journalId);
        }

        public void SetText(string newTitle, string newBody) { title = newTitle; body = newBody; }
    }
}
