var doc=Autodesk.AutoCAD.ApplicationServices.Application.DocumentManager.MdiActiveDocument;
using(var tr=doc.Database.TransactionManager.StartOpenCloseTransaction())
{
    var model=(BlockTableRecord)tr.GetObject(SymbolUtilityServices.GetBlockModelSpaceId(doc.Database),OpenMode.ForRead);
    var drawOrder=(DrawOrderTable)tr.GetObject(model.DrawOrderTableId,OpenMode.ForRead);
    var order=drawOrder.GetFullDrawOrder(0);
    var ranks=new System.Collections.Generic.Dictionary<ObjectId,int>();
    for(int i=0;i<order.Count;i++) ranks[order[i]]=i;

    var annotations=new System.Collections.Generic.List<(string Handle, int Rank, Extents3d Box)>();
    var masks=new System.Collections.Generic.List<(Hatch Hatch, Extents3d Box)>();
    int nativeMasks=0;
    foreach(ObjectId id in model)
    {
        if(id.ObjectClass.Name=="AcDbWipeout"){nativeMasks++;continue;}
        if(!ranks.ContainsKey(id))continue;
        switch(id.ObjectClass.Name)
        {
            case "AcDbHatch":
                var hatch=(Hatch)tr.GetObject(id,OpenMode.ForRead);
                if(hatch.Layer=="TN_WipeoutProcessor" && hatch.PatternName=="SOLID" &&
                   hatch.Color.IsByColor && hatch.Color.Red==255 && hatch.Color.Green==255 && hatch.Color.Blue==255)
                    masks.Add((hatch,hatch.GeometricExtents));
                break;
            case "AcDbText":
            case "AcDbMText":
            case "AcDbLeader":
            case "AcDbMLeader":
            case "AcDbRotatedDimension":
            case "AcDbAlignedDimension":
                var entity=(Entity)tr.GetObject(id,OpenMode.ForRead);
                if(!entity.Visible)break;
                try { annotations.Add((id.Handle.ToString(),ranks[id],entity.GeometricExtents)); }
                catch(Autodesk.AutoCAD.Runtime.Exception ex) when(ex.ErrorStatus==Autodesk.AutoCAD.Runtime.ErrorStatus.NullExtents) {}
                break;
        }
    }

    var overlaps=new System.Collections.Generic.List<object>();
    int horizontal=0,vertical=0;
    foreach(var mask in masks)
    {
        var box=mask.Box;
        if(box.MaxPoint.X-box.MinPoint.X>=box.MaxPoint.Y-box.MinPoint.Y)horizontal++;
        else vertical++;
        var rank=ranks[mask.Hatch.ObjectId];
        var hits=annotations.Where(a=>a.Rank<rank &&
            a.Box.MinPoint.X<=box.MaxPoint.X && a.Box.MaxPoint.X>=box.MinPoint.X &&
            a.Box.MinPoint.Y<=box.MaxPoint.Y && a.Box.MaxPoint.Y>=box.MinPoint.Y).ToArray();
        if(hits.Length>0)overlaps.Add(new {mask=mask.Hatch.Handle.ToString(), candidates=hits.Length, sample=hits.Take(4).Select(a=>a.Handle).ToArray()});
    }
    return new {whiteSolid=masks.Count,horizontal,vertical,nativeMasks,
        masksOverAnnotations=overlaps.Count,samples=overlaps.Take(12).ToArray()};
}
