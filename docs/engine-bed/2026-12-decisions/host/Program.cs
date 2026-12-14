// The bridge's orders on random parties: every party fights the same seeds under every order.
// host <parties> <fights each> <first seed> [rules]
// With "rules" the arms are No. 19 and No. 5 as the game asks for them, against the fight without the two.
using Domina.Core.Combat; using Domina.Core.Model; using Domina.Core.Rng; using Domina.Game.Combat; using Domina.Sim;
int parties=int.Parse(args[0]), fights=int.Parse(args[1]); ulong first=ulong.Parse(args[2]);
const TrialRules before=TrialRulesText.InTheFight&~TrialRules.BridgeHealthFirst&~TrialRules.UnarmedNoCharge;
(TrialRules Trial,BridgeOrder Order)[] orders=args.Length>3&&args[3]=="rules"
  ? [(before,0),(before|TrialRules.BridgeHealthFirst,0),(before|TrialRules.UnarmedNoCharge,0),(TrialRulesText.InTheFight,0)]
  : [..Enum.GetValues<BridgeOrder>().Select(o=>(before,o))];
foreach (string bed in new[]{"3v3","patrol","3v3-armored"}) {
  var won=new int[orders.Length][]; var dead=new int[orders.Length][];
  for(int o=0;o<orders.Length;o++){won[o]=new int[parties];dead[o]=new int[parties];}
  Parallel.For(0,parties,p=>{
    var r=new SeededRandom(first*7919+(ulong)p); var share=new Dictionary<WarriorId,double>();
    Weapon[] w=[Weapon.Katana(),Weapon.Katana(),Weapon.Nodachi(),Weapon.Yari(),Weapon.Tetsubo(),Weapon.Tanto()]; Armor[] a=[Armor.None(),Armor.Light(),Armor.Medium(),Armor.Heavy()];
    var rec=WarriorStats.Recruit(); double v(double x)=>x*(0.75+0.75*r.NextDouble());
    var made=Enumerable.Range(1,3).Select(i=>{ share[new(i)]=0.5+0.5*r.NextDouble(); return (v(rec.MaxHealth),v(rec.Aggression),v(rec.Defense),v(rec.Evasion),v(rec.Strength),v(rec.Accuracy),v(rec.Speed),w[r.NextInt(w.Length)],a[r.NextInt(4)],r.NextDouble()<0.25); }).ToArray();
    for(int o=0;o<orders.Length;o++) for(int f=0;f<fights;f++){
      var men=made.Select((m,i)=>new Warrior(new WarriorId(i+1),"M"+i,rec with{MaxHealth=m.Item1,Aggression=m.Item2,Defense=m.Item3,Evasion=m.Item4,Strength=m.Item5,Accuracy=m.Item6,Speed=m.Item7},m.Item8,m.Item9,m.Item10?ThrownWeapon.Shuriken():null)).ToArray();
      var set=new BattleSetup(men,Scenarios.Find(bed)!.Build().EnemySide){Field=FieldFeature.Bridge,StartingHealthShare=share,Trial=orders[o].Trial,Tuning=CombatTuning.Default with{BridgeOrder=orders[o].Order}};
      var res=EngineFightRunner.Instance.Fight(set,new SeededRandom(first+(ulong)(p*100_003L+f)));
      if(res.Outcome==BattleOutcome.PlayerVictory)won[o][p]++; dead[o][p]+=res.Summaries.Count(s=>s.Team==0&&s.Died); } });
  double M(IEnumerable<double> x)=>x.Average(); double E(double[] x)=>Math.Sqrt(x.Select(y=>(y-x.Average())*(y-x.Average())).Sum()/(x.Length-1)/x.Length);
  for(int o=0;o<orders.Length;o++){ var dw=won[o].Zip(won[0],(x,y)=>100.0*(x-y)/fights).ToArray(); var dd=dead[o].Zip(dead[0],(x,y)=>100.0*(x-y)/fights/3).ToArray();
    Console.WriteLine($"| {bed} | {TrialRulesText.Format(orders[o].Trial)} {orders[o].Order} | {M(won[o].Select(x=>100.0*x/fights)):F2} | {dw.Average():+0.00;-0.00;0.00} ± {E(dw):F2} | {M(dead[o].Select(x=>100.0*x/fights/3)):F2} | {dd.Average():+0.00;-0.00;0.00} ± {E(dd):F2} |"); } }
