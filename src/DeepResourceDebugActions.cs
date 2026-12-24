using JetBrains.Annotations;
#if RW_1_5_OR_GREATER
using LudeonTK;
#endif

namespace DeepResourcesDev;

/// <summary>
/// Dev-mode debug actions (debug menu, "Deep resources" tab) to create and change the underground
/// resources that deep drills mine.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public static class DeepResourceDebugActions
{
    private const string Category = "Deep resources";

    /// <summary>The deep resource grid stores counts as a ushort.</summary>
    private const int MaxCount = ushort.MaxValue;

    private static readonly int[] Amounts = [10, 50, 100, 300, 1000, 5000, 10000, MaxCount];
    private static readonly int[] Deltas = [-1000, -300, -100, -10, 10, 100, 300, 1000];

    /// <summary>Every resource a deep drill can produce, as the game's own world generation sees them.</summary>
    private static IEnumerable<ThingDef> Resources =>
        DefDatabase<ThingDef>.AllDefs.Where(d => d.deepCommonality > 0f).OrderBy(d => d.label ?? d.defName);

    private static IEnumerable<DebugMenuOption> ResourceOptions(Action<ThingDef> apply) =>
        Resources.Select(def => new DebugMenuOption(def.LabelCap.ToString(), DebugMenuOptionMode.Tool, () => apply(def)));

    private static IEnumerable<DebugMenuOption> AmountOptions(IEnumerable<int> values, Func<int, string> label, Action<int> apply) =>
        values.Select(value => new DebugMenuOption(label(value), DebugMenuOptionMode.Tool, () => apply(value)));

    private static void OpenMenu(IEnumerable<DebugMenuOption> options) =>
        Find.WindowStack.Add(new Dialog_DebugOptionListLister(options));

    [DebugAction(Category, "Create deposit...", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void CreateDeposit() => OpenMenu(ResourceOptions(def =>
    {
        var map = Find.CurrentMap;
        var size = Math.Max(1, def.deepLumpSizeRange.RandomInRange);
        foreach (var cell in GridShapeMaker.IrregularLump(UI.MouseCell(), map, size))
            if (cell.InBounds(map))
                Set(map, cell, def, def.deepCountPerCell);
    }));

    [DebugAction(Category, "Set cell resource...", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void SetCellResource() => OpenMenu(ResourceOptions(def =>
    {
        var map = Find.CurrentMap;
        var cell = UI.MouseCell();
        if (cell.InBounds(map))
            Set(map, cell, def, def.deepCountPerCell);
    }));

    [DebugAction(Category, "Set cell amount...", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void SetCellAmount() => OpenMenu(AmountOptions(Amounts, value => value.ToString(), value =>
    {
        var map = Find.CurrentMap;
        var cell = UI.MouseCell();
        if (cell.InBounds(map) && map.deepResourceGrid.ThingDefAt(cell) is { } def)
            Set(map, cell, def, value);
    }));

    [DebugAction(Category, "Change cell amount...", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void ChangeCellAmount() => OpenMenu(AmountOptions(Deltas, value => value.ToString("+#;-#"), value =>
    {
        var map = Find.CurrentMap;
        var cell = UI.MouseCell();
        if (cell.InBounds(map) && map.deepResourceGrid.ThingDefAt(cell) is { } def)
            Set(map, cell, def, map.deepResourceGrid.CountAt(cell) + value);
    }));

    [DebugAction(Category, "Remove cell resource", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void RemoveCellResource()
    {
        var map = Find.CurrentMap;
        var cell = UI.MouseCell();
        if (cell.InBounds(map))
            Set(map, cell, null, 0);
    }

    [DebugAction(Category, "Remove deposit", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void RemoveDeposit()
    {
        var map = Find.CurrentMap;
        var start = UI.MouseCell();
        if (!start.InBounds(map) || map.deepResourceGrid.ThingDefAt(start) is not { } def)
            return;

        // Flood fill over the touching cells (diagonals included) holding the same resource.
        var pending = new Queue<IntVec3>();
        var visited = new HashSet<IntVec3> { start };
        pending.Enqueue(start);
        while (pending.Count > 0)
        {
            var cell = pending.Dequeue();
            Set(map, cell, null, 0, showText: false);
            foreach (var offset in GenAdj.AdjacentCells)
            {
                var next = cell + offset;
                if (next.InBounds(map) && map.deepResourceGrid.ThingDefAt(next) == def && visited.Add(next))
                    pending.Enqueue(next);
            }
        }
        MoteMaker.ThrowText(start.ToVector3Shifted(), map, $"{def.LabelCap}: removed {visited.Count} cells", Color.white);
    }

    [DebugAction(Category, "Remove all on map", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void RemoveAll()
    {
        var map = Find.CurrentMap;
        foreach (var cell in map.AllCells)
            if (map.deepResourceGrid.ThingDefAt(cell) != null)
                map.deepResourceGrid.SetAt(cell, null, 0);
    }

    [DebugAction(Category, "Toggle resource overlay", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void ToggleOverlay() => DebugViewSettings.drawDeepResources = !DebugViewSettings.drawDeepResources;

    private static void Set(Map map, IntVec3 cell, ThingDef def, int count, bool showText = true)
    {
        count = Math.Max(0, Math.Min(MaxCount, count));
        map.deepResourceGrid.SetAt(cell, def, count);
        if (showText)
            MoteMaker.ThrowText(cell.ToVector3Shifted(), map, def == null || count == 0 ? "-" : $"{def.LabelCap}: {count}", Color.white);
    }
}
