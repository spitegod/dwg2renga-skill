// Read-only candidates for the TECHNONICOL stamp layout.
var expectedSpace = "*Model_Space";
var tolerance = 0.0001;
var margin = 5.0; // Drawing units for the source stamp. Adjust for another scale.

using (var tr = db.TransactionManager.StartOpenCloseTransaction())
{
    var blocks = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
    if (!blocks.Has(expectedSpace))
        throw new Exception("Drawing space not found: " + expectedSpace);
    var space = (BlockTableRecord)tr.GetObject(blocks[expectedSpace], OpenMode.ForRead);
    var vertical = new List<(double Axis, double Min, double Max, string Handle)>();
    var horizontal = new List<(double Axis, double Min, double Max, string Handle)>();
    var labels = new List<DBText>();

    void AddSegment(Point3d a, Point3d b, string handle)
    {
        if (Math.Abs(a.Z - b.Z) > tolerance) return;
        if (Math.Abs(a.X - b.X) <= tolerance && Math.Abs(a.Y - b.Y) > tolerance)
            vertical.Add((a.X, Math.Min(a.Y, b.Y), Math.Max(a.Y, b.Y), handle));
        if (Math.Abs(a.Y - b.Y) <= tolerance && Math.Abs(a.X - b.X) > tolerance)
            horizontal.Add((a.Y, Math.Min(a.X, b.X), Math.Max(a.X, b.X), handle));
    }

    foreach (ObjectId id in space)
    {
        string type = id.ObjectClass.Name;
        if (type != "AcDbText" && type != "AcDbLine" && type != "AcDbPolyline") continue;
        var entity = (Entity)tr.GetObject(id, OpenMode.ForRead);
        if (entity.Layer != "0" && entity.Layer != "TN_BlockFormatProcessor") continue;
        var layer = (LayerTableRecord)tr.GetObject(entity.LayerId, OpenMode.ForRead);
        if (!entity.Visible || layer.IsOff || layer.IsFrozen) continue;

        if (entity is DBText text && text.Layer == "TN_BlockFormatProcessor" &&
            text.HorizontalMode == TextHorizontalMode.TextCenter &&
            Math.Abs(text.Rotation) <= tolerance && !string.IsNullOrWhiteSpace(text.TextString))
            labels.Add(text);
        if (entity is Line line)
            AddSegment(line.StartPoint, line.EndPoint, entity.Handle.ToString());
        if (entity is Polyline poly && (poly.Normal - Vector3d.ZAxis).Length <= tolerance)
        {
            int segmentCount = poly.NumberOfVertices - (poly.Closed ? 0 : 1);
            for (int i = 0; i < segmentCount; i++)
                if (Math.Abs(poly.GetBulgeAt(i)) <= tolerance)
                    AddSegment(poly.GetPoint3dAt(i),
                        poly.GetPoint3dAt((i + 1) % poly.NumberOfVertices), entity.Handle.ToString());
        }
    }

    var rows = new List<object>();
    var noCell = new List<string>();
    foreach (var label in labels)
    {
        var anchor = label.AlignmentPoint;
        var v = vertical.Where(s => s.Min < anchor.Y - tolerance && s.Max > anchor.Y + tolerance);
        var h = horizontal.Where(s => s.Min < anchor.X - tolerance && s.Max > anchor.X + tolerance);
        var left = v.Where(s => s.Axis < anchor.X - tolerance).OrderByDescending(s => s.Axis).FirstOrDefault();
        var right = v.Where(s => s.Axis > anchor.X + tolerance).OrderBy(s => s.Axis).FirstOrDefault();
        var bottom = h.Where(s => s.Axis < anchor.Y - tolerance).OrderByDescending(s => s.Axis).FirstOrDefault();
        var top = h.Where(s => s.Axis > anchor.Y + tolerance).OrderBy(s => s.Axis).FirstOrDefault();
        if (left.Handle == null || right.Handle == null || bottom.Handle == null || top.Handle == null ||
            left.Min > bottom.Axis + tolerance || left.Max < top.Axis - tolerance ||
            right.Min > bottom.Axis + tolerance || right.Max < top.Axis - tolerance ||
            bottom.Min > left.Axis + tolerance || bottom.Max < right.Axis - tolerance ||
            top.Min > left.Axis + tolerance || top.Max < right.Axis - tolerance)
        {
            noCell.Add(label.Handle.ToString());
            continue;
        }

        try
        {
            var box = label.GeometricExtents;
            if (box.MinPoint.X >= left.Axis + margin && box.MaxPoint.X <= right.Axis - margin &&
                box.MinPoint.Y >= bottom.Axis + margin && box.MaxPoint.Y <= top.Axis - margin)
                continue;
            rows.Add(new { handle = label.Handle.ToString(), text = label.TextString, label.Height,
                left = left.Axis, right = right.Axis, bottom = bottom.Axis, top = top.Axis,
                boundaries = new[] { left.Handle, right.Handle, bottom.Handle, top.Handle } });
        }
        catch (Autodesk.AutoCAD.Runtime.Exception ex)
            when (ex.ErrorStatus == Autodesk.AutoCAD.Runtime.ErrorStatus.NullExtents)
        {
            noCell.Add(label.Handle.ToString());
        }
    }
    return new { space = space.Name, examined = labels.Count, count = rows.Count, rows,
        unresolved = noCell.Count, unresolvedSample = noCell.Take(30).ToArray() };
}
