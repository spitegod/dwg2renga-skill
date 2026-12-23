var d=Autodesk.AutoCAD.ApplicationServices.Application.DocumentManager.MdiActiveDocument;
using(var tr=d.Database.TransactionManager.StartOpenCloseTransaction()){
    var b=(BlockTableRecord)tr.GetObject(SymbolUtilityServices.GetBlockModelSpaceId(d.Database),OpenMode.ForRead);
    var recent=new System.Collections.Generic.List<Entity>();
    var matches=new System.Collections.Generic.List<string[]>();
    foreach(var id in b){
        var e=(Entity)tr.GetObject(id,OpenMode.ForRead);
        recent.Add(e);
        if(recent.Count>8)recent.RemoveAt(0);
        if(recent.Count!=8||!(e is AttributeDefinition label)||label.Tag!="ТЕКСТ"||!string.IsNullOrWhiteSpace(label.TextString))continue;
        if(!(recent[3] is AttributeDefinition elevation)||elevation.Tag!="ОТМЕТКА"||elevation.TextString!="+0,000")continue;
        if(!(recent[0] is Polyline)||!(recent[1] is Polyline)||new[]{2,4,5,6}.Any(i=>!(recent[i] is Line)))continue;
        if(recent.Any(x=>x.Layer!="0"))continue;
        matches.Add(recent.Select(x=>x.Handle.ToString()).ToArray());
    }
    return matches;
}
