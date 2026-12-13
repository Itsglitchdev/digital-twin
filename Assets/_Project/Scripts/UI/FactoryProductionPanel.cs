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

        public void Render(FactoryProductionSnapshot snapshot)
        {
            if (snapshot == null || ReferenceEquals(_shown, snapshot))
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
