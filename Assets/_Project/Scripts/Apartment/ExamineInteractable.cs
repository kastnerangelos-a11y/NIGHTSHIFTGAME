using NightShift.Audio;
using NightShift.Core;
using NightShift.Interaction;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Apartment
{
    /// <summary>Generic "look at it" interaction for flavour objects (dishes, posters, mirror).</summary>
    public class ExamineInteractable : Interactable
    {
        [SerializeField] private string verb = "Examine";
        [SerializeField, TextArea] private string thought = "...";
        public override string Prompt => $"{verb} {displayName}";
        [SerializeField] private string journalId;     // journal entry discovered by looking (optional)

        public override void Interact(PlayerInteractor interactor)
        {
            HUD.Notify(thought);
            if (!string.IsNullOrEmpty(journalId)) Story.Journal.Discover(journalId);
        }

        public ExamineInteractable Configure(string name, string v, string t, string journal = null)
        {
            displayName = name; verb = v; thought = t; journalId = journal;
            return this;
        }
    }
}

