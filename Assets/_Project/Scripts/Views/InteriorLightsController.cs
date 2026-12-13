using UnityEngine;

namespace DigitalTwin.Views
{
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
