using System;
using DigitalTwin.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DigitalTwin.UI
{
    public sealed class FactoryProductionPanel : MonoBehaviour
    {
        [Serializable]
        private sealed class OutputRow
        {
            [SerializeField] private TMP_Text _label;
            [SerializeField] private TMP_Text _value;
            [SerializeField] private Image _bar;

            internal bool ValidateReferences(FactoryProductionPanel owner, int index)
            {
                string row = $"_output[{index}]";
                return ReferenceValidation.Required(owner, _label, $"{row}.{nameof(_label)}") &
                    ReferenceValidation.Required(owner, _value, $"{row}.{nameof(_value)}") &
                    ReferenceValidation.Required(owner, _bar, $"{row}.{nameof(_bar)}");
            }

            public void Render(ZoneProductionSnapshot zone, int max)
            {
                _label.text = zone.DisplayName;
                _value.text = zone.PiecesToday.ToString("N0");
                _bar.fillAmount = max > 0 ? (float)zone.PiecesToday / max : 0f;
            }
        }

        [SerializeField] private TMP_Text _production;
        [SerializeField] private TMP_Text _efficiency;
        [SerializeField] private TMP_Text _power;
        [SerializeField] private TMP_Text _alerts;
        [SerializeField] private TMP_Text _target;
        [SerializeField] private Image _progress;
        [SerializeField] private TMP_Text _machineTotal;
        [SerializeField] private TMP_Text[] _counts;
        [SerializeField] private ProductionChartGraphic _donut;
        [SerializeField] private OutputRow[] _output;

        private FactoryProductionSnapshot _shown;
        private bool? _referencesValid;

        private bool ValidateReferences()
        {
            bool valid = ReferenceValidation.Required(this, _production, nameof(_production)) &
                ReferenceValidation.Required(this, _efficiency, nameof(_efficiency)) &
                ReferenceValidation.Required(this, _power, nameof(_power)) &
                ReferenceValidation.Required(this, _alerts, nameof(_alerts)) &
                ReferenceValidation.Required(this, _target, nameof(_target)) &
                ReferenceValidation.Required(this, _progress, nameof(_progress)) &
                ReferenceValidation.Required(this, _machineTotal, nameof(_machineTotal)) &
                ReferenceValidation.Required(this, _donut, nameof(_donut));
            if (_counts == null || _counts.Length != 4)
                valid = ReferenceValidation.Error(this, nameof(_counts), "must contain 4 labels");
            else
                for (int i = 0; i < _counts.Length; i++)
                    valid &= ReferenceValidation.Required(this, _counts[i], $"{nameof(_counts)}[{i}]");

            if (_output == null || _output.Length == 0)
                return ReferenceValidation.Error(this, nameof(_output), "must contain output rows");
            for (int i = 0; i < _output.Length; i++)
                valid &= _output[i] == null
                    ? ReferenceValidation.Error(this, $"{nameof(_output)}[{i}]", "is not assigned")
                    : _output[i].ValidateReferences(this, i);
            return valid;
        }

        public void Render(FactoryProductionSnapshot snapshot)
        {
            if (!(_referencesValid ??= ValidateReferences()) || snapshot == null || ReferenceEquals(_shown, snapshot))
                return;

            _shown = snapshot;
            _production.text = snapshot.PiecesToday.ToString("N0");
            _efficiency.text = $"{snapshot.EfficiencyPercent:F1}%";
            _power.text = $"{snapshot.PowerKilowatts:F1} kW";
            _alerts.text = snapshot.ActiveAlerts.ToString("N0");
            float progress = snapshot.DailyTarget > 0 ? (float)snapshot.PiecesToday / snapshot.DailyTarget : 0f;
            _target.text = $"{snapshot.PiecesToday:N0} / {snapshot.DailyTarget:N0} pcs ({progress:P0})";
            _progress.fillAmount = Mathf.Clamp01(progress);

            var machines = snapshot.Machines;
            _machineTotal.text = machines.Total.ToString("N0");
            _counts[0].SetText("{0}", machines.Running);
            _counts[1].SetText("{0}", machines.Idle);
            _counts[2].SetText("{0}", machines.Fault);
            _counts[3].SetText("{0}", machines.Offline);
            _donut.ShowDonut(machines);

            int max = 0;
            foreach (var zone in snapshot.Zones)
                max = Mathf.Max(max, zone.PiecesToday);
            for (int i = 0; i < _output.Length; i++)
            {
                bool visible = i < snapshot.Zones.Count;
                if (visible)
                    _output[i].Render(snapshot.Zones[i], max);
            }
        }
    }
}
