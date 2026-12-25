var doc = Autodesk.AutoCAD.ApplicationServices.Application.DocumentManager.MdiActiveDocument;
using (var tr = doc.Database.TransactionManager.StartOpenCloseTransaction())
{
    var model = (BlockTableRecord)tr.GetObject(
        SymbolUtilityServices.GetBlockModelSpaceId(doc.Database), OpenMode.ForRead);
    var candidates = new System.Collections.Generic.List<object>();
    foreach (ObjectId id in model)
    {
        if (id.ObjectClass.Name != "AcDbOle2Frame" && id.ObjectClass.Name != "AcDbRasterImage")
            continue;
        var entity = (Entity)tr.GetObject(id, OpenMode.ForRead);
        if (entity is Wipeout || !(entity is Ole2Frame || entity is RasterImage))
            continue;

        var layer = (LayerTableRecord)tr.GetObject(entity.LayerId, OpenMode.ForRead);
        try
        {
            var ext = entity.GeometricExtents;
            candidates.Add(new
            {
                handle = entity.Handle.ToString(),
                type = entity.GetType().Name,
                layer = entity.Layer,
                visible = entity.Visible && !layer.IsOff && !layer.IsFrozen,
                minX = ext.MinPoint.X,
                minY = ext.MinPoint.Y,
                maxX = ext.MaxPoint.X,
                maxY = ext.MaxPoint.Y
            });
        }
        catch (Autodesk.AutoCAD.Runtime.Exception ex)
            when (ex.ErrorStatus == Autodesk.AutoCAD.Runtime.ErrorStatus.NullExtents)
        {
            candidates.Add(new { handle = entity.Handle.ToString(), type = entity.GetType().Name, layer = entity.Layer, boundsAvailable = false });
        }
    }
    return candidates;
}
