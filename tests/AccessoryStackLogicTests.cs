using AccessoryStack;

static class AccessoryStackLogicTests
{
    private static int _passed;

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        _passed++;
    }

    public static int Main()
    {
        Assert(AccessoryStackLogic.IsAccessorySlot(3), "functional accessory slot should be recognized");
        Assert(AccessoryStackLogic.IsAccessorySlot(19), "vanity accessory slot should be recognized");
        Assert(AccessoryStackLogic.IsVanityAccessorySlot(13),
            "first vanity accessory slot should be recognized directly");
        Assert(!AccessoryStackLogic.IsVanityAccessorySlot(12),
            "vanity armor slots must not be recognized as vanity accessories");
        Assert(!AccessoryStackLogic.IsAccessorySlot(10), "vanity armor slot must not be treated as an accessory");
        Assert(!AccessoryStackLogic.IsAccessorySlot(0), "head armor slot must not be treated as an accessory");
        Assert(AccessoryStackLogic.MapVanitySlotToFunctional(13) == 3,
            "first vanity accessory slot must use functional index 3");
        Assert(AccessoryStackLogic.MapVanitySlotToFunctional(19) == 9,
            "last vanity accessory slot must use functional index 9");
        Assert(AccessoryStackLogic.AllowExactDuplicate(true, 10, 10), "same accessory should be allowed");
        Assert(!AccessoryStackLogic.AllowExactDuplicate(false, 10, 10), "non-accessories must use vanilla duplicate rules");
        Assert(!AccessoryStackLogic.AllowExactDuplicate(true, 10, 11), "different item types are not exact duplicates");
        Assert(AccessoryStackLogic.ShouldBypassDuplicateCleanup(true),
            "enabled AccessoryStack must preserve duplicate accessories during player load");
        Assert(!AccessoryStackLogic.ShouldBypassDuplicateCleanup(false),
            "disabled AccessoryStack must keep vanilla duplicate cleanup");
        Console.WriteLine($"AccessoryStack logic tests passed: {_passed}");
        return 0;
    }
}
