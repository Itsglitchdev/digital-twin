using DigitalTwin.Cctv;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DigitalTwin.UI
{
    public sealed class CctvInfoBar : MonoBehaviour
    {
        [SerializeField] private TMP_Text _cameraName;
        [SerializeField] private Button _back;
        [SerializeField] private Button _home;

        public Button Back => _back;
        public Button Home => _home;

        internal bool ValidateReferences(UIPanelManager owner)
        {
            return ReferenceValidation.Required(owner, _cameraName, $"_cctvBar.{nameof(_cameraName)}") &
                ReferenceValidation.Required(owner, _back, $"_cctvBar.{nameof(_back)}") &
                ReferenceValidation.Required(owner, _home, $"_cctvBar.{nameof(_home)}");
        }

        public void Render(CctvPointDefinition point, bool busy)
        {
            _cameraName.text = point.DisplayName;
            _back.interactable = !busy;
            _home.interactable = !busy;
        }
    }
}
