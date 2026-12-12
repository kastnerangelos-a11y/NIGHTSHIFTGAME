using NightShift.Interaction;
using NightShift.Story;
using UnityEngine;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools
{
    /// <summary>
    /// The daily-routine objects in the flat (3.0): phone on the charger, keyring in the bowl (and where it turns
    /// up on bad nights), wallet, work clothes on the desk chair, photos, payslip, bills, calendar, postcard,
    /// water and coffee. Things that change between nights carry a FamiliarityProp.
    /// </summary>
    public static partial class ApartmentProps
    {
        private static void RoutineProps()
        {
            var g = Group("Routine");
            var prev = Parent; Parent = g;
            var black = PropKit.Black;
            var green = Mat("RigiblickFleeceGreen", new Color(0.07f, 0.27f, 0.17f), 0.3f, 0.05f, 0.5f);

            // Focused restructure: the flat is the way out, not a quest hub. The phone is in your pocket, you wake up
            // dressed; the only pickup is the key ring in the bowl by the door. Everything else here is set dressing.

            // --- charging cable on the nightstand (the phone itself is in your pocket)
            var cable = Box("ChargerCable", new Vector3(1.2f, 0.503f, 6.53f), new Vector3(0.03f, 0.006f, 0.12f), PropKit.WhitePlastic, null, false, false);
            cable.transform.localEulerAngles = new Vector3(0, 15, 0);

            // --- keyring: always in the bowl by the door
            var keys = new GameObject("Keyring").transform; keys.SetParent(g, false); keys.localPosition = new Vector3(0.22f, 0.935f, 1.05f);
            ModelKit.Make("KeyringModel", keys, Vector3.zero, Quaternion.identity, mb => PropModels.Keyring(mb, green), false, false);
            var kc = keys.gameObject.AddComponent<BoxCollider>(); kc.size = new Vector3(0.22f, 0.12f, 0.2f);
            var kp = keys.gameObject.AddComponent<BelongingPickup>();
            Set(kp, "belonging", Belongings.Keys); Set(kp, "displayName", "keys"); Set(kp, "verb", "Take");
            Set(kp, "message", "Keys and wallet. Flat, building entrance, the Rigiblick office.");

            // --- wallet on the coffee table (decoration; it goes with the keys)
            var wallet = Box("Wallet", new Vector3(3.3f, 0.362f, 4.56f), new Vector3(0.1f, 0.022f, 0.08f), Mat("WalletLeather", new Color(0.25f, 0.15f, 0.09f), 0.35f, 0.35f, 0.4f), null, false, false);
            wallet.transform.localEulerAngles = new Vector3(0, -12, 0);

            // --- spare fleece folded on the desk chair (decoration)
            var wc = new GameObject("SpareFleece").transform; wc.SetParent(g, false); wc.localPosition = new Vector3(5.02f, 0.47f, 5.45f); wc.localEulerAngles = new Vector3(0, -100, 0);
            Box("Trousers", new Vector3(0, 0.025f, 0), new Vector3(0.36f, 0.05f, 0.3f), Mat("WorkTrousersDark", new Color(0.07f, 0.07f, 0.09f), 0.3f, 0.05f, 0.4f), wc, false, false);
            Box("Fleece", new Vector3(0.01f, 0.085f, 0.01f), new Vector3(0.38f, 0.07f, 0.32f), green, wc, false, false);
            Box("Logo", new Vector3(-0.08f, 0.124f, -0.06f), new Vector3(0.08f, 0.002f, 0.035f), Mat("LogoWhite", new Color(0.9f, 0.9f, 0.86f), 0.1f, 0.2f), wc, false, false);

            // --- photo frame on the desk (one night it turns up on the office desk at the Rigiblick instead)
            var frame = new GameObject("PhotoFrame").transform; frame.SetParent(g, false); frame.localPosition = new Vector3(5.86f, 0.74f, 4.84f);
            Box("Frame", new Vector3(0, 0.08f, 0), new Vector3(0.015f, 0.16f, 0.12f), PropKit.DarkWood, frame, false, false).transform.localEulerAngles = new Vector3(0, 0, 10);
            Box("Photo", new Vector3(-0.009f, 0.08f, 0), new Vector3(0.002f, 0.13f, 0.095f), Mat("PhotoFaded", new Color(0.55f, 0.6f, 0.62f), 0.1f, 0.2f), frame, false, false).transform.localEulerAngles = new Vector3(0, 0, 10);
            var hide = frame.gameObject.AddComponent<FamiliarityProp>();
            hide.changeKey = "photo_at_station"; hide.kind = FamiliarityProp.Kind.HideWhenActive;

            // --- your own mug on the dish rack (some nights it is on the office desk at work)
            var mug = new GameObject("MyMug").transform; mug.SetParent(g, false); mug.localPosition = new Vector3(2.62f, 0.9f, 0.5f);
            var mugMat = Mat("MugYellowRigi", new Color(0.85f, 0.7f, 0.2f), 0.2f, 0.6f);
            ModelKit.Make("MyMugModel", mug, Vector3.zero, Quaternion.identity, mb => PropModels.Mug(mb, mugMat, false), false, false);
            var mh = mug.gameObject.AddComponent<FamiliarityProp>(); mh.changeKey = "mug_at_station"; mh.kind = FamiliarityProp.Kind.HideWhenActive;

            // --- paperwork, calendar, postcard: set dressing only
            Box("Payslip", new Vector3(5.62f, 0.752f, 5.0f), new Vector3(0.21f, 0.003f, 0.297f), PropKit.Paper, null, false, false).transform.localEulerAngles = new Vector3(0, 84, 0);
            Box("Bill_Krankenkasse", new Vector3(5.45f, 0.755f, 5.15f), new Vector3(0.21f, 0.003f, 0.297f), Mat("PaperPink", new Color(0.86f, 0.78f, 0.76f), 0.15f, 0.05f, 0.3f), null, false, false).transform.localEulerAngles = new Vector3(0, 100, 0);
            var cal = Box("Calendar_December", new Vector3(3.528f, 1.45f, 1.1f), new Vector3(0.01f, 0.42f, 0.3f), PropKit.Paper, null, false, false);
            Box("CalPicture", new Vector3(-0.6f, 0.25f, 0), new Vector3(0.2f, 0.45f, 0.9f), Mat("CalendarLakePhoto", new Color(0.35f, 0.45f, 0.55f), 0.1f, 0.2f), cal.transform, false, false);
            Box("Postcard", new Vector3(3.528f, 1.12f, 0.75f), new Vector3(0.01f, 0.1f, 0.15f), Mat("PostcardBlue", new Color(0.45f, 0.62f, 0.75f), 0.1f, 0.2f), null, false, false);
            Parent = prev;
        }

        private static void SetArray(Object target, string field, Object[] values)
        {
            var so = new UnityEditor.SerializedObject(target);
            var p = so.FindProperty(field);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetStrings(Object target, string field, string[] values)
        {
            var so = new UnityEditor.SerializedObject(target);
            var p = so.FindProperty(field);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).stringValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
