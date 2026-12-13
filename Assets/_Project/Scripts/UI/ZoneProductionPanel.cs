using DigitalTwin.Data;
using TMPro;
using UnityEngine;

namespace DigitalTwin.UI
{
    public sealed class ZoneProductionPanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text[] _counts;
        [SerializeField] private TMP_Text _rate;
        [SerializeField] private ProductionChartGraphic _sparkline;
        [SerializeField] private TMP_Text _temperature;
        [SerializeField] private TMP_Text _vibration;
        [SerializeField] private TMP_Text _power;

        private ZoneProductionSnapshot _shown;
        private bool? _referencesValid;

        private bool ValidateReferences()
        {
            bool valid = ReferenceValidation.Required(this, _rate, nameof(_rate)) &
                ReferenceValidation.Required(this, _sparkline, nameof(_sparkline)) &
                ReferenceValidation.Required(this, _temperature, nameof(_temperature)) &
                ReferenceValidation.Required(this, _vibration, nameof(_vibration)) &
                ReferenceValidation.Required(this, _power, nameof(_power));
            if (_counts == null || _counts.Length != 5)
                return ReferenceValidation.Error(this, nameof(_counts), "must contain 5 labels");
            for (int i = 0; i < _counts.Length; i++)
                valid &= ReferenceValidation.Required(this, _counts[i], $"{nameof(_counts)}[{i}]");
            return valid;
        }

        public void Render(ZoneProductionSnapshot snapshot)
        {
            if (!(_referencesValid ??= ValidateReferences()) || snapshot == null || ReferenceEquals(_shown, snapshot))
                return;

            _shown = snapshot;
            var machines = snapshot.Machines;
            _counts[0].SetText("{0}", machines.Total);
            _counts[1].SetText("{0}", machines.Running);
            _counts[2].SetText("{0}", machines.Idle);
            _counts[3].SetText("{0}", machines.Fault);
            _counts[4].SetText("{0}", machines.Offline);
            _rate.text = $"{snapshot.RatePerHour:F0} pcs/hr";
            _temperature.text = $"{snapshot.TemperatureCelsius:F1} °C";
            _vibration.text = machines.Total > 0 ? $"{snapshot.VibrationMmPerSecond:F2} mm/s" : "--";
            _power.text = $"{snapshot.PowerKilowatts:F1} kW";
            _sparkline.ShowSparkline(snapshot.RateHistory);
        }
    }
}
