using System.Collections;
using NightShift.Apartment;
using NightShift.Audio;
using NightShift.Horror;
using UnityEngine;

namespace NightShift.UI
{
    /// <summary>
    /// Life behind the title screen: the camera breathes and drifts a little, and every so often the street
    /// lamp stutters and, for a moment, someone is standing at the edge of its light.
    /// </summary>
    public class MenuAmbience : MonoBehaviour
    {
        [SerializeField] private Transform cam;
        [SerializeField] private Light lamp;
        [SerializeField] private Renderer lampHead;
        [SerializeField] private Transform ghostPoint;
        [SerializeField] private Vector2 ghostInterval = new Vector2(18f, 35f);

        private Vector3 camPos; private Quaternion camRot;
        private Material npcMat;

        public int GhostCount { get; private set; }

        private void Start()
        {
            if (cam) { camPos = cam.position; camRot = cam.rotation; }
            StartCoroutine(Ghosts());
        }

        private void Update()
        {
            if (!cam) return;
            float t = Time.time;
            cam.position = camPos + new Vector3(Mathf.Sin(t * 0.07f) * 0.6f, Mathf.Sin(t * 0.23f) * 0.03f, Mathf.Sin(t * 0.05f) * 0.3f);
            cam.rotation = camRot * Quaternion.Euler(Mathf.Sin(t * 0.11f) * 0.6f, Mathf.Sin(t * 0.06f) * 2.5f, 0f);
        }

        private IEnumerator Ghosts()
        {
            yield return new WaitForSeconds(6f);
            while (true)
            {
                yield return Appear();
                yield return new WaitForSeconds(Random.Range(ghostInterval.x, ghostInterval.y));
            }
        }

        /// <summary>One appearance: stutter, she is there, stutter, she is gone.</summary>
        public IEnumerator Appear()
        {
            if (lamp == null || ghostPoint == null) yield break;
            if (npcMat == null) { npcMat = new Material(Shader.Find("Standard")) { name = "MenuGhost" }; npcMat.SetFloat("_Glossiness", 0.2f); }
            var flicker = lamp.GetComponent<FlickerLight>();
            if (flicker) flicker.enabled = false;
            float baseI = lamp.intensity;
            var off = new MaterialPropertyBlock(); off.SetColor("_EmissionColor", Color.black);
            void Set(bool on) { lamp.enabled = on; if (lampHead) lampHead.SetPropertyBlock(on ? new MaterialPropertyBlock() : off); }

            for (int i = 0; i < 3; i++) { Set(false); yield return new WaitForSeconds(Random.Range(0.05f, 0.12f)); Set(true); yield return new WaitForSeconds(Random.Range(0.05f, 0.15f)); }
            var a = Apparition.Spawn(Apparition.GirlProfile(), ghostPoint.position, ghostPoint.rotation, npcMat, Apparition.Mode.Manual);
            a.lifetime = 0f; a.scare = 0f; a.facePlayer = true;
            GhostCount++;
            SFX.PlayFar(ProceduralAudio.Whisper(), ghostPoint.position + Vector3.up * 1.5f, 0.25f, 30f, 0.85f);
            yield return new WaitForSeconds(Random.Range(2.5f, 4f));
            for (int i = 0; i < 4; i++) { Set(false); yield return new WaitForSeconds(Random.Range(0.04f, 0.1f)); Set(true); yield return new WaitForSeconds(Random.Range(0.04f, 0.12f)); }
            Set(false);
            if (a) Destroy(a.gameObject);
            yield return new WaitForSeconds(0.9f);
            Set(true);
            lamp.intensity = baseI;
            if (flicker) flicker.enabled = true;
        }
    }
}
