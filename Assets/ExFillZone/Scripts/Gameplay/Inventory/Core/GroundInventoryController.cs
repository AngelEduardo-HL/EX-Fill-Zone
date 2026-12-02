using System.Collections.Generic;
using UnityEngine;

namespace ExFillZone.Gameplay.Inventory
{
    [DisallowMultipleComponent]
    public sealed class GroundInventoryController : MonoBehaviour
    {
        [SerializeField, Min(0.5f)] private float radius = 4f;
        [SerializeField, Min(0.1f)] private float refreshInterval = 0.2f;

        private readonly Dictionary<ItemInstance, WorldItem> visible = new Dictionary<ItemInstance, WorldItem>();
        private readonly List<ItemInstance> removed = new List<ItemInstance>();
        private Transform player;
        private InventoryGridView view;
        private InventoryDragController drag;
        private InventoryGrid grid;
        private float nextRefresh;
        private int dropIndex;

        public void Bind(Transform playerTransform, InventoryGridView groundView, InventoryDragController dragController, InventoryGrid groundGrid, float pickupRadius)
        {
            player = playerTransform;
            view = groundView;
            drag = dragController;
            grid = groundGrid;
            radius = Mathf.Max(0.5f, pickupRadius);
            if (drag != null) drag.BindGround(this);
        }

        private void Update()
        {
            if (grid == null || player == null || (drag != null && drag.IsDragging)) return;
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + refreshInterval;
            Sync(true);
        }

        // Call after any successful or cancelled inventory transaction, before refreshing UI.
        public void Sync(bool refreshView = false)
        {
            if (grid == null || player == null) return;
            bool changed = false;

            removed.Clear();
            foreach (var pair in visible)
            {
                if (pair.Value == null || !pair.Value.isActiveAndEnabled)
                {
                    if (grid.Contains(pair.Key)) grid.TryRemove(pair.Key);
                    removed.Add(pair.Key);
                    changed = true;
                    continue;
                }

                // Transfer to equipment, a bag or loot grid succeeded: remove the physical object.
                if (!grid.Contains(pair.Key))
                {
                    if (pair.Value.IsAttachedTo(grid)) pair.Value.Consume();
                    removed.Add(pair.Key);
                    changed = true;
                }
            }
            foreach (ItemInstance item in removed) visible.Remove(item);

            // Anything newly transferred into Ground becomes a physical object, exactly once.
            foreach (InventoryPlacement placement in grid.Placements)
            {
                ItemInstance item = placement.Item;
                if (visible.ContainsKey(item)) continue;
                WorldItem world = WorldItem.Spawn(item, FindDropPosition(), grid);
                if (world != null)
                {
                    visible.Add(item, world);
                    changed = true;
                }
            }

            if (drag == null || !drag.IsDragging)
            {
                removed.Clear();
                foreach (var pair in visible)
                {
                    if (IsNearby(pair.Value)) continue;
                    pair.Value.Detach(grid);
                    removed.Add(pair.Key);
                    changed = true;
                }
                foreach (ItemInstance item in removed) visible.Remove(item);

                foreach (WorldItem world in WorldItem.Registered)
                {
                    if (world == null || world.Item == null || visible.ContainsKey(world.Item) || !IsNearby(world)) continue;
                    if (!world.Attach(grid)) continue;
                    visible.Add(world.Item, world);
                    changed = true;
                }
            }

            if (refreshView && changed && view != null) view.Refresh();
        }

        private bool IsNearby(WorldItem world)
        {
            return world != null && world.isActiveAndEnabled && (world.transform.position - player.position).sqrMagnitude <= radius * radius;
        }

        private Vector3 FindDropPosition()
        {
            float angle = dropIndex++ * 2.399963f;
            float distance = Mathf.Min(radius * 0.25f, 0.8f);
            Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
            return FindSurface(player.position + offset);
        }

        public Vector3 FindSurface(Vector3 near)
        {
            Vector3 origin = near + Vector3.up * 0.5f;
            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, 4f, ~WorldItem.GroundLayerMask, QueryTriggerInteraction.Ignore);
            float nearest = float.PositiveInfinity;
            Vector3 result = near - Vector3.up * 0.9f;

            foreach (RaycastHit hit in hits)
            {
                Transform candidate = hit.collider.transform;
                if (candidate == player || candidate.IsChildOf(player) || hit.collider.GetComponentInParent<WorldItem>() != null || hit.collider.GetComponentInParent<ExFillZone.Gameplay.Combat.Damageable>() != null) continue;
                if (hit.normal.y < 0.5f || hit.distance >= nearest) continue;
                nearest = hit.distance;
                result = hit.point;
            }

            return result + Vector3.up * 0.03f;
        }

        private void OnDestroy()
        {
            if (grid == null) return;
            foreach (var pair in visible)
                if (pair.Value != null) pair.Value.Detach(grid);
            visible.Clear();
        }
    }
}
