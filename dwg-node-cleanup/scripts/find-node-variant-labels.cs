// Read-only search. A label is not evidence that the whole node can be erased.
var expectedSpace = "*Model_Space";
var variantPattern = new System.Text.RegularExpressions.Regex(
    @"(?<![\p{L}\p{N}])вариант\s*(?:№\s*)?([1-9][0-9]*)(?![\p{L}\p{N}])",
    System.Text.RegularExpressions.RegexOptions.IgnoreCase |
    System.Text.RegularExpressions.RegexOptions.CultureInvariant);

using (var tr = db.TransactionManager.StartOpenCloseTransaction())
{
    var blocks = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
    if (!blocks.Has(expectedSpace))
        throw new Exception("Drawing space not found: " + expectedSpace);
    var space = (BlockTableRecord)tr.GetObject(blocks[expectedSpace], OpenMode.ForRead);
    var rows = new List<object>();
    foreach (ObjectId id in space)
    {
        if (id.ObjectClass.Name != "AcDbText" && id.ObjectClass.Name != "AcDbMText")
            continue;
        var entity = (Entity)tr.GetObject(id, OpenMode.ForRead);
        var layer = (LayerTableRecord)tr.GetObject(entity.LayerId, OpenMode.ForRead);
        if (!entity.Visible || layer.IsOff || layer.IsFrozen) continue;

        string text = entity is DBText single ? single.TextString : ((MText)entity).Text;
        string normalized = System.Text.RegularExpressions.Regex.Replace(
            (text ?? "").Replace("\\P", " ").Replace("\\~", " "), @"\s+", " ").Trim();
        var matches = variantPattern.Matches(normalized);
        if (matches.Count == 0) continue;
        var position = entity is DBText label ? label.Position : ((MText)entity).Location;
        rows.Add(new {
            handle = entity.Handle.ToString(), entity.Layer, text,
            variants = matches.Cast<System.Text.RegularExpressions.Match>()
                .Select(match => match.Groups[1].Value).ToArray(),
            title = variantPattern.Replace(normalized, "").Trim(' ', '.', ',', '-', '–'),
            x = position.X, y = position.Y, z = position.Z
        });
    }
    return new { space = space.Name, count = rows.Count, rows };
}
