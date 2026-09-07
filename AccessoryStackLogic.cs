namespace AccessoryStack
{
    public static class AccessoryStackLogic
    {
        public static bool IsAccessorySlot(int slot)
        {
            return (slot >= 3 && slot <= 9) || (slot >= 13 && slot <= 19);
        }

        public static bool IsVanityAccessorySlot(int slot)
        {
            return slot >= 13 && slot <= 19;
        }

        public static int MapVanitySlotToFunctional(int vanitySlot)
        {
            return IsVanityAccessorySlot(vanitySlot) ? vanitySlot - 10 : -1;
        }

        public static bool AllowExactDuplicate(bool accessory, int firstType, int secondType)
        {
            return accessory && firstType > 0 && firstType == secondType;
        }

        public static bool ShouldBypassDuplicateCleanup(bool enabled)
        {
            return enabled;
        }
    }
}
