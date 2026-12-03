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
        [SerializeField, Min(0.1f)] private float dropHeight = 0.15f;

        public const string GroundLayerName = "GroundItem";
        public static int GroundLayerMask => LayerMask.GetMask(GroundLayerName);
        private bool spawnedAtSurface;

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

            if (Item != null) CreatePhysicalModel();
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
            root.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            WorldItem world = root.AddComponent<WorldItem>();
            world.Item = item;
            world.definition = item.Definition;
            world.quantity = item.Quantity;
            world.attachedGrid = grid;
            world.spawnedAtSurface = true;
            if (grid == null && !item.TryClaim(world))
            {
                Destroy(root);
                return null;
            }

            root.SetActive(true);
            return world;
        }

        // Do not change actor layers: the AI and existing raycast masks rely on them.
        public static void ExcludeFromActor(Transform actor)
        {
            int mask = GroundLayerMask;
            if (actor == null || mask == 0) return;
            foreach (Collider collider in actor.GetComponentsInChildren<Collider>(true))
            {
                collider.includeLayers = collider.includeLayers.value & ~mask;
                collider.excludeLayers = collider.excludeLayers.value | mask;
                collider.layerOverridePriority = Mathf.Max(collider.layerOverridePriority, 10);
            }
        }

        private void CreatePhysicalModel()
        {
            int layer = LayerMask.NameToLayer(GroundLayerName);
            if (layer < 0)
            {
                Debug.LogError("[WorldItem] Missing GroundItem physics layer.", this);
                return;
            }

            // WorldPrefab is the explicit ground model. Weapons can reuse their equipped mesh.
            // Clone visual components only, never combat scripts, emitters, or nested rigidbodies.
            if (GetComponentInChildren<MeshRenderer>(true) == null)
            {
                GameObject prefab = definition.WorldPrefab != null ? definition.WorldPrefab : definition.EquippedPrefab;
                if (prefab != null) CopyVisualTree(prefab.transform, transform, true);
            }

            MeshRenderer[] renderers = GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0)
            {
                // A temporary physical mesh for definitions without an assigned 3D asset.
                GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                marker.name = "PlaceholderModel";
                marker.transform.SetParent(transform, false);
                Vector2Int size = definition.GridSize;
                marker.transform.localScale = new Vector3(Mathf.Clamp(size.x * 0.12f, 0.12f, 0.65f), 0.12f, Mathf.Clamp(size.y * 0.12f, 0.12f, 0.65f));
                renderers = GetComponentsInChildren<MeshRenderer>(true);
            }

            // Ground geometry gets one lightweight collider, sized from its actual mesh bounds.
            foreach (Collider collider in GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (Transform child in GetComponentsInChildren<Transform>(true)) child.gameObject.layer = layer;

            Bounds bounds = CalculateLocalBounds(renderers);
            BoxCollider box = gameObject.AddComponent<BoxCollider>();
            box.center = bounds.center;
            box.size = new Vector3(Mathf.Max(0.06f, bounds.size.x), Mathf.Max(0.06f, bounds.size.y), Mathf.Max(0.06f, bounds.size.z));

            if (spawnedAtSurface)
                transform.position += Vector3.up * (Mathf.Max(0f, box.size.y * 0.5f - box.center.y) + dropHeight);

            Rigidbody body = GetComponent<Rigidbody>();
            if (body == null) body = gameObject.AddComponent<Rigidbody>();
            body.mass = Mathf.Clamp(Item.TotalWeight, 0.1f, 15f);
            body.useGravity = true;
            body.isKinematic = false;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.linearDamping = 0.5f;
            body.angularDamping = 1f;
        }

        internal static void CopyVisualTree(Transform source, Transform parent, bool root = false)
        {
            if (!source.gameObject.activeSelf) return;

            GameObject visual = new GameObject(root ? "GroundModel" : source.name);
            Transform target = visual.transform;
            target.SetParent(parent, false);
            target.localPosition = root ? Vector3.zero : source.localPosition;
            target.localRotation = source.localRotation;
            target.localScale = source.localScale;

            MeshFilter filter = source.GetComponent<MeshFilter>();
            MeshRenderer renderer = source.GetComponent<MeshRenderer>();
            if (filter != null && filter.sharedMesh != null && renderer != null && renderer.enabled)
            {
                visual.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                MeshRenderer copy = visual.AddComponent<MeshRenderer>();
                copy.sharedMaterials = renderer.sharedMaterials;
                copy.shadowCastingMode = renderer.shadowCastingMode;
                copy.receiveShadows = renderer.receiveShadows;
            }

            foreach (Transform child in source) CopyVisualTree(child, target);
        }

        private Bounds CalculateLocalBounds(MeshRenderer[] renderers)
        {
            Bounds result = new Bounds(Vector3.zero, Vector3.one * 0.1f);
            bool initialized = false;

            foreach (MeshRenderer renderer in renderers)
            {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                Bounds meshBounds = renderer.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 point = meshBounds.center + Vector3.Scale(meshBounds.extents,
                        new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    point = transform.InverseTransformPoint(renderer.transform.TransformPoint(point));
                    if (!initialized)
                    {
                        result = new Bounds(point, Vector3.zero);
                        initialized = true;
                    }
                    else result.Encapsulate(point);
                }
            }

            return result;
        }
    }
}
