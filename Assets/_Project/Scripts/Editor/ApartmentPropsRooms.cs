using NightShift.Apartment;
using NightShift.Audio;
using NightShift.Interaction;
using UnityEngine;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools
{
    /// <summary>Kitchen, bathroom and entrance of the flat.</summary>
    public static partial class ApartmentProps
    {
        // kitchen and bathroom: ApartmentPropsEnv.cs (Blender environment library)

        // ------------------------------------------------------------------ entrance

        private static void Entrance()
        {
            var g = Group("Entrance");
            var prev = Parent; Parent = g;

            // Shoe cabinet with key bowl and mail, coat hooks above
            Box("ShoeCabinet", new Vector3(0.22f, 0.45f, 1.22f), new Vector3(0.3f, 0.9f, 0.6f), PropKit.DarkWood);
            var bowlMat = Mat("BowlGlazeBlue", new Color(0.25f, 0.38f, 0.55f), 0.12f, 0.75f);
            ModelKit.Make("KeyBowl", g, new Vector3(0.22f, 0.9f, 1.05f), Quaternion.identity, mb => PropModels.Bowl(mb, bowlMat), false);
            // (the keyring itself is a BelongingPickup, see ApartmentRoutineProps)
            Box("Mail", new Vector3(0.22f, 0.915f, 1.35f), new Vector3(0.16f, 0.02f, 0.23f), PropKit.Paper, null, false, false);
            for (int i = 0; i < 4; i++) PropKit.PaperSheet(g, new Vector3(0.22f + i * 0.01f, 0.92f + i * 0.003f, 1.32f), 0.15f);

            var hookRail = Box("CoatHookRail", new Vector3(0.075f, 1.7f, 1.15f), new Vector3(0.02f, 0.08f, 0.7f), PropKit.DarkWood, null, true, false);
            for (int i = 0; i < 4; i++) Box("Hook", new Vector3(0.1f, 1.68f, 0.88f + i * 0.18f), new Vector3(0.04f, 0.02f, 0.02f), PropKit.Chrome, null, true, false);
            PropKit.Jacket(g, new Vector3(0.15f, 1.65f, 0.9f), 90, new Color(0.15f, 0.17f, 0.2f));
            PropKit.Jacket(g, new Vector3(0.15f, 1.65f, 1.25f), 90, new Color(0.35f, 0.15f, 0.12f));
            var vest = Box("WorkVest", new Vector3(0.14f, 1.35f, 1.45f), new Vector3(0.06f, 0.55f, 0.38f), Mat("VestStationRed", new Color(0.6f, 0.15f, 0.12f), 0.3f, 0.1f), null, false);
            vest.AddComponent<ExamineInteractable>().Configure("work vest", "Look at", "Rigiblick Tankstelle. Your name tag is still clipped on, but the letters have worn off.");

            PropKit.Shoes(g, new Vector3(0.55f, 0, 0.6f), 10);
            Familiar(g.GetChild(g.childCount - 1), "shoes_paired", new Vector3(0.3f, 0, 0.32f), Vector3.zero);
            PropKit.Shoes(g, new Vector3(0.9f, 0, 0.5f), -20);
            Familiar(g.GetChild(g.childCount - 1), "shoes_paired", new Vector3(0.62f, 0, 0.32f), Vector3.zero);
            Prim(PrimitiveType.Cylinder, "Umbrella", new Vector3(1.4f, 0.45f, 0.2f), new Vector3(0.05f, 0.45f, 0.05f), Mat("UmbrellaBlack", new Color(0.08f, 0.08f, 0.1f), 0.2f, 0.4f), null, new Vector3(6, 0, 4), false);

            // Intercom and fuse box - both will matter later
            var intercom = Box("Intercom", new Vector3(1.6f, 1.45f, 0.075f), new Vector3(0.1f, 0.2f, 0.03f), PropKit.WhitePlastic, null, false);
            Box("Intercom_Handset", new Vector3(0, 0.1f, -0.9f), new Vector3(0.6f, 0.75f, 0.8f), PropKit.WhitePlastic, intercom.transform, false, false);
            intercom.AddComponent<ExamineInteractable>().Configure("intercom", "Use", "You lift the handset. Rain, a car passing on Luzernerstrasse. Nobody is at the door downstairs.");
            var fuse = Box("FuseBox", new Vector3(3.528f, 1.8f, 0.6f), new Vector3(0.02f, 0.4f, 0.3f), Mat("FuseBoxGrey", new Color(0.55f, 0.56f, 0.55f), 0.3f, 0.3f), null, false);
            fuse.AddComponent<ExamineInteractable>().Configure("fuse box", "Open", "Six old fuses, neatly labelled by a previous tenant.");

            Parent = prev;
        }
    }
}
