using DigitalTwin.Core;
using DigitalTwin.Data;
using DigitalTwin.Views;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DigitalTwin.UI
{
    public sealed class UIPanelManager : MonoBehaviour
    {
        [SerializeField] private ViewController _viewController;
        [SerializeField] private MonoBehaviour _factoryDataSource;
        [SerializeField] private FactoryDashboardPanel _overviewPanel;
        [SerializeField] private FactoryDashboardPanel _interiorPanel;
        [SerializeField] private Button _liftRoofButton;
        [SerializeField] private Button _homeButton;
        [SerializeField] private ZoneDashboardPanel _zonePanel;
        [SerializeField] private CctvInfoBar _cctvBar;
        [SerializeField] private TMP_Text _transitionStatus;

        private const double RefreshIntervalSeconds = 0.25d;

        private IFactoryDataProvider _provider;
        private FactoryDashboardPanel _visiblePanel;
        private double _nextRefreshTime;

        private void OnEnable()
        {
            if (_viewController == null || !HasWiredPanels() ||
                _factoryDataSource is not IFactoryDataProvider provider)
            {
                Debug.LogError("Assign the View Controller, both dashboard panels, their buttons, transition status, and an IFactoryDataProvider component.", this);
                enabled = false;
                return;
            }

            _provider = provider;
            _viewController.Changed += RefreshView;
            _liftRoofButton.onClick.AddListener(_viewController.RequestInterior);
            _homeButton.onClick.AddListener(_viewController.RequestHome);
            if (_cctvBar)
            {
                _cctvBar.Back.onClick.AddListener(_viewController.RequestInterior);
                _cctvBar.Home.onClick.AddListener(_viewController.RequestHome);
            }
            RefreshView();
        }

        private void OnDisable()
        {
            if (_provider == null)
                return;

            _viewController.Changed -= RefreshView;
            _liftRoofButton.onClick.RemoveListener(_viewController.RequestInterior);
            _homeButton.onClick.RemoveListener(_viewController.RequestHome);
            if (_cctvBar)
            {
                _cctvBar.Back.onClick.RemoveListener(_viewController.RequestInterior);
                _cctvBar.Home.onClick.RemoveListener(_viewController.RequestHome);
            }
            if (_zonePanel)
                _zonePanel.Close();
            _visiblePanel = null;
            _provider = null;
        }

        private void Update()
        {
            if (_visiblePanel != null && Time.unscaledTimeAsDouble >= _nextRefreshTime)
                RefreshReadings();
        }

        private bool HasWiredPanels()
        {
            return _overviewPanel != null && _overviewPanel.IsConfigured &&
                _interiorPanel != null && _interiorPanel.IsConfigured &&
                _liftRoofButton != null && _homeButton != null && _transitionStatus != null;
        }

        private void RefreshView()
        {
            ViewState state = _viewController.CurrentState;
            bool busy = _viewController.IsTransitioning;
            _visiblePanel = state switch
            {
                ViewState.Home => _overviewPanel,
                ViewState.Interior => _interiorPanel,
                _ => null
            };

            _overviewPanel.gameObject.SetActive(_visiblePanel == _overviewPanel);
            _interiorPanel.gameObject.SetActive(_visiblePanel == _interiorPanel);
            _liftRoofButton.interactable = !busy;
            _homeButton.interactable = !busy;
            bool showZone = _zonePanel && state == ViewState.Zone && _viewController.CurrentZone != null;
            if (_zonePanel)
            {
                if (showZone)
                    _zonePanel.Present(_viewController.CurrentZone, _provider, _viewController, busy);
                else
                    _zonePanel.Close();
            }
            bool showCctv = _cctvBar && state == ViewState.Cctv && _viewController.CurrentCctv != null;
            if (_cctvBar)
            {
                _cctvBar.gameObject.SetActive(showCctv);
                if (showCctv)
                    _cctvBar.Render(_viewController.CurrentCctv, busy);
            }
            _transitionStatus.gameObject.SetActive(busy && !showZone);

            if (_visiblePanel != null)
                RefreshReadings();
        }

        private void RefreshReadings()
        {
            _visiblePanel.Render(_provider.GetSnapshot());
            _visiblePanel.RenderProduction(_provider);
            _nextRefreshTime = Time.unscaledTimeAsDouble + RefreshIntervalSeconds;
        }
    }
}
