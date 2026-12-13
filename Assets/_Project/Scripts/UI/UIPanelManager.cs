using DigitalTwin.Core;
using DigitalTwin.Data;
using DigitalTwin.Views;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DigitalTwin.UI
{
    // Wires navigation controls and refreshes the dashboard for the current view.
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
        private bool _zoneReady;
        private bool _cctvReady;

        private void OnEnable()
        {
            if (!HasWiredPanels())
            {
                enabled = false;
                return;
            }

            _zoneReady = ReferenceValidation.Required(this, _zonePanel, nameof(_zonePanel)) &&
                _zonePanel.ValidateReferences();
            _cctvReady = ReferenceValidation.Required(this, _cctvBar, nameof(_cctvBar)) &&
                _cctvBar.ValidateReferences(this);
            _viewController.SetDestinationPanels(_zoneReady ? _zonePanel : null, _cctvReady ? _cctvBar : null);
            _provider = (IFactoryDataProvider)_factoryDataSource;
            _viewController.Changed += RefreshView;
            _liftRoofButton.onClick.AddListener(_viewController.RequestInterior);
            _homeButton.onClick.AddListener(_viewController.RequestHome);
            if (_cctvReady)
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

            if (_viewController)
                _viewController.SetDestinationPanels(null, null);
            _viewController.Changed -= RefreshView;
            _liftRoofButton.onClick.RemoveListener(_viewController.RequestInterior);
            _homeButton.onClick.RemoveListener(_viewController.RequestHome);
            if (_cctvReady && _cctvBar)
            {
                if (_cctvBar.Back)
                    _cctvBar.Back.onClick.RemoveListener(_viewController.RequestInterior);
                if (_cctvBar.Home)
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
            bool valid = ReferenceValidation.Required(this, _viewController, nameof(_viewController)) &
                ReferenceValidation.Required(this, _liftRoofButton, nameof(_liftRoofButton)) &
                ReferenceValidation.Required(this, _homeButton, nameof(_homeButton)) &
                ReferenceValidation.Required(this, _transitionStatus, nameof(_transitionStatus)) &
                (ReferenceValidation.Required(this, _overviewPanel, nameof(_overviewPanel)) &&
                    _overviewPanel.ValidateReferences(this, nameof(_overviewPanel))) &
                (ReferenceValidation.Required(this, _interiorPanel, nameof(_interiorPanel)) &&
                    _interiorPanel.ValidateReferences(this, nameof(_interiorPanel))) &
                ReferenceValidation.Required(this, _factoryDataSource, nameof(_factoryDataSource));
            if (_factoryDataSource && _factoryDataSource is not IFactoryDataProvider)
                valid = ReferenceValidation.Error(this, nameof(_factoryDataSource), "must implement IFactoryDataProvider");
            return valid;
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
            bool showZone = _zoneReady && _zonePanel && state == ViewState.Zone && _viewController.CurrentZone != null;
            if (_zonePanel)
            {
                if (showZone)
                    _zonePanel.Present(_viewController.CurrentZone, _provider, _viewController, busy);
                else
                    _zonePanel.Close();
            }
            bool showCctv = _cctvReady && _cctvBar && state == ViewState.Cctv && _viewController.CurrentCctv != null;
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
