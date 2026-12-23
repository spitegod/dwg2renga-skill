var d=Autodesk.AutoCAD.ApplicationServices.Application.DocumentManager.MdiActiveDocument;
using(var tr=d.Database.TransactionManager.StartOpenCloseTransaction()){
var b=(BlockTableRecord)tr.GetObject(SymbolUtilityServices.GetBlockModelSpaceId(d.Database),OpenMode.ForRead);
double x0=double.PositiveInfinity,y0=x0,x1=double.NegativeInfinity,y1=x1;
var edge=new string[4];int count=0;var skip=new System.Collections.Generic.Dictionary<string,int>();
foreach(var id in b){
var e=(Entity)tr.GetObject(id,OpenMode.ForRead);
var layer=(LayerTableRecord)tr.GetObject(e.LayerId,OpenMode.ForRead);
if(!e.Visible||layer.IsOff||layer.IsFrozen||e.Layer=="DWG-FRAME")continue;
try{
var g=e.GeometricExtents;
if(g.MinPoint.X<x0){x0=g.MinPoint.X;edge[0]=e.Handle+":"+e.GetType().Name;}
if(g.MinPoint.Y<y0){y0=g.MinPoint.Y;edge[1]=e.Handle+":"+e.GetType().Name;}
if(g.MaxPoint.X>x1){x1=g.MaxPoint.X;edge[2]=e.Handle+":"+e.GetType().Name;}
if(g.MaxPoint.Y>y1){y1=g.MaxPoint.Y;edge[3]=e.Handle+":"+e.GetType().Name;}
count++;
}catch(Autodesk.AutoCAD.Runtime.Exception ex){var k=e.GetType().Name+":"+ex.ErrorStatus;skip[k]=skip.ContainsKey(k)?skip[k]+1:1;}
}
return new {x0,y0,x1,y1,count,edge,skip,units=d.Database.Insunits.ToString(),model=d.Database.TileMode};
}
