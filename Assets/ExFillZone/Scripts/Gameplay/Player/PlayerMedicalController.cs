using System.Collections.Generic;
using ExFillZone.Gameplay.Inventory;
using ExFillZone.Gameplay.UI;
using UnityEngine;

namespace ExFillZone.Gameplay.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerMedicalController : MonoBehaviour
    {
        [Header("Medical wheel")]
        [SerializeField, Min(40f)] private float wheelRadius = 150f;
        [SerializeField, Min(5f)] private float deadZone = 40f;
        [SerializeField, Min(30f)] private float slotSize = 106f;
        [SerializeField, Min(0.01f)] private float medicalModelSize = 0.35f;
        private static readonly Vector2[] directions = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };
        private readonly List<ItemInstance> options = new List<ItemInstance>(4);
        private CharacterInventory inventory;
        private PlayerHealth health;
        private Transform socket;
        private PlayerCrosshairUI crosshair;
        private ItemInstance selected;
        private GameObject model;
        private bool wheelOpen, wasCursorVisible, clickReady;
        private CursorLockMode previousLock;
        private int hover = -1;
        private float elapsed;
        private Texture2D ring;
        public bool IsWheelOpen => wheelOpen;
        public bool IsEquipped => selected != null;
        public bool BlocksCombat => wheelOpen || IsEquipped;

        public void Bind(CharacterInventory character, PlayerHealth playerHealth, Transform weaponSocket)
        {
            Cancel();
            inventory = character;
            health = playerHealth;
            socket = weaponSocket;
        }

        private bool Valid(ItemInstance item)
        {
            InventoryGrid rig = inventory != null ? inventory.RigInventory : null;
            return item?.Definition != null && item.Definition.IsMedical && item.Quantity > 0 &&
                rig != null && rig.Contains(item) && item.IsOwnedBy(rig) && inventory.MedicalQuickSlots > 0;
        }

        private void RefreshOptions()
        {
            options.Clear();
            InventoryGrid rig = inventory?.RigInventory;
            if (rig == null) return;
            foreach (InventoryPlacement placement in rig.Placements)
                if (Valid(placement.Item)) options.Add(placement.Item);
            options.Sort((a, b) =>
            {
                Vector2Int pa = Vector2Int.zero, pb = Vector2Int.zero;
                foreach (InventoryPlacement p in rig.Placements)
                {
                    if (ReferenceEquals(p.Item, a)) pa = p.Position;
                    if (ReferenceEquals(p.Item, b)) pb = p.Position;
                }
                int y = pa.y.CompareTo(pb.y);
                return y != 0 ? y : pa.x.CompareTo(pb.x);
            });
            int max = inventory.MedicalQuickSlots;
            if (options.Count > max) options.RemoveRange(max, options.Count - max);
        }

        public bool Tick()
        {
            bool wasBusy = BlocksCombat;
            if (inventory == null || health == null || health.IsDead || InventoryMenuController.IsOpen)
            {
                Cancel();
                return wasBusy;
            }
            if (selected != null)
            {
                RefreshOptions();
                if (!Valid(selected) || !options.Contains(selected)) Unequip();
            }
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Alpha2) ||
                Input.GetKeyDown(KeyCode.Keypad1) || Input.GetKeyDown(KeyCode.Keypad2) || Input.GetKeyDown(KeyCode.Escape))
            {
                Cancel();
                return wasBusy;
            }
            if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4))
            {
                if (inventory.MedicalQuickSlots > 0) OpenWheel();
            }
            if (wheelOpen)
            {
                RefreshOptions();
                hover = FindHover();
                if (inventory.MedicalQuickSlots == 0) CloseWheel();
                else if (!Input.GetKey(KeyCode.Alpha4) && !Input.GetKey(KeyCode.Keypad4))
                {
                    ItemInstance choice = hover >= 0 && hover < options.Count ? options[hover] : null;
                    CloseWheel();
                    if (choice != null) Equip(choice);
                }
                return true;
            }
            if (selected == null) return wasBusy;
            if (!Input.GetMouseButton(0))
            {
                clickReady = true;
                elapsed = 0f;
                return true;
            }
            if (!clickReady || health.IsFull) { elapsed = 0f; return true; }
            elapsed += Time.deltaTime;
            if (elapsed >= selected.Definition.MedicalUseSeconds) Complete();
            return true;
        }

        private void OpenWheel()
        {
            if (wheelOpen) return;
            elapsed = 0f;
            clickReady = false;
            wheelOpen = true;
            hover = -1;
            wasCursorVisible = Cursor.visible;
            previousLock = Cursor.lockState;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (crosshair == null) crosshair = FindFirstObjectByType<PlayerCrosshairUI>();
            crosshair?.OnInventoryOpened();
            RefreshOptions();
        }

        private void CloseWheel()
        {
            if (!wheelOpen) return;
            wheelOpen = false;
            Cursor.lockState = previousLock;
            Cursor.visible = wasCursorVisible;
            if (!InventoryMenuController.IsOpen) crosshair?.OnInventoryClosed();
        }

        private int FindHover()
        {
            float scale = Screen.height / 1080f;
            Vector2 delta = (Vector2)Input.mousePosition - new Vector2(Screen.width / 2f, Screen.height / 2f);
            if (delta.magnitude < deadZone * scale) return -1;
            int best = -1;
            float dot = 0.7f;
            for (int i = 0; i < options.Count; i++)
            {
                float candidate = Vector2.Dot(delta.normalized, directions[i]);
                if (candidate > dot) { best = i; dot = candidate; }
            }
            return best;
        }

        private void Equip(ItemInstance item)
        {
            if (!Valid(item)) return;
            Unequip();
            selected = item;
            clickReady = !Input.GetMouseButton(0);
            if (socket == null) return;
            model = new GameObject("MedicalHeld_" + item.Definition.ItemId);
            model.transform.SetParent(socket, false);
            GameObject prefab = item.Definition.EquippedPrefab != null ? item.Definition.EquippedPrefab : item.Definition.WorldPrefab;
            if (prefab != null) WorldItem.CopyVisualTree(prefab.transform, model.transform, true);
            MeshRenderer[] renderers = model.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length == 0)
            {
                GameObject fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fallback.transform.SetParent(model.transform, false);
                fallback.transform.localScale = new Vector3(0.22f, 0.12f, 0.16f);
                Collider collider = fallback.GetComponent<Collider>();
                if (collider != null) { collider.enabled = false; Destroy(collider); }
            }
            else if (item.Definition.EquippedPrefab == null)
            {
                Bounds bounds = renderers[0].bounds;
                foreach (MeshRenderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
                float longest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
                if (longest > 0.001f) model.transform.localScale *= medicalModelSize / longest;
            }
        }

        private void Complete()
        {
            if (!Valid(selected) || health.IsFull) { elapsed = 0f; return; }
            ItemDefinition definition = selected.Definition;
            InventoryGrid rig = inventory.RigInventory;
            if (selected.Quantity == 1 && !rig.TryRemove(selected)) { Unequip(); return; }
            if (selected.RemoveQuantity(1) != 1) { Unequip(); return; }
            float amount = Random.Range(definition.MedicalHealMin, definition.MedicalHealMax);
            health.ApplyMedicalHealing(amount, definition.MedicalEffectType == MedicalEffect.Instant ? 0f : definition.MedicalRegenSeconds);
            Unequip();
            FindFirstObjectByType<InventoryDragController>()?.RefreshInventory();
        }

        private void Unequip()
        {
            selected = null;
            elapsed = 0f;
            clickReady = false;
            if (model != null) { model.SetActive(false); Destroy(model); }
            model = null;
        }

        public void Cancel()
        {
            CloseWheel();
            Unequip();
        }

        private void OnDisable() => Cancel();
        private void OnDestroy() { if (ring != null) Destroy(ring); }

        private void MakeRing()
        {
            if (ring != null) return;
            const int size = 256;
            ring = new Texture2D(size, size, TextureFormat.RGBA32, false);
            ring.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float r = new Vector2(x - 127.5f, y - 127.5f).magnitude;
                    pixels[y * size + x] = r < 125f && r > 43f
                        ? new Color(0.08f, 0.1f, 0.12f, 0.72f)
                        : Color.clear;
                }
            ring.SetPixels(pixels);
            ring.Apply(false, true);
        }

        private static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private static void DrawIcon(Sprite sprite, Rect rect)
        {
            if (sprite == null) return;
            Rect source = sprite.rect;
            float scale = Mathf.Min(rect.width / source.width, rect.height / source.height);
            Rect target = new Rect(rect.center.x - source.width * scale / 2f, rect.center.y - source.height * scale / 2f, source.width * scale, source.height * scale);
            Rect uv = new Rect(source.x / sprite.texture.width, source.y / sprite.texture.height, source.width / sprite.texture.width, source.height / sprite.texture.height);
            GUI.DrawTextureWithTexCoords(target, sprite.texture, uv, true);
        }

        private void OnGUI()
        {
            if (InventoryMenuController.IsOpen || health == null || health.IsDead) return;
            if (!wheelOpen && selected == null && !health.IsRegenerating) return;
            Matrix4x4 previous = GUI.matrix;
            float scale = Mathf.Max(0.3f, Screen.height / 1080f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale, height = Screen.height / scale;
            Vector2 center = new Vector2(width / 2f, height / 2f);
            GUIStyle label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 14, wordWrap = true };
            label.normal.textColor = Color.white;
            if (wheelOpen)
            {
                MakeRing();
                float radius = wheelRadius + slotSize * 0.65f;
                GUI.DrawTexture(new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f), ring);
                GUI.Label(new Rect(center.x - 65, center.y - 35, 130, 70), "MEDICAL\nRelease 4", label);
                for (int i = 0; i < 4; i++)
                {
                    Vector2 d = directions[i];
                    Vector2 p = center + new Vector2(d.x, -d.y) * wheelRadius;
                    Rect rect = new Rect(p.x - slotSize / 2f, p.y - slotSize / 2f, slotSize, slotSize);
                    bool unlocked = i < inventory.MedicalQuickSlots;
                    bool occupied = i < options.Count;
                    Fill(rect, i == hover ? new Color(0.23f, 0.48f, 0.35f, 0.97f) : new Color(0.13f, 0.16f, 0.19f, 0.94f));
                    if (occupied)
                    {
                        ItemInstance item = options[i];
                        DrawIcon(item.Definition.Icon, new Rect(rect.x + 12, rect.y + 8, rect.width - 24, rect.height - 40));
                        GUI.Label(new Rect(rect.x + 2, rect.yMax - 32, rect.width - 4, 30), item.Definition.DisplayName + (item.Quantity > 1 ? " x" + item.Quantity : ""), label);
                    }
                    else GUI.Label(rect, unlocked ? "EMPTY" : "LOCKED", label);
                }
            }
            else if (selected != null)
            {
                Rect panel = new Rect(center.x - 175, height * 0.76f, 350, 64);
                Fill(panel, new Color(0.07f, 0.09f, 0.11f, 0.9f));
                GUI.Label(new Rect(panel.x, panel.y, panel.width, 40), selected.Definition.DisplayName + (health.IsFull ? " — FULL HEALTH" : " — HOLD LMB"), label);
                Rect bar = new Rect(panel.x + 12, panel.y + 43, panel.width - 24, 10);
                Fill(bar, new Color(0.25f, 0.27f, 0.28f));
                Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(elapsed / selected.Definition.MedicalUseSeconds), bar.height), new Color(0.35f, 0.78f, 0.47f));
            }
            if (health.IsRegenerating) GUI.Label(new Rect(center.x - 100, height * 0.84f, 200, 30), "REGENERATING", label);
            GUI.matrix = previous;
        }
    }
}
