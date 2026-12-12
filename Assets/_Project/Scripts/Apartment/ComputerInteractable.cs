using NightShift.Audio;
using NightShift.Core;
using NightShift.Interaction;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Apartment
{
    /// <summary>Old desktop PC: shows the inbox/text of the current day via the reader.</summary>
    public class ComputerInteractable : Interactable
    {
        [SerializeField] private Renderer monitor;
        [SerializeField, TextArea(3, 10)] private string[] inboxPerDay =
        {
            "INBOX (1)\n\nFrom: Okabe Fuel & Mart — Shift Office\nSubj: Night shift reminder\n\n22:00 to 06:00. Count the till at start and end. Restock the drinks fridge. Do not leave the counter unattended for long.\n\nIf the phone rings after 03:00, you do not need to answer it.",
            "INBOX (2)\n\nFrom: Landlord\nSubj: rent\n\nRent is late again. I will come by.\n\nFrom: (no sender)\nSubj: (no subject)\n\n(empty message)",
        };

        public override string Prompt => "Use computer";

        public override void Interact(PlayerInteractor interactor)
        {
            int day = GameClock.Instance != null ? GameClock.Instance.Day : 1;
            string text = inboxPerDay[Mathf.Clamp(day - 1, 0, inboxPerDay.Length - 1)];
            SFX.Play(ProceduralAudio.Click(), transform.position, 0.5f);
            if (monitor) monitor.material.EnableKeyword("_EMISSION");
            HUD.ShowReader("OLD PC", text, interactor.Controller);
        }
    }
}

