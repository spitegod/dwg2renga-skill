var d=Autodesk.AutoCAD.ApplicationServices.Application.DocumentManager.MdiActiveDocument;
using(var tr=d.Database.TransactionManager.StartOpenCloseTransaction()){
var b=(BlockTableRecord)tr.GetObject(SymbolUtilityServices.GetBlockModelSpaceId(d.Database),OpenMode.ForRead);
var t=(DrawOrderTable)tr.GetObject(b.DrawOrderTableId,OpenMode.ForRead);
var entities=new System.Collections.Generic.List<(string Handle,string Layer,string Type,Extents3d Box)>();
var masks=new System.Collections.Generic.List<(int Rank,string Handle,Extents3d Box)>();
foreach(ObjectId id in t.GetFullDrawOrder(0)){
var e=(Entity)tr.GetObject(id,OpenMode.ForRead);
if(!e.Visible)continue;
var layer=(LayerTableRecord)tr.GetObject(e.LayerId,OpenMode.ForRead);
if(layer.IsOff||layer.IsFrozen)continue;
Extents3d x;
try{x=e.GeometricExtents;}catch(Autodesk.AutoCAD.Runtime.Exception ex) when(ex.ErrorStatus==Autodesk.AutoCAD.Runtime.ErrorStatus.NullExtents){continue;}
if(e is Hatch h&&h.Layer=="TN_WipeoutProcessor"&&h.PatternName=="SOLID"&&h.Color.IsByColor&&h.Color.Red==255&&h.Color.Green==255&&h.Color.Blue==255)masks.Add((entities.Count,e.Handle.ToString(),x));
entities.Add((e.Handle.ToString(),e.Layer,e.GetType().Name,x));
}
var hits=new System.Collections.Generic.List<object>();
var counts=new System.Collections.Generic.Dictionary<string,int>();
foreach(var m in masks){
var found=entities.Skip(m.Rank+1).Where(e=>e.Layer!="DWG-FRAME"&&e.Layer!="TN_WipeoutProcessor"&&e.Layer!="TN-АННОТАЦИИ"&&e.Layer!="TN-АННТОТАЦИИ"&&e.Layer!="TN-РАЗМЕРЫ"&&e.Type!="DBText"&&e.Type!="MText"&&e.Type!="Leader"&&e.Type!="MLeader"&&e.Box.MinPoint.X<m.Box.MaxPoint.X-1e-5&&e.Box.MaxPoint.X>m.Box.MinPoint.X+1e-5&&e.Box.MinPoint.Y<m.Box.MaxPoint.Y-1e-5&&e.Box.MaxPoint.Y>m.Box.MinPoint.Y+1e-5).ToArray();
if(found.Length==0)continue;
foreach(var e in found){var k=e.Layer+"|"+e.Type;counts[k]=counts.ContainsKey(k)?counts[k]+1:1;}
hits.Add(new {mask=m.Handle,count=found.Length,samples=found.Take(4).Select(e=>e.Handle+":"+e.Layer+":"+e.Type).ToArray()});
}
return new {masks=masks.Count,affected=hits.Count,types=counts,samples=hits.Take(10).ToArray()};
}
