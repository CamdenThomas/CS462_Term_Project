using System.Collections.Generic;
using TMPro;
using UnityEngine;
using TroUble.Data;
using TroUble.Events;

namespace TroUble.UI {
    /// <summary>"Carrying: Cookie, Trash bag" in the corner while the player holds anything.</summary>
    public class CarryingUI : MonoBehaviour {
        [SerializeField] private InventoryChannel inventoryChanged;
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text label;

        private void OnEnable() {
            inventoryChanged.Subscribe( OnInventory );
            root.SetActive( false );
        }

        private void OnDisable() { inventoryChanged.Unsubscribe( OnInventory ); }

        private void OnInventory( List<ItemData> items ) {
            List<string> names = new();
            foreach ( ItemData item in items ) { names.Add( item.DisplayName ); }
            root.SetActive( names.Count > 0 );
            label.text = $"Carrying: {string.Join( ", ", names )}";
        }
    }
}
