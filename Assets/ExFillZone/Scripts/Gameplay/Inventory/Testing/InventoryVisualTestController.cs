using ExFillZone.Gameplay.Player;
using ExFillZone.Gameplay.GameFlow;
using UnityEngine;

namespace ExFillZone.Gameplay.Inventory
{
    [RequireComponent(typeof(CharacterInventory))]
    public sealed class InventoryVisualTestController : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private PlayerInventoryPanelsUI playerPanels;
        [SerializeField] private PlayerEquipmentPanelUI equipmentPanel;
        [SerializeField] private InventoryGridView groundView;
        [SerializeField] private InventoryDragController dragController;

        [Header("Playtest loadout")]
        [SerializeField] private bool playtestMode = true;
        [SerializeField] private ItemDefinition starterWeapon;
        [SerializeField, Min(0)] private int spareMagazines = 2;

        [Header("Test Items")]
        [SerializeField] private ItemDefinition rifleDefinition;
        [SerializeField] private ItemDefinition medkitDefinition;
        [SerializeField] private ContainerDefinition rigDefinition;
        [SerializeField] private ContainerDefinition backpackDefinition;
        [SerializeField] private ArmorDefinition helmetDefinition;
        [SerializeField] private ArmorDefinition bodyArmorDefinition;

        [Header("Physical Ground")]
        [SerializeField, Min(0.5f)] private float groundRadius = 4f;
        [SerializeField] private bool spawnTestCatalog = true;
        [SerializeField] private GroundTestCatalog testCatalog;

        private GroundInventoryController groundController;
        private CharacterInventory character;
        private InventoryGrid ground;
        private ItemInstance rigItem;
        private ItemInstance backpackItem;
        private ItemInstance helmetItem;
        private ItemInstance bodyArmorItem;

        private void Start()
        {
            if (playtestMode) { StartPlaytest(); return; }
            if (playerPanels == null || equipmentPanel == null || groundView == null ||
                dragController == null || rifleDefinition == null || medkitDefinition == null ||
                rigDefinition == null || backpackDefinition == null ||
                helmetDefinition == null || bodyArmorDefinition == null)
            {
                Debug.LogError("[VisualTest] Faltan referencias.", this);
                return;
            }

            character = GetComponent<CharacterInventory>();
            dragController.Bind(character);
            equipmentPanel.ConfigureDrag(dragController);
            ground = new InventoryGrid(7, 13, true, true);

            // Objetos independientes para Hands y Ground.
            bool handsReady = character.Pockets.TryAutoPlace(new ItemInstance(rifleDefinition)) &&
                              character.Pockets.TryAutoPlace(new ItemInstance(medkitDefinition));

            bool groundReady = true;

            // Contenedores y equipo de prueba.
            rigItem = new ItemInstance(rigDefinition);
            backpackItem = new ItemInstance(backpackDefinition);
            helmetItem = new ItemInstance(helmetDefinition);
            bodyArmorItem = new ItemInstance(bodyArmorDefinition);

            ItemInstance primary = new ItemInstance(rifleDefinition);
            ItemInstance secondary = new ItemInstance(rifleDefinition);

            bool rigFilled = rigItem.Contents.TryAutoPlace(new ItemInstance(medkitDefinition));
            bool backpackFilled = backpackItem.Contents.TryAutoPlace(new ItemInstance(rifleDefinition));

            groundReady &= ground.TryAutoPlace(rigItem);
            groundReady &= ground.TryAutoPlace(backpackItem);
            groundReady &= ground.TryAutoPlace(helmetItem);
            groundReady &= ground.TryAutoPlace(bodyArmorItem);
            groundReady &= ground.TryAutoPlace(primary);
            groundReady &= ground.TryAutoPlace(secondary);

            if (!handsReady || !groundReady || !rigFilled || !backpackFilled)
            {
                Debug.LogError("[VisualTest] No se pudo preparar el inventario de prueba.", this);
                return;
            }

            EquipmentLoadout equipment = character.Equipment;

            bool rigEquipped = equipment.TryEquip(ground, rigItem, EquipmentSlotType.TacticalRig);
            bool backpackEquipped = equipment.TryEquip(ground, backpackItem, EquipmentSlotType.Backpack);
            bool helmetEquipped = equipment.TryEquip(ground, helmetItem, EquipmentSlotType.Helmet);
            bool armorEquipped = equipment.TryEquip(ground, bodyArmorItem, EquipmentSlotType.BodyArmor);
            bool primaryEquipped = equipment.TryEquip(ground, primary, EquipmentSlotType.PrimaryWeapon);
            bool secondaryEquipped = equipment.TryEquip(ground, secondary, EquipmentSlotType.SecondaryWeapon);

            playerPanels.Bind(character);
            equipmentPanel.Bind(character);
            groundView.ShowGrid(ground);

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                groundController = GetComponent<GroundInventoryController>();
                if (groundController == null) groundController = gameObject.AddComponent<GroundInventoryController>();
                groundController.Bind(player.transform, groundView, dragController, ground, groundRadius);

                if (spawnTestCatalog) SpawnTestItems(player.transform);
                groundController.Sync(true);

                if (player.TryGetComponent(out PlayerHealth health)) health.BindInventory(character);
                if (player.TryGetComponent(out PlayerShooter shooter)) shooter.BindInventory(character);
            }
            else
            {
                Debug.LogWarning("[VisualTest] No Player found. Using local test grid.", this);
                if (spawnTestCatalog)
                {
                    GroundTestCatalog catalog = testCatalog != null ? testCatalog : Resources.Load<GroundTestCatalog>("GroundTestCatalog");
                    if (catalog != null && catalog.Items != null)
                        foreach (ItemDefinition definition in catalog.Items)
                            if (definition != null) ground.TryAutoPlace(new ItemInstance(definition, definition.Category == ItemCategory.Ammunition ? definition.MaxStack : 1));
                }
                groundView.Refresh();
            }

            Debug.Log($"[VisualTest] Rig: {rigEquipped}, Backpack: {backpackEquipped}", this);
            Debug.Log($"[VisualTest] Helmet: {helmetEquipped}, BodyArmor: {armorEquipped}", this);
            Debug.Log($"[VisualTest] Primary: {primaryEquipped}, Secondary: {secondaryEquipped}", this);
            Debug.Log($"[VisualTest] Weight: {character.TotalWeight:0.0} KG", this);
            Debug.Log("[VisualTest] F7: Rig | F8: Backpack | F9: Helmet | F10: BodyArmor", this);
        }

        private void StartPlaytest()
        {
            if (playerPanels == null || equipmentPanel == null || groundView == null || dragController == null ||
                starterWeapon == null || !starterWeapon.AcceptsMagazine(starterWeapon.DefaultMagazine))
            { Debug.LogError("[Playtest] Missing inventory or starter weapon.", this); return; }

            character = GetComponent<CharacterInventory>();
            dragController.Bind(character);
            equipmentPanel.ConfigureDrag(dragController);
            ground = new InventoryGrid(7, 1, true, true);
            if (!character.Equipment.TryEquipNew(starterWeapon, EquipmentSlotType.PrimaryWeapon))
                Debug.LogError("[Playtest] Could not equip starter weapon.", this);
            for (int i = 0; i < spareMagazines; i++)
            {
                ItemInstance magazine = new ItemInstance(starterWeapon.DefaultMagazine);
                magazine.AddRounds(starterWeapon.DefaultAmmo, magazine.Definition.MagazineCapacity);
                if (!character.Pockets.TryAutoPlace(magazine)) Debug.LogError("[Playtest] No space for starter magazine.", this);
            }
            character.SelectWeapon(1);
            playerPanels.Bind(character);
            equipmentPanel.Bind(character);
            groundView.ShowGrid(ground);
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) { Debug.LogError("[Playtest] Missing Player.", this); return; }
            groundController = GetComponent<GroundInventoryController>();
            if (groundController == null) groundController = gameObject.AddComponent<GroundInventoryController>();
            groundController.Bind(player.transform, groundView, dragController, ground, groundRadius);
            groundController.Sync(true);
            if (player.TryGetComponent(out PlayerHealth health)) health.BindInventory(character);
            if (player.TryGetComponent(out PlayerShooter shooter)) shooter.BindInventory(character);
            PlaytestLeaderboard.BindInventory(character);
        }

        private void SpawnTestItems(Transform player)
        {
            GroundTestCatalog catalog = testCatalog != null ? testCatalog : Resources.Load<GroundTestCatalog>("GroundTestCatalog");
            if (catalog == null || catalog.Items == null)
            {
                Debug.LogWarning("[VisualTest] No GroundTestCatalog assigned.", this);
                return;
            }

            int index = 0;
            foreach (ItemDefinition definition in catalog.Items)
            {
                if (definition == null) continue;
                SpawnAt(player, definition, index++, catalog.Items.Length + 4);
            }
            for (int i = 0; i < 4; i++) SpawnAt(player, medkitDefinition, index++, catalog.Items.Length + 4);
        }

        private void SpawnAt(Transform player, ItemDefinition definition, int index, int count)
        {
            float angle = index * 2.399963f;
            float distance = Mathf.Sqrt((index + 0.5f) / Mathf.Max(1, count)) * Mathf.Max(0.25f, groundRadius * 0.65f);
            Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
            int quantity = definition.Category == ItemCategory.Ammunition ? definition.MaxStack :
                definition.MedicalEffectType == MedicalEffect.Bandage ? Mathf.Min(3, definition.MaxStack) : 1;
            WorldItem.Spawn(new ItemInstance(definition, quantity), groundController.FindSurface(player.position + offset));
        }

        private void Update()
        {
            if (playtestMode || character == null || ground == null) return;

            if (Input.GetKeyDown(KeyCode.F7))
                ToggleEquipment(EquipmentSlotType.TacticalRig, rigItem);

            if (Input.GetKeyDown(KeyCode.F8))
                ToggleEquipment(EquipmentSlotType.Backpack, backpackItem);

            if (Input.GetKeyDown(KeyCode.F9))
                ToggleEquipment(EquipmentSlotType.Helmet, helmetItem);

            if (Input.GetKeyDown(KeyCode.F10))
                ToggleEquipment(EquipmentSlotType.BodyArmor, bodyArmorItem);
        }

        private void ToggleEquipment(EquipmentSlotType slot, ItemInstance item)
        {
            bool equipped = ReferenceEquals(character.Equipment.GetItem(slot), item);

            bool success = equipped
                ? character.Equipment.TryUnequipAuto(slot, ground)
                : character.Equipment.TryEquip(ground, item, slot);

            if (!success)
            {
                Debug.LogWarning($"[VisualTest] No se pudo cambiar {slot}.", this);
                return;
            }

            groundController?.Sync();
            playerPanels.Refresh();
            equipmentPanel.Refresh();
            groundView.Refresh();

            bool nowEquipped = ReferenceEquals(character.Equipment.GetItem(slot), item);

            Debug.Log($"[VisualTest] {slot} equipped: {nowEquipped}", this);
            Debug.Log($"[VisualTest] Weight: {character.TotalWeight:0.0} KG", this);
        }
    }
}