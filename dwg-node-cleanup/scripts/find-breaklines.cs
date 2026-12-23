var d=Autodesk.AutoCAD.ApplicationServices.Application.DocumentManager.MdiActiveDocument;
using(var tr=d.Database.TransactionManager.StartOpenCloseTransaction()){
var b=(BlockTableRecord)tr.GetObject(SymbolUtilityServices.GetBlockModelSpaceId(d.Database),OpenMode.ForRead);
var fills=new System.Collections.Generic.List<Autodesk.AutoCAD.Geometry.Point2d[]>();
var cand=new System.Collections.Generic.List<Polyline>();
foreach(var id in b){
if(id.ObjectClass.Name=="AcDbHatch"){var h=(Hatch)tr.GetObject(id,OpenMode.ForRead);if(h.Layer=="TN_WipeoutProcessor"&&h.Color.Red==255&&h.Color.Green==255&&h.Color.Blue==255&&h.PatternName=="SOLID"&&h.NumberOfLoops==1){var l=h.GetLoopAt(0);if(!l.IsPolyline)fills.Add(Enumerable.Cast<Autodesk.AutoCAD.Geometry.Curve2d>(l.Curves).Select(c=>c.StartPoint).ToArray());}}
if(id.ObjectClass.Name=="AcDbPolyline"){var p=(Polyline)tr.GetObject(id,OpenMode.ForRead);if(!p.Closed&&p.Layer=="0"&&p.NumberOfVertices>=6&&p.NumberOfVertices<=15)cand.Add(p);}
}
var rows=new System.Collections.Generic.List<object>();
var shapes=new System.Collections.Generic.List<string>();
foreach(var p in cand){
var pts=new System.Collections.Generic.List<Autodesk.AutoCAD.Geometry.Point2d>();
for(int i=0;i<p.NumberOfVertices;i++){var pt=p.GetPoint2dAt(i);if(pts.Count==0||pt.GetDistanceTo(pts[pts.Count-1])>1e-6)pts.Add(pt);}
if(pts.Count!=6&&pts.Count!=10)continue;
var v=pts.ToArray();var axis=v[v.Length-1]-v[0];var len=axis.Length;if(len==0)continue;var u=axis/len;
var x=v.Select(q=>(q-v[0]).DotProduct(u)).ToArray();
var y=v.Select(q=>(q.X-v[0].X)*u.Y-(q.Y-v[0].Y)*u.X).ToArray();
if(System.Math.Abs(y[1])>1e-5||System.Math.Abs(y[y.Length-2])>1e-5||y[2]*y[3]>=0||System.Math.Abs(y[2]+y[3])>1e-5||x.Zip(x.Skip(1),(a,c)=>c>a).Any(t=>!t)||Enumerable.Range(0,p.NumberOfVertices-1).Any(i=>p.GetBulgeAt(i)!=0))continue;
var match=fills.Count(f=>Enumerable.Range(1,v.Length-2).All(i=>f.Any(pt=>pt.GetDistanceTo(v[i])<1e-5)));
if(match==0)shapes.Add(p.Handle.ToString());
rows.Add(new {id=p.Handle.ToString(),vertices=v.Length,match,color=p.Color.ToString(),width=Enumerable.Range(0,p.NumberOfVertices-1).Max(i=>p.GetStartWidthAt(i))});
}
return new {rows,unmatched=shapes};
}
