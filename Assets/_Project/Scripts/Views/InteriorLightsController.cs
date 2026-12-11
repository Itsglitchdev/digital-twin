using UnityEngine;

namespace DigitalTwin.Views
{
    // Switches the assigned interior light rig on or off as a group
    public sealed class InteriorLightsController : MonoBehaviour
    {
        [SerializeField] private GameObject _lightSwitch;

        public bool IsConfigured => _lightSwitch != null;

        public void SetLit(bool lit)
        {
            _lightSwitch.SetActive(lit);
        }
    }
}
