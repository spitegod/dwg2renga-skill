var d=Autodesk.AutoCAD.ApplicationServices.Application.DocumentManager.MdiActiveDocument;
var db=d.Database;
// For a write, set apply to true and paste the handles from the read-only run below.
bool apply=false;
var expectedHandles=new string[0];
using(var tr=db.TransactionManager.StartTransaction()){
    var table=(BlockTable)tr.GetObject(db.BlockTableId,OpenMode.ForRead);
    int replacements=0;
    var handles=new System.Collections.Generic.List<string>();
    foreach(ObjectId bid in table){
        var b=(BlockTableRecord)tr.GetObject(bid,OpenMode.ForRead);
        if(!b.IsLayout)continue;
        foreach(ObjectId id in b){
            if(id.ObjectClass.Name!="AcDbText" && id.ObjectClass.Name!="AcDbMText")continue;
            var e=(Entity)tr.GetObject(id,OpenMode.ForRead);
            string old=e is DBText dt?dt.TextString:((MText)e).Contents;
            if(old==null||!old.Contains("N%%D"))continue;
            var layer=(LayerTableRecord)tr.GetObject(e.LayerId,OpenMode.ForRead);
            if(layer.IsLocked)throw new System.Exception("Locked layer: "+e.Layer);
            var expected=old.Replace("N%%D","N");
            replacements+=(old.Length-expected.Length)/3;
            handles.Add(e.Handle.ToString());
            if(!apply)continue;
            e.UpgradeOpen();
            if(e is DBText text)text.TextString=expected;
            else ((MText)e).Contents=expected;
        }
    }
    if(apply){
        if(!new System.Collections.Generic.HashSet<string>(expectedHandles,System.StringComparer.OrdinalIgnoreCase).SetEquals(handles))
            throw new System.InvalidOperationException("Text candidates changed since preview.");
        tr.Commit();
    }
    return new {apply,count=handles.Count,replacements,handles};
}
