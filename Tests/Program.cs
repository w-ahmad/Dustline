using Dustline;
for(int i=0;i<3;i++)for(int j=0;j<3;j++){
var g=new Game(new(){Car=i,Region=j,Owned=[true,true,true]});
g.Choose(ActionId.Start);
int air=0;
for(int k=0;k<3600 && g.Mode==Screen.Drive;k++){
var r=g.Truck; g.Advance(1d/60,r.Grounded?(r.Vx>8?0:1):Math.Clamp(-r.Pitch*7-r.Rate*3,-1,1));
if(!g.Truck.Grounded)air++;
if(i+j==0 && k%120==0)Console.WriteLine($"{g.Truck.X:f1} {g.Truck.Vx:f1} {g.Truck.Pitch:f2} {g.Fuel:f1}");
}
Console.WriteLine($"{i}/{j} {g.Result} {g.Distance}m {g.Earned} coins air={air}");
}
System.Globalization.CultureInfo.CurrentCulture=System.Globalization.CultureInfo.InvariantCulture;
for(int i=0;i<4;i++){
var g=new Game(new(){Car=i%3,Region=i%3,Owned=[true,true,true]});
if(i>0){g.Choose(ActionId.Start);for(int j=0;j<164;j++)g.Advance(1d/60,1);}
var svg=new Svg();
new Scene(g,svg).Draw();
svg.Write($"../shot{i}.svg");}
