using UnityEngine;

namespace DigitalTwin.UI
{
    internal static class ReferenceValidation
    {
        internal static bool Required(MonoBehaviour owner, Object reference, string field)
        {
            return reference || Error(owner, field, "is not assigned");
        }

        internal static bool Error(MonoBehaviour owner, string field, string problem)
        {
            Debug.LogError($"{owner.GetType().Name}: {field} {problem} on {owner.name}", owner);
            return false;
        }
    }
}
