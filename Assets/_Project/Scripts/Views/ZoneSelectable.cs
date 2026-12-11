using DigitalTwin.Data;
using UnityEngine;

namespace DigitalTwin.Views
{
    [DisallowMultipleComponent, RequireComponent(typeof(BoxCollider))]
    public sealed class ZoneSelectable : MonoBehaviour
    {
        [SerializeField] private ZoneDefinition _zone;

        public ZoneDefinition Zone => _zone;
    }
}
