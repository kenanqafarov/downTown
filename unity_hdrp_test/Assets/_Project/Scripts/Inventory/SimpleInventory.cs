using System.Collections.Generic;
using UnityEngine;

namespace DistopiaGames.Stillness.Inventory
{
    /// <summary>
    /// Weight- and slot-limited survival inventory for physical world items.
    /// </summary>
    public class SimpleInventory : MonoBehaviour
    {
        [SerializeField] private int maxSlots = 8;
        [SerializeField] private float maxWeightKg = 15f;

        private readonly List<string> _items = new List<string>();
        public IReadOnlyList<string> Items => _items;
        public float CurrentWeightKg { get; private set; }

        public bool TryAdd(string itemName, float weightKg)
        {
            if (_items.Count >= maxSlots || CurrentWeightKg + weightKg > maxWeightKg) return false;
            _items.Add(itemName);
            CurrentWeightKg += weightKg;
            return true;
        }

        public void LoadItems(List<string> items, float totalWeight)
        {
            _items.Clear();
            if (items != null) _items.AddRange(items);
            CurrentWeightKg = totalWeight;
        }
    }
}
