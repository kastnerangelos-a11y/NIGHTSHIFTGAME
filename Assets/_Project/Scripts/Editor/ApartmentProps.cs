using NightShift.Apartment;
using NightShift.Interaction;
using UnityEngine;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Furniture, clutter and interactables for the flat. Living room here;
    /// kitchen, bathroom and entrance in ApartmentPropsRooms.cs.
    /// </summary>
    public static partial class ApartmentProps
    {
        public static void Build()
        {
            var props = Group("Props");
            var prev = Parent; Parent = props;
            LivingRoom();
            Kitchen();
            Bathroom();
            Entrance();
            RoutineProps();
            Parent = prev;
        }

        /// <summary>Marks a prop as one that is different on nights where the change key is active.</summary>
        private static Story.FamiliarityProp Familiar(Transform t, string key, Vector3 changedPos, Vector3 changedEuler,
            Story.FamiliarityProp.Kind kind = Story.FamiliarityProp.Kind.Move)
        {
            var f = t.gameObject.AddComponent<Story.FamiliarityProp>();
            f.changeKey = key; f.kind = kind; f.changedLocalPosition = changedPos; f.changedLocalEuler = changedEuler;
            foreach (var tr in t.GetComponentsInChildren<Transform>(true)) UnityEditor.GameObjectUtility.SetStaticEditorFlags(tr.gameObject, 0);
            return f;
        }

        // bed-sitting room and entrance: ApartmentPropsLiving.cs (Blender environment library)

        // ------------------------------------------------------------------ shared helpers

        private static void PeelingPaint(Vector3 pos, Vector3 euler)
        {
            var flap = Box("PeelingPaint", pos, new Vector3(0.3f, 0.45f, 0.004f), Mat("WallRaufaser", Color.white), null, false, false);
            flap.transform.localEulerAngles = euler + new Vector3(-12, 0, 4);
        }

        private static void Examine(GameObject go, string name, string verb, string text)
        {
            if (!go.GetComponent<Collider>())
            {
                var bc = go.AddComponent<BoxCollider>();
                // Group objects without their own mesh: fit the collider around the children.
                var rs = go.GetComponentsInChildren<Renderer>();
                if (go.GetComponent<Renderer>() == null && rs.Length > 0)
                {
                    var b = rs[0].bounds;
                    foreach (var r in rs) b.Encapsulate(r.bounds);
                    bc.center = go.transform.InverseTransformPoint(b.center);
                    var s = go.transform.InverseTransformVector(b.size);
                    bc.size = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)) + Vector3.one * 0.02f;
                }
            }
            go.AddComponent<ExamineInteractable>().Configure(name, verb, text);
        }
    }
}
