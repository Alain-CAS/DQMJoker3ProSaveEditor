using System.IO;
namespace DQMJoker3Pro;

internal sealed record FormOption(uint Id,string Text);
internal sealed record SizePlan(uint[] Traits,uint[] Stats,uint Hp,uint Mp,string Preview,string Warnings);

internal partial class Monster
{
    static string L(string es,string en)=>Lang.English?en:es;
    public uint Body=>Propertys[0].Value;
    public static int Spaces(uint size)=>Math.Max(1,Profile.Extra(size)+1);
    public static string BodyText(uint size)=>Profile.Name(size)+" · "+Spaces(size);
    public string BodyLabel=>BodyText(Body)+" …";
    public static FormOption[] Forms()=>Enumerable.Range(70,5).Select(i=>new FormOption((uint)i,BodyText((uint)i))).ToArray();
    public static bool AllowedTrait(int slot,uint id)=>slot==0?id is >=70 and <=74:id is <70 or >74;
    public bool UsesNatural=>Reference?.Natural(Body,Plus) is {Length:9} natural &&
        TraitIds.Where(t=>t!=0).SequenceEqual(natural.Where(t=>t!=0));

    public static string BudgetWarning(uint[] ids,uint plus,bool star){
        var b=Budget.For(ids,plus);
        int cap=star?b.Advanced:b.Standard;
        var issues=new List<string>();
        if(b.Used>b.Slots)issues.Add(L($"Sobran {b.Used-b.Slots} rasgos ({b.Used}/{b.Slots})",$"Too many traits ({b.Used}/{b.Slots})"));
        if(b.Total>cap)issues.Add(L($"Coste excesivo ({b.Total}/{cap})",$"Over budget ({b.Total}/{cap})"));
        if(ids.Skip(1).Any(t=>!AllowedTrait(1,t))||!AllowedTrait(0,ids[0]))issues.Add(L("Revisa el rasgo de tamaño","Check the size trait"));
        return string.Join(" · ",issues);
    }
    public string IssuesFor(uint[] ids){
        var problems=new List<string>{BudgetWarning(ids,Plus,DoubleStar)};
        int slots=3+Profile.Extra(ids[0])+(DoubleStar?1:0);
        var extra=Skills.Select((s,i)=>(s,i)).Where(x=>x.i>=slots && (x.s.ID!=0||x.s.Point!=0)).Select(x=>x.i+1).ToArray();
        if(extra.Length!=0)problems.Add(L("Habilidades fuera del límite en las filas ","Skills over the limit in rows ")+string.Join(", ",extra));
        return string.Join(" · ",problems.Where(s=>s!=""));
    }
    public string SizeWarning=>IssuesFor(TraitIds);
    public int TeamUsage(uint target,IEnumerable<Monster> party){
        int pos=Position;
        if(pos>=8)return 0;
        return Spaces(target)+party.Where(x=>x.Serial!=Serial && x.Position/4==pos/4).Sum(x=>Spaces(x.Body));
    }

    static uint ScalePool(uint now,uint oldMax,uint newMax){
        if(now==0 || newMax==0)return 0;
        if(now>=oldMax)return Math.Min(9999u,newMax+(now-oldMax));
        return Math.Max(1u,(uint)Math.Round((decimal)now*newMax/oldMax,MidpointRounding.AwayFromZero));
    }
    public SizePlan PlanSize(uint target,bool natural){
        if(!AllowedTrait(0,target))throw new InvalidDataException(L("Elige un tamaño válido.","Select a valid size."));
        var ids=TraitIds;
        if(natural){
            ids=Reference?.Natural(target,Plus)??[];
            if(ids.Length!=9)throw new InvalidDataException(L("No hay una combinación natural fiable. Desmarca la opción de rasgos naturales.","No reliable natural set. Clear the natural traits option."));
        }
        ids[0]=target;
        for(int i=1;i<ids.Length;i++)if(!AllowedTrait(i,ids[i]))ids[i]=0;
        var from=Limits();var to=LimitsFor(ids);
        var notes=new List<string>{IssuesFor(ids)};
        var stats=new uint[]{MaxHP,MaxMP,Offense,Defense,Speed,Wise};
        var lines=new List<string>();
        if(from.Count!=6||to.Count!=6||from.Any(x=>x.Actual<=0)||to.Any(x=>x.Actual<=0)){
            notes.Add(L("Sin máximos fiables. Se conservarán las estadísticas.","Caps unavailable. Stats will be preserved."));
        }else{
            for(int i=0;i<6;i++){
                var cap=Math.Min(9999,to[i].Actual);
                var value=(decimal)stats[i]*to[i].Actual/from[i].Actual;
                uint next=(uint)Math.Clamp(Math.Round(value,MidpointRounding.AwayFromZero),stats[i]==0&&i!=0?0:1,cap);
                lines.Add($"{to[i].Stat}   {stats[i]} → {next}   / {cap}");
                stats[i]=next;
            }
        }
        uint hp=ScalePool(HP,MaxHP,stats[0]),mp=ScalePool(MP,MaxMP,stats[1]);
        lines.Add(L($"PV actuales {HP} → {hp}     PM actuales {MP} → {mp}",$"Current HP {HP} → {hp}     Current MP {MP} → {mp}"));
        lines.Add("\n"+Budget.For(ids,Plus).Summary);
        lines.Add(string.Join(" · ",ids.Where(t=>t!=0).Select(Profile.Name)));
        int slots=3+Profile.Extra(target)+(DoubleStar?1:0);
        lines.Add(L($"Árboles disponibles · {slots}",$"Available skill trees · {slots}"));
        if(!CodeMatches())notes.Add(L("El código inicial no coincide. Revisa y reconstruye la ficha por separado.","Original code mismatch. Review and rebuild separately."));
        return new(ids,stats,hp,mp,string.Join("\n",lines),string.Join("\n",notes.Where(s=>s!="")));
    }
    public void ResizeBody(uint target,bool natural){
        if(target==Body)return;
        var plan=PlanSize(target,natural);
        var before=Data.ReadValue(mAddress,236);
        bool auto=CodeMatches();
        int logStart=Data.History.Count;
        try{
            for(int i=0;i<9;i++)if(Propertys[i].Value!=plan.Traits[i])Propertys[i].Value=plan.Traits[i];
            MaxHP=plan.Stats[0];MaxMP=plan.Stats[1];Offense=plan.Stats[2];Defense=plan.Stats[3];
            Speed=plan.Stats[4];Wise=plan.Stats[5];HP=plan.Hp;MP=plan.Mp;
            if(auto&&!CodeMatches())throw new InvalidDataException(L("No se pudo actualizar el código.","Code update failed."));
        }catch{
            Data.WriteValue(mAddress,before);
            Data.History.RemoveRange(logStart,Data.History.Count-logStart);
            PropertyChanged?.Invoke(this,new(string.Empty));throw;
        }
        StageChanged();
    }
}

public partial class MainWindow
{
    string PendingSizes(){
        var problems=new List<string>();
        var group=Model.Monsters.Where(m=>m.Position<8).GroupBy(m=>m.Position/4);
        foreach(var members in group){
            int used=members.Sum(m=>Monster.Spaces(m.Body));
            if(used>4)problems.Add(members.First().Squad+" · "+used+"/4 "+(Lang.English?"spaces":"plazas"));
        }
        var original=SaveData.Instance().Start;
        foreach(var m in Model.Monsters){
            int start=0x3ec+240*(int)m.Slot+56;
            if(original!=null && original.AsSpan(start,54).SequenceEqual(SaveData.Instance().ReadValue((uint)start,54)))continue;
            if(m.SizeWarning is {Length:>0} alert)problems.Add($"#{m.Serial} {m.Name} · {alert}");
        }
        if(problems.Count==0)return "";
        return (Lang.English?"Check size and slots":"Revisa el tamaño y las ranuras")+"\n"+string.Join("\n",problems.Take(6))+(problems.Count>6?$"\n… +{problems.Count-6}":"")+"\n\n";
    }
    void SizeClick(object sender,System.Windows.RoutedEventArgs e){
        if(Pick() is not Monster m)return;
        var p=PanelFor((Lang.English?"Change size · ":"Cambiar tamaño · ")+m.Name,
            (Lang.English?"Current":"Actual")+" · "+Monster.BodyText(m.Body)+"     "+(Lang.English?"Species default":"Original de la especie")+" · "+(m.Reference is {} r?Profile.Name(r.Traits[0]):"—"));
        var list=new System.Windows.Controls.ComboBox{ItemsSource=Monster.Forms().Where(x=>x.Id!=m.Body).ToArray(),DisplayMemberPath="Text",SelectedValuePath="Id",Margin=new System.Windows.Thickness(0,12,0,6),Padding=new System.Windows.Thickness(6)};
        var reset=new System.Windows.Controls.CheckBox{Content=Lang.English?"Replace custom traits with natural traits for this size":"Sustituir los rasgos personalizados por los naturales del nuevo tamaño",IsChecked=m.UsesNatural};
        p.Children.Add(list);p.Children.Add(reset);
        Caption(p,Lang.English?"Stats scale with estimated caps and are limited to the new caps. Skills and points are kept. Check any excess before saving.":"Las estadísticas se ajustan en proporción a los máximos estimados, sin superar los nuevos topes. Se conservan las habilidades y sus puntos. Revisa los excesos antes de guardar.");
        var preview=new System.Windows.Controls.TextBlock{TextWrapping=System.Windows.TextWrapping.Wrap,Margin=new System.Windows.Thickness(0,10,0,6),LineHeight=21};
        var alert=new System.Windows.Controls.TextBlock{TextWrapping=System.Windows.TextWrapping.Wrap,Foreground=System.Windows.Media.Brushes.Firebrick,FontWeight=System.Windows.FontWeights.SemiBold};
        p.Children.Add(preview);p.Children.Add(alert);
        void Draw(){
            if(list.SelectedValue is not uint value)return;
            try{
                var plan=m.PlanSize(value,reset.IsChecked==true);
                int total=m.TeamUsage(value,Model.Monsters);
                preview.Text=plan.Preview+(total==0?"":$"\n{m.Squad} · {total}/4");
                alert.Text=plan.Warnings;
                if(total>4)alert.Text+="\n"+(Lang.English?"Party exceeds four spaces. Move a monster to reserve in game first.":"El grupo supera cuatro plazas. Pasa antes un monstruo a la reserva en el juego.");
            }catch(System.IO.InvalidDataException ex){preview.Text="";alert.Text=ex.Message;}
        }
        list.SelectionChanged+=(_,_)=>Draw();reset.Click+=(_,_)=>Draw();
        list.SelectedIndex=0;Draw();
        DialogFor(p,()=>{
            if(list.SelectedValue is uint value){
                m.ResizeBody(value,reset.IsChecked==true);
                RefreshTab();
            }
        });
    }
}
