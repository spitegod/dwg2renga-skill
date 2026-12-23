var doc = Autodesk.AutoCAD.ApplicationServices.Application.DocumentManager.MdiActiveDocument;
using (var tr = doc.Database.TransactionManager.StartOpenCloseTransaction())
{
    var model = (BlockTableRecord)tr.GetObject(
        SymbolUtilityServices.GetBlockModelSpaceId(doc.Database), OpenMode.ForRead);
    var pairs = new System.Collections.Generic.List<string[]>();
    AttributeDefinition previous = null;
    foreach (ObjectId id in model)
    {
        if (id.ObjectClass.Name != "AcDbAttributeDefinition")
        {
            previous = null;
            continue;
        }
        var current = (AttributeDefinition)tr.GetObject(id, OpenMode.ForRead);
        if (previous != null && previous.Tag == "ОПИСАНИЕ" && current.Tag == "ТИП" &&
            previous.Layer == "0" && current.Layer == "0" &&
            string.IsNullOrWhiteSpace(previous.TextString) &&
            string.IsNullOrWhiteSpace(current.TextString))
        {
            pairs.Add(new[] { previous.Handle.ToString(), current.Handle.ToString() });
        }
        previous = current;
    }
    return pairs;
}
