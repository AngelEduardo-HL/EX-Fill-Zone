using System.Collections.Generic;
using UnityEngine;

namespace ExFillZone.Gameplay.Inventory
{
    [DisallowMultipleComponent]
    public sealed class WorldItem : MonoBehaviour
    {
        [Header("Scene Item")]
        [SerializeField] private ItemDefinition definition;
        [SerializeField, Min(1)] private int quantity = 1;
        [SerializeField, Min(0.1f)] private float iconSize = 0.55f;

        private static readonly HashSet<WorldItem> registered = new HashSet<WorldItem>();
        public static IEnumerable<WorldItem> Registered => registered;
        public ItemInstance Item { get; private set; }
        private InventoryGrid attachedGrid;
        private bool consumed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() => registered.Clear();

        private void Awake()
        {
            if (Item == null && definition != null)
            {
                Item = new ItemInstance(definition, quantity);
                Item.TryClaim(this);
            }

            if (Item != null) CreateVisual();
        }

        private void OnEnable()
        {
            if (!consumed && Item != null) registered.Add(this);
        }

        private void OnDisable()
        {
            registered.Remove(this);
            if (!consumed && attachedGrid != null) Detach(attachedGrid);
        }

        public bool IsAttachedTo(InventoryGrid grid) => ReferenceEquals(attachedGrid, grid);

        public bool Attach(InventoryGrid grid)
        {
            if (consumed || Item == null || grid == null || attachedGrid != null || !Item.TryRelease(this)) return false;
            if (!grid.TryAutoPlace(Item))
            {
                Item.TryClaim(this);
                return false;
            }
            attachedGrid = grid;
            return true;
        }

        public bool Detach(InventoryGrid grid)
        {
            if (!ReferenceEquals(attachedGrid, grid)) return false;
            attachedGrid = null;
            if (!grid.TryRemove(Item)) return false;
            return Item.TryClaim(this);
        }

        public void Consume()
        {
            consumed = true;
            attachedGrid = null;
            registered.Remove(this);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        // A newly dropped item already belongs to the nearby grid.
        public static WorldItem Spawn(ItemInstance item, Vector3 position, InventoryGrid grid = null)
        {
            if (item?.Definition == null) return null;
            if ((grid != null && !item.IsOwnedBy(grid)) || (grid == null && item.HasOwner)) return null;

            GameObject root = new GameObject("Ground_" + item.Definition.DisplayName);
            root.SetActive(false);
            root.transform.position = position;
            WorldItem world = root.AddComponent<WorldItem>();
            world.Item = item;
            world.definition = item.Definition;
            world.quantity = item.Quantity;
            world.attachedGrid = grid;
            if (grid == null && !item.TryClaim(world))
            {
                Destroy(root);
                return null;
            }

            root.SetActive(true);
            return world;
        }

        private void CreateVisual()
        {
            // Scene-authored objects can supply their own model.
            if (GetComponentInChildren<Renderer>(true) != null) return;

            if (definition.Icon != null)
            {
                GameObject visual = new GameObject("GroundIcon");
                visual.transform.SetParent(transform, false);
                visual.transform.localPosition = Vector3.up * 0.04f;
                visual.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                SpriteRenderer sprite = visual.AddComponent<SpriteRenderer>();
                sprite.sprite = definition.Icon;
                Vector3 size = sprite.sprite.bounds.size;
                visual.transform.localScale = Vector3.one * (iconSize / Mathf.Max(0.01f, Mathf.Max(size.x, size.y)));
            }
            else
            {
                GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                marker.transform.SetParent(transform, false);
                marker.transform.localPosition = Vector3.up * 0.12f;
                marker.transform.localScale = Vector3.one * 0.24f;
                Collider collider = marker.GetComponent<Collider>();
                collider.enabled = false;
                Destroy(collider);
            }
        }
    }
}
