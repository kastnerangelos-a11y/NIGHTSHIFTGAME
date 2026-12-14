using UnityEngine;

namespace NightShift.World
{
    /// <summary>
    /// Marks an object that sits inside another object on purpose (food on a fridge shelf, dishes in the sink).
    /// The placement test does not count contact with that container as floating or intersecting. No runtime effect.
    /// </summary>
    public class EnvInside : MonoBehaviour
    {
        public Transform container;
    }
}
