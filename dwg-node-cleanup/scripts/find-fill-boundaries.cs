var d=Autodesk.AutoCAD.ApplicationServices.Application.DocumentManager.MdiActiveDocument;
string K(double x)=>System.Math.Round(x,5).ToString("R");
string P(double x,double y)=>K(x)+","+K(y);
string S(System.Collections.Generic.IEnumerable<string> p)=>string.Join(";",p.Distinct().OrderBy(x=>x));
using(var tr=d.Database.TransactionManager.StartOpenCloseTransaction()){
var bt=(BlockTable)tr.GetObject(d.Database.BlockTableId,OpenMode.ForRead);
var rows=new System.Collections.Generic.List<object>();
var shapes=new System.Collections.Generic.Dictionary<string,int>();
foreach(var bid in bt){
var b=(BlockTableRecord)tr.GetObject(bid,OpenMode.ForRead);
if(b.ObjectId!=SymbolUtilityServices.GetBlockModelSpaceId(d.Database))continue;
var polys=new System.Collections.Generic.Dictionary<string,System.Collections.Generic.List<Polyline>>();
var fills=new System.Collections.Generic.List<Hatch>();
foreach(var id in b){
if(id.ObjectClass.Name=="AcDbPolyline"){
var p=(Polyline)tr.GetObject(id,OpenMode.ForRead);
if(!p.Closed||p.NumberOfVertices<4)continue;
var key=S(System.Linq.Enumerable.Range(0,p.NumberOfVertices).Select(i=>{var pt=p.GetPoint3dAt(i);return P(pt.X,pt.Y);}));
if(!polys.ContainsKey(key))polys[key]=new System.Collections.Generic.List<Polyline>();
polys[key].Add(p);
}
if(id.ObjectClass.Name=="AcDbHatch"){
var h=(Hatch)tr.GetObject(id,OpenMode.ForRead);
if(h.Layer=="TN_WipeoutProcessor"&&h.Color.Red==255&&h.Color.Green==255&&h.Color.Blue==255&&h.PatternName=="SOLID"&&h.NumberOfLoops==1)fills.Add(h);
}}
foreach(var h in fills){
var l=h.GetLoopAt(0);
var coords=new System.Collections.Generic.List<string>();
if(l.IsPolyline){for(int j=0;j<l.Polyline.Count;j++){var v=l.Polyline[j];coords.Add(P(v.Vertex.X,v.Vertex.Y));}}else{foreach(Autodesk.AutoCAD.Geometry.Curve2d c in l.Curves){coords.Add(P(c.StartPoint.X,c.StartPoint.Y));coords.Add(P(c.EndPoint.X,c.EndPoint.Y));}}
var key=coords.Distinct().Count().ToString();
shapes[key]=shapes.ContainsKey(key)?shapes[key]+1:1;
polys.TryGetValue(S(coords),out var hits);
rows.Add(new {space=b.Name,h=h.Handle.ToString(),n=key,assoc=h.Associative,normal=h.Normal.ToString(),p=hits?.Select(p=>new {id=p.Handle.ToString(),p.Layer,color=p.Color.ToString(), width=p.ConstantWidth}).ToArray()});
}}
return new {shapes,rows};
}
