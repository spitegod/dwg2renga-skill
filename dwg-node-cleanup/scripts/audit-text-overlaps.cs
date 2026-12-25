// Read-only. Extent intersections are candidates, including when a label is rotated.
var expectedSpace = "*Model_Space";
var resultOffset = 0;
var resultLimit = 100;

using (var tr = db.TransactionManager.StartOpenCloseTransaction())
{
    var blocks = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
    if (!blocks.Has(expectedSpace))
        throw new Exception("Drawing space not found: " + expectedSpace);
    var space = (BlockTableRecord)tr.GetObject(blocks[expectedSpace], OpenMode.ForRead);
    var labels = new List<(string Handle, string Text, string Layer, double Angle, Extents3d Box)>();
    foreach (ObjectId id in space)
    {
        string type = id.ObjectClass.Name;
        if (type != "AcDbText" && type != "AcDbMText" && type != "AcDbAttributeDefinition")
            continue;
        var entity = (Entity)tr.GetObject(id, OpenMode.ForRead);
        var layer = (LayerTableRecord)tr.GetObject(entity.LayerId, OpenMode.ForRead);
        if (!entity.Visible || layer.IsOff || layer.IsFrozen ||
            (entity is AttributeDefinition attribute && attribute.Invisible)) continue;
        var single = entity as DBText;
        var multi = entity as MText;
        string text = single?.TextString ?? multi?.Text;
        if (string.IsNullOrWhiteSpace(text)) continue;

        try
        {
            labels.Add((entity.Handle.ToString(), text, entity.Layer,
                single?.Rotation ?? multi.Rotation, entity.GeometricExtents));
        }
        catch (Autodesk.AutoCAD.Runtime.Exception ex)
            when (ex.ErrorStatus == Autodesk.AutoCAD.Runtime.ErrorStatus.NullExtents) { }
    }

    var sorted = labels.OrderBy(t => t.Box.MinPoint.X).ThenBy(t => t.Handle).ToArray();
    var rows = new List<object>();
    int count = 0;
    for (int i = 0; i < sorted.Length; i++)
    {
        var a = sorted[i];
        for (int j = i + 1; j < sorted.Length && sorted[j].Box.MinPoint.X < a.Box.MaxPoint.X; j++)
        {
            var b = sorted[j];
            double width = Math.Min(a.Box.MaxPoint.X, b.Box.MaxPoint.X) - b.Box.MinPoint.X;
            double height = Math.Min(a.Box.MaxPoint.Y, b.Box.MaxPoint.Y) -
                Math.Max(a.Box.MinPoint.Y, b.Box.MinPoint.Y);
            if (width <= 1e-5 || height <= 1e-5) continue;
            int index = count++;
            if (index < resultOffset || rows.Count >= resultLimit) continue;
            rows.Add(new { first = a.Handle, second = b.Handle, textA = a.Text, textB = b.Text,
                layerA = a.Layer, layerB = b.Layer, angleA = a.Angle, angleB = b.Angle,
                sameText = a.Text == b.Text, width, height });
        }
    }
    return new { space = space.Name, examined = labels.Count, count, resultOffset, rows };
}
