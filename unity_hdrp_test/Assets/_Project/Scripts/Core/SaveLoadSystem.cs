using System;
using System.Collections.Generic;
using System.IO;
using DistopiaGames.Stillness.Inventory;
using DistopiaGames.Stillness.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DistopiaGames.Stillness.Core
{
    [Serializable]
    public class SaveData
    {
        public float posX, posY, posZ;
        public float bodyTemp;
        public float inventoryWeight;
        public List<string> items = new List<string>();
    }

    /// <summary>
    /// JSON Save (F5) / Load (F9) persistence for player transform, temperature, and inventory.
    /// </summary>
    public class SaveLoadSystem : MonoBehaviour
    {
        private string SavePath => Path.Combine(Application.persistentDataPath, "stillness_save.json");

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.f5Key.wasPressedThisFrame) Save();
            if (kb.f9Key.wasPressedThisFrame) Load();
        }

        public void Save()
        {
            var player = FindFirstObjectByType<PlayerController>();
            if (player == null) return;
            var cold = player.GetComponent<ColdSurvivalSystem>();
            var inv = player.GetComponent<SimpleInventory>();

            var data = new SaveData
            {
                posX = player.transform.position.x,
                posY = player.transform.position.y,
                posZ = player.transform.position.z,
                bodyTemp = cold != null ? cold.BodyTemperature : 37.0f,
                inventoryWeight = inv != null ? inv.CurrentWeightKg : 0f,
            };
            if (inv != null) data.items.AddRange(inv.Items);
            File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
            Debug.Log($"[SaveLoad] Saved to {SavePath}");
        }

        public void Load()
        {
            if (!File.Exists(SavePath)) return;
            var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
            var player = FindFirstObjectByType<PlayerController>();
            if (player == null || data == null) return;

            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = new Vector3(data.posX, data.posY, data.posZ);
            if (cc != null) cc.enabled = true;

            var cold = player.GetComponent<ColdSurvivalSystem>();
            if (cold != null) cold.SetTemperature(data.bodyTemp);
            var inv = player.GetComponent<SimpleInventory>();
            if (inv != null) inv.LoadItems(data.items, data.inventoryWeight);
            Debug.Log("[SaveLoad] Loaded save state.");
        }
    }
}
