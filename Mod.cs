using System;
using System.Reflection;
using HarmonyLib;
using Terraria;
using TerrariaModder.Core;
using TerrariaModder.Core.Config;
using TerrariaModder.Core.Logging;

namespace AccessoryStack
{
    public sealed class AccessoryStackConfig : ModConfig
    {
        public override int Version => 1;

        [Client, Label("Enabled"), Description("Allow duplicate accessories and apply vanity accessory effects.")]
        public bool Enabled { get; set; } = true;
    }

    public sealed class Mod : IMod, IModLifecycle
    {
        private const string HarmonyId = "com.abkqpo.accessory-stack";
        private static Mod _instance;

        private ILogger _log;
        private ModContext _context;
        private AccessoryStackConfig _config;
        private Harmony _harmony;
        private Action<Player, Item> _grantPrefixBenefits;
        private Action<Player, Item> _grantArmorBenefits;
        private Action<Player, int, Item> _applyEquipFunctional;

        public string Id => "accessory-stack";
        public string Name => "AccessoryStack";
        public string Version => "1.1.0";

        public void Initialize(ModContext context)
        {
            _instance = this;
            _context = context;
            _log = context.Logger;
            _config = context.GetConfig<AccessoryStackConfig>();
            _log.Info("AccessoryStack initialized; patches will be applied after game content is ready.");
        }

        public void OnContentReady(ModContext context)
        {
            if (_context == null || _harmony != null)
                return;

            ApplyPatches();
        }

        private void ApplyPatches()
        {
            try
            {
                Type itemSlotType = typeof(Main).Assembly.GetType("Terraria.UI.ItemSlot");
                if (itemSlotType == null)
                {
                    _log.Warn("AccessoryStack: Terraria.UI.ItemSlot was not found; UI duplicate validation remains vanilla.");
                }

                _grantPrefixBenefits = CreateDelegate<Action<Player, Item>>(
                    FindInstanceMethod(typeof(Player), "GrantPrefixBenefits", typeof(Item)));
                _grantArmorBenefits = CreateDelegate<Action<Player, Item>>(
                    FindInstanceMethod(typeof(Player), "GrantArmorBenefits", typeof(Item)));
                _applyEquipFunctional = CreateDelegate<Action<Player, int, Item>>(
                    FindInstanceMethod(typeof(Player), "ApplyEquipFunctional", typeof(int), typeof(Item)));

                _harmony = new Harmony(HarmonyId);
                int patches = 0;
                if (itemSlotType != null)
                {
                    patches += Patch(itemSlotType, "HasSameItemInSlot",
                        new[] { typeof(Item), typeof(ArraySegment<Item>) }, nameof(HasSameItemInSlotPrefix));
                    patches += Patch(itemSlotType, "CanEquipBothAccessories",
                        new[] { typeof(Item), typeof(Item), typeof(bool) }, nameof(CanEquipBothAccessoriesPrefix));
                }

                // Terraria calls this during LoadPlayer and EquipmentLoadout.FixLoadedData.
                // Skipping it while enabled is what makes duplicate accessories persistent.
                patches += Patch(typeof(Player), "FixLoadedData_EliminiateDuplicateAccessories",
                    new[] { typeof(Item[]) }, nameof(FixLoadedDataDuplicateAccessoriesPrefix));

                // Vanity effects are a client-side concern; dedicated servers may not expose
                // the same UI/equipment surface and should only retain the load-time fix.
                if (_context == null || !_context.IsServer)
                {
                    patches += Patch(typeof(Player), "UpdateEquips",
                        new[] { typeof(int) }, nameof(UpdateEquipsPostfix));
                }

                _log.Info($"AccessoryStack: applied {patches} patches (load cleanup included). Vanity effect methods: " +
                    $"prefix={_grantPrefixBenefits != null}, armor={_grantArmorBenefits != null}, functional={_applyEquipFunctional != null}.");
            }
            catch (Exception ex)
            {
                _log.Error("AccessoryStack: failed to apply Harmony patches.", ex);
                _harmony = null;
            }
        }

        private int Patch(Type targetType, string methodName, Type[] parameters, string prefixName)
        {
            MethodInfo original = targetType.GetMethod(
                methodName,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance,
                null,
                parameters,
                null);
            MethodInfo prefix = typeof(Mod).GetMethod(prefixName, BindingFlags.NonPublic | BindingFlags.Static);
            if (original == null || prefix == null)
            {
                _log.Warn($"AccessoryStack: target not found: {targetType.FullName}.{methodName}");
                return 0;
            }

            _harmony.Patch(original, prefix: new HarmonyMethod(prefix));
            return 1;
        }

        private static MethodInfo FindInstanceMethod(Type type, string name, params Type[] parameters)
        {
            return type.GetMethod(name,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
                null, parameters, null);
        }

        private static TDelegate CreateDelegate<TDelegate>(MethodInfo method) where TDelegate : class
        {
            if (method == null)
                return null;

            try
            {
                return method.CreateDelegate(typeof(TDelegate)) as TDelegate;
            }
            catch
            {
                return null;
            }
        }

        private static bool IsEnabled()
        {
            return _instance?._config?.Enabled == true;
        }

        private static bool IsAccessory(Item item)
        {
            return item != null && !item.IsAir && item.accessory;
        }

        private static bool HasSameItemInSlotPrefix(Item newItem, ArraySegment<Item> items, ref bool __result)
        {
            if (!IsEnabled() || !IsAccessory(newItem))
                return true;

            // Ignore exact duplicate checks while preserving incompatibility groups.
            int newGroup = GetAccessoryIncompatibilityType(newItem.type);
            for (int i = 0; i < items.Count; i++)
            {
                Item existing = items.Array[items.Offset + i];
                if (!IsAccessory(existing))
                    continue;

                int existingGroup = GetAccessoryIncompatibilityType(existing.type);
                if (newGroup != -1 && newGroup == existingGroup)
                {
                    __result = true;
                    return false;
                }
            }

            __result = false;
            return false;
        }

        private static bool CanEquipBothAccessoriesPrefix(Item acc1, Item acc2, bool vanity, ref bool __result)
        {
            if (IsEnabled() && IsAccessory(acc1) && IsAccessory(acc2) && acc1.type == acc2.type)
            {
                __result = true;
                return false;
            }

            return true;
        }

        private static bool FixLoadedDataDuplicateAccessoriesPrefix(Item[] armorArray)
        {
            return !AccessoryStackLogic.ShouldBypassDuplicateCleanup(IsEnabled());
        }

        private static void UpdateEquipsPostfix(Player __instance, int i)
        {
            if (!IsEnabled() || __instance == null || __instance.armor == null ||
                _instance._grantPrefixBenefits == null || _instance._grantArmorBenefits == null ||
                _instance._applyEquipFunctional == null)
                return;

            try
            {
                for (int slot = 13; slot <= 19 && slot < __instance.armor.Length; slot++)
                {
                    if (!__instance.IsItemSlotUnlockedAndUsable(slot))
                        continue;

                    Item item = __instance.armor[slot];
                    if (!IsAccessory(item) || (item.expertOnly && !Main.expertMode))
                        continue;

                    int functionalSlot = AccessoryStackLogic.MapVanitySlotToFunctional(slot);
                    if (functionalSlot < 0)
                        continue;

                    _instance._grantPrefixBenefits(__instance, item);
                    _instance._grantArmorBenefits(__instance, item);
                    _instance._applyEquipFunctional(__instance, functionalSlot, item);
                }
            }
            catch (Exception ex)
            {
                _instance._log?.Warn("AccessoryStack: failed to apply a vanity accessory effect: " + ex.Message);
            }
        }

        private static int GetAccessoryIncompatibilityType(int itemType)
        {
            try
            {
                int[] groups = Terraria.ID.ItemID.Sets.AccessoryIncompatibilityType;
                return groups != null && itemType >= 0 && itemType < groups.Length ? groups[itemType] : -1;
            }
            catch
            {
                return -1;
            }
        }

        public void OnConfigChanged()
        {
            _log?.Info("AccessoryStack configuration reloaded. Enabled=" + (_config?.Enabled == true));
        }

        public void OnWorldLoad() { }

        public void OnWorldUnload() { }

        public void Unload()
        {
            try
            {
                _harmony?.UnpatchAll(HarmonyId);
            }
            catch (Exception ex)
            {
                _log?.Warn("AccessoryStack: failed to remove Harmony patches: " + ex.Message);
            }

            _harmony = null;
            _grantPrefixBenefits = null;
            _grantArmorBenefits = null;
            _applyEquipFunctional = null;
            if (ReferenceEquals(_instance, this))
                _instance = null;
        }
    }
}
