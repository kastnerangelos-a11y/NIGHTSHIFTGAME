using System.Collections;
using NightShift.Audio;
using NightShift.Core;
using NightShift.SaveSystem;
using NightShift.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NightShift.Interaction
{
    /// <summary>
    /// A door that leads to another scene (apartment front door, building entrance).
    /// Optionally lockable from this side. Autosaves, fades out, loads the target scene and
    /// places the player at the SpawnPoint with the given id.
    /// </summary>
    public class SceneDoor : Interactable
    {
        [SerializeField] private string targetScene = "Village";
        [SerializeField] private string targetSpawn = "default";
        [SerializeField] private string verb = "Go outside";
        [SerializeField] private bool lockable;
        [SerializeField] private bool locked;
        [Tooltip("Belonging the player must carry to use this door (e.g. 'keys').")]
        [SerializeField] private string requiresBelonging = "";
        [SerializeField, TextArea] private string blockedMessage = "";
        [SerializeField, TextArea] private string leaveMessage = "";

        private bool busy;

        /// <summary>Raised just before the scene changes through a door (apartment: remember lights, lock state).</summary>
        public static event System.Action<SceneDoor> Leaving;
        public string TargetScene => targetScene;

        public override string Prompt
        {
            get
            {
                if (locked) return $"Unlock {displayName}";
                return lockable ? $"{verb}   [L] Lock" : verb;
            }
        }

        public override bool CanInteract(PlayerInteractor interactor) => !busy;

        private void Update()
        {
            if (!lockable || locked || busy || !Input.GetKeyDown(KeyCode.L) || PauseMenu.IsPaused) return;
            var pi = FindFirstObjectByType<PlayerInteractor>();
            if (pi != null && pi.Focused == this) SetLocked(true);
        }

        public override void Interact(PlayerInteractor interactor)
        {
            Debug.Log($"[SceneDoor] {displayName}: interact (locked={locked}, busy={busy}, timeScale={Time.timeScale})");
            if (locked) { SetLocked(false); return; }
            if (!string.IsNullOrEmpty(requiresBelonging) && !Story.Belongings.Has(requiresBelonging))
            {
                HUD.Notify(string.IsNullOrEmpty(blockedMessage) ? "You need your keys." : blockedMessage);
                return;
            }
            StartCoroutine(Go(interactor));
        }

        private void SetLocked(bool value)
        {
            locked = value;
            SFX.Play(ProceduralAudio.Click(), transform.position, 0.8f);
            HUD.Notify(value ? $"You turn the key. The {displayName} is locked." : $"You unlock the {displayName}.");
        }

        public void ForceUnlockSilently() => locked = false;

        private IEnumerator Go(PlayerInteractor interactor)
        {
            busy = true;
            if (interactor.Controller) interactor.Controller.SetInputEnabled(false);
            SFX.Play(ProceduralAudio.DoorCreak(), transform.position, 0.5f, 0.1f);
            if (!string.IsNullOrEmpty(leaveMessage)) HUD.Notify(leaveMessage);
            Leaving?.Invoke(this);
            yield return HUD.Fade(1f, 0.9f);
            Debug.Log($"[SceneDoor] loading {targetScene}");
            if (!string.IsNullOrEmpty(requiresBelonging)) SFX.Play(ProceduralAudio.Keys(), transform.position, 0.6f);
            SaveManager.Save();
            SpawnPoint.Pending = targetSpawn;
            var op = SceneManager.LoadSceneAsync(targetScene);
            if (op == null)
            {
                Debug.LogError($"[SceneDoor] Scene '{targetScene}' is not in Build Settings.");
                yield return HUD.Fade(0f, 0.5f);
                if (interactor.Controller) interactor.Controller.SetInputEnabled(true);
                busy = false;
            }
        }
    }
}
