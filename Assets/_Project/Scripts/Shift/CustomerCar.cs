using System.Collections;
using System.Collections.Generic;
using NightShift.Audio;
using UnityEngine;

namespace NightShift.Shift
{
    /// <summary>
    /// A customer's car: drives in off Luzernerstrasse with headlights on, stops at a pump, the driver walks
    /// into the shop; when they come back the car drives off again. Built from primitives at runtime.
    /// </summary>
    public class CustomerCar : MonoBehaviour
    {
        private static readonly int GroundMask = ~(1 << Customer.NpcLayer);

        private CustomerProfile profile;
        private Material mat, lightMat, tailMat;
        private AudioSource engine;
        private Light[] headlights;
        private readonly List<Transform> wheels = new List<Transform>();
        private bool customerBack;
        private float speed;

        public Vector3 DoorPoint => transform.position - transform.right * 1.25f + transform.forward * 0.4f;

        public static CustomerCar Spawn(CustomerProfile p, Material mat, Material lightMat, Material tailMat)
        {
            var nav = ShopNav.Instance;
            var a = nav.P("CarRoadA"); var b = nav.P("CarTurnIn");
            var go = new GameObject("Car_" + p.name);
            go.layer = Customer.NpcLayer;
            go.transform.SetPositionAndRotation(a, Quaternion.LookRotation(Flat(b - a)));
            var car = go.AddComponent<CustomerCar>();
            car.profile = p; car.mat = mat; car.lightMat = lightMat; car.tailMat = tailMat;
            car.Build();
            return car;
        }

        private static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude < 1e-4f ? Vector3.forward : v.normalized; }

        private Transform Part(PrimitiveType t, Vector3 pos, Vector3 scale, Color c, Material m = null, Vector3? euler = null)
        {
            var g = GameObject.CreatePrimitive(t);
            g.layer = Customer.NpcLayer;
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(transform, false);
            g.transform.localPosition = pos; g.transform.localScale = scale;
            if (euler.HasValue) g.transform.localEulerAngles = euler.Value;
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = m ?? mat;
            if (m == null) { var mpb = new MaterialPropertyBlock(); mpb.SetColor("_Color", c); r.SetPropertyBlock(mpb); }
            return g.transform;
        }

        private void Build()
        {
            var body = profile.carColor;
            var dark = new Color(0.04f, 0.045f, 0.05f);
            Part(PrimitiveType.Cube, new Vector3(0, 0.62f, 0), new Vector3(1.78f, 0.62f, 4.3f), body);                   // lower body
            Part(PrimitiveType.Cube, new Vector3(0, 1.17f, -0.25f), new Vector3(1.58f, 0.5f, 2.3f), body * 0.95f);        // cabin
            Part(PrimitiveType.Cube, new Vector3(0, 1.17f, 0.92f), new Vector3(1.5f, 0.44f, 0.05f), dark, null, new Vector3(-28, 0, 0)); // windscreen
            Part(PrimitiveType.Cube, new Vector3(0, 1.17f, -1.42f), new Vector3(1.5f, 0.42f, 0.05f), dark, null, new Vector3(25, 0, 0)); // rear window
            Part(PrimitiveType.Cube, new Vector3(0.795f, 1.17f, -0.25f), new Vector3(0.02f, 0.38f, 2.1f), dark);           // side windows
            Part(PrimitiveType.Cube, new Vector3(-0.795f, 1.17f, -0.25f), new Vector3(0.02f, 0.38f, 2.1f), dark);
            Part(PrimitiveType.Cube, new Vector3(0, 0.42f, 2.17f), new Vector3(1.7f, 0.18f, 0.08f), dark);                 // bumpers
            Part(PrimitiveType.Cube, new Vector3(0, 0.42f, -2.17f), new Vector3(1.7f, 0.18f, 0.08f), dark);
            Part(PrimitiveType.Cube, new Vector3(0, 0.58f, -2.17f), new Vector3(0.52f, 0.11f, 0.02f), new Color(0.9f, 0.9f, 0.85f)); // plate
            foreach (var x in new[] { -0.92f, 0.92f })
                Part(PrimitiveType.Cube, new Vector3(x * 0.98f, 1.0f, 0.75f), new Vector3(0.12f, 0.08f, 0.16f), body * 0.8f);  // mirrors
            foreach (var x in new[] { -0.82f, 0.82f })
            foreach (var z in new[] { -1.35f, 1.35f })
                wheels.Add(Part(PrimitiveType.Cylinder, new Vector3(x, 0.33f, z), new Vector3(0.64f, 0.11f, 0.64f), new Color(0.06f, 0.06f, 0.06f), null, new Vector3(0, 0, 90)));
            // lights
            headlights = new Light[2];
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.62f : 0.62f;
                Part(PrimitiveType.Cube, new Vector3(x, 0.72f, 2.16f), new Vector3(0.36f, 0.12f, 0.04f), Color.white, lightMat);
                Part(PrimitiveType.Cube, new Vector3(x, 0.74f, -2.16f), new Vector3(0.34f, 0.12f, 0.04f), Color.white, tailMat);
                var l = new GameObject("Headlight").AddComponent<Light>();
                l.transform.SetParent(transform, false);
                l.transform.localPosition = new Vector3(x, 0.72f, 2.25f);
                l.transform.localRotation = Quaternion.Euler(6f, 0, 0);
                l.type = LightType.Spot; l.range = 28f; l.spotAngle = 55f; l.intensity = 2.2f; l.color = new Color(1f, 0.95f, 0.85f);
                l.shadows = i == 0 ? LightShadows.Soft : LightShadows.None;
                headlights[i] = l;
            }
            var tail = new GameObject("TailGlow").AddComponent<Light>();
            tail.transform.SetParent(transform, false);
            tail.transform.localPosition = new Vector3(0, 0.75f, -2.6f);
            tail.type = LightType.Point; tail.range = 3.5f; tail.intensity = 0.8f; tail.color = new Color(1f, 0.1f, 0.05f);

            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.8f, 0); col.size = new Vector3(1.8f, 1.4f, 4.3f);
            // once parked, the car is cut out of the navmesh: people walk round it
            var ob = gameObject.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            ob.shape = UnityEngine.AI.NavMeshObstacleShape.Box; ob.center = col.center; ob.size = new Vector3(2.0f, 1.4f, 4.5f);
            ob.carving = true; ob.carveOnlyStationary = true; ob.carvingTimeToStationary = 0.3f;

            engine = gameObject.AddComponent<AudioSource>();
            engine.clip = ProceduralAudio.Engine(); engine.loop = true; engine.spatialBlend = 1f;
            engine.rolloffMode = AudioRolloffMode.Linear; engine.maxDistance = 45f; engine.minDistance = 3f; engine.volume = 0.5f;
            engine.Play();
        }

        private IEnumerator Start()
        {
            var nav = ShopNav.Instance;
            yield return Drive(nav.Route("CarTurnIn", "CarPumpApproach", "CarPump"), 11f, true);
            // park: engine off, lights off, driver gets out
            engine.Stop();
            SFX.Play(ProceduralAudio.Click(), transform.position, 0.6f);
            foreach (var l in headlights) l.enabled = false;
            yield return new WaitForSeconds(1.2f);
            SFX.Play(ProceduralAudio.Knock(), transform.position, 0.25f, 0.2f); // door shuts
            var spawner = CustomerSpawner.Instance;
            Customer.Spawn(profile, DoorPoint, transform.rotation, spawner ? spawner.NpcMaterial : mat, this);
            while (!customerBack) yield return null;
            SFX.Play(ProceduralAudio.Knock(), transform.position, 0.25f, 0.2f);
            yield return new WaitForSeconds(1.5f);
            engine.Play();
            foreach (var l in headlights) l.enabled = true;
            yield return new WaitForSeconds(1.0f);
            yield return Drive(nav.Route("CarPumpExit", "CarTurnOut", "CarExit", "CarRoadB"), 13f, false);
            Destroy(gameObject);
        }

        public void CustomerReturned() => customerBack = true;

        private IEnumerator Drive(List<Vector3> pts, float maxSpeed, bool stopAtEnd)
        {
            for (int i = 0; i < pts.Count; i++)
            {
                bool last = i == pts.Count - 1;
                var target = pts[i];
                float timeout = 40f;
                while (timeout > 0f)
                {
                    timeout -= Time.deltaTime;
                    var to = target - transform.position; to.y = 0;
                    float dist = to.magnitude;
                    if ((!last && dist < 3.0f) || (last && dist < 0.35f)) break;
                    float limit = last && stopAtEnd ? Mathf.Clamp(dist * 0.9f, 0.6f, maxSpeed) : (pts.Count - i <= 2 && !stopAtEnd ? maxSpeed : Mathf.Min(maxSpeed, 5.5f));
                    if (i == 0 && stopAtEnd) limit = Mathf.Min(limit, 6f + dist * 0.15f);
                    speed = Mathf.MoveTowards(speed, limit, 4f * Time.deltaTime);
                    var want = Quaternion.LookRotation(Flat(to));
                    float turn = Mathf.Lerp(30f, 85f, Mathf.Clamp01(speed / 6f));
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, want, turn * Time.deltaTime);
                    if (Quaternion.Angle(transform.rotation, want) > 70f) speed = Mathf.Min(speed, 2.5f);
                    transform.position += transform.forward * speed * Time.deltaTime;
                    Ground();
                    foreach (var w in wheels) w.Rotate(Vector3.up, speed * Time.deltaTime / 0.32f * Mathf.Rad2Deg, Space.Self);
                    engine.pitch = 0.8f + speed * 0.06f;
                    yield return null;
                }
            }
            if (stopAtEnd) speed = 0f;
        }

        private void Ground()
        {
            var p = transform.position;
            if (Physics.Raycast(p + Vector3.up * 4f, Vector3.down, out var hit, 10f, GroundMask, QueryTriggerInteraction.Ignore))
                transform.position = new Vector3(p.x, Mathf.Lerp(p.y, hit.point.y, 0.3f), p.z);
        }
    }
}
