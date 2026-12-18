using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace DQMJoker3Pro;

internal sealed record SeedRow(string Label,uint Base,uint Gain,uint Limit,uint Cost)
{
    public uint Total=>Base+Gain;
}
internal partial class Monster
{
    static string[] SeedLabels=>[(Lang.English ? "Max HP" : "PV máximos"),(Lang.English ? "Max MP" : "PM máximos"),(Lang.English ? "Attack" : "Ataque"),(Lang.English ? "Defence" : "Defensa"),(Lang.English ? "Agility" : "Agilidad"),(Lang.English ? "Wisdom" : "Sabiduría")];
    static uint Weight(int i)=>i is 0 or 2?2u:1u;
    uint SeedGain(int i)=>Data.ReadNumber(mAddress+128+(uint)i*2,2);
    public SeedRow[] SeedRows()
    {
        uint[] stats=[MaxHP,MaxMP,Offense,Defense,Speed,Wise];
        return SeedLabels.Select((label,i)=>new SeedRow(label,stats[i],SeedGain(i),200/Weight(i),SeedGain(i)*Weight(i))).ToArray();
    }
    public uint SeedCost=>(uint)SeedRows().Sum(r=>(int)r.Cost);
    public bool SeedsValid=>SeedCost<=600 && SeedRows().All(r=>r.Gain<=r.Limit);
    public string Forecast(int i)
    {
        if(!SeedsValid)return (Lang.English ? "Outside known limits. Simulation unavailable." : "Datos fuera de los límites conocidos. No se puede simular.");
        var rows=SeedRows();
        var r=rows[i];
        if(r.Gain==r.Limit)return (Lang.English ? "Seed bonus already at maximum." : "Este atributo ya está al máximo de simientes.");
        var cost=SeedCost+200-r.Cost;
        string gain=$"{r.Label} +{r.Limit-r.Gain}   ·   {r.Total} → {r.Base+r.Limit}. ";
        if(cost<=600)return gain+(Lang.English ? $"No losses. {600-cost} points would remain." : $"Sin pérdidas. Quedarían {600-cost} puntos libres.");
        var others=rows.Where((x,k)=>k!=i && x.Cost>0).OrderBy(x=>x.Cost).ToList();
        var first=others.TakeWhile(x=>x.Cost==others[0].Cost).ToList();
        var excess=cost-600;
        var names=string.Join(", ",first.Select(x=>x.Label));
        return gain+(Lang.English ? $"Frees {excess} points from other bonuses. " : $"Se liberarán {excess} puntos de otras mejoras. ")+
            (first.Count>1?(Lang.English ? $"The game chooses randomly between {names}." : $"El juego elige al azar entre {names}."):(Lang.English ? $"{names} is reduced first." : $"Primero se reduce {names}."))+
            (excess>first[0].Cost?(Lang.English ? " More than one bonus must be reduced." : " Hará falta reducir más de una mejora."):"");
    }
}
public partial class MainWindow
{
    void SeedsClick(object sender,RoutedEventArgs e)
    {
        if(Pick() is not Monster m)return;
        var rows=m.SeedRows();
        var p=PanelFor((Lang.English ? "Seeds · " : "Simientes · ")+m.Name,(Lang.English ? $"Level {m.Lv}   ·   {m.PlusLabel}   ·   {m.SeedCost} / 600 points   ·   " : $"Nivel {m.Lv}   ·   {m.PlusLabel}   ·   {m.SeedCost} / 600 puntos   ·   ")+
            (m.SeedsValid?(Lang.English ? $"{600-m.SeedCost} available" : $"{600-m.SeedCost} disponibles"):(Lang.English ? "Outside known limits" : "Fuera de los límites conocidos")));
        p.Children.Add(new ProgressBar{Maximum=600,Value=m.SeedCost,Height=9,Margin=new Thickness(0,5,0,14)});
        var grid=new DataGrid{AutoGenerateColumns=false,IsReadOnly=true,CanUserAddRows=false,CanUserSortColumns=false,
            HeadersVisibility=DataGridHeadersVisibility.Column,RowHeight=32,ItemsSource=rows};
        foreach(var (label,key) in new[]{((Lang.English ? "Attribute" : "Atributo"),"Label"),("Base","Base"),((Lang.English ? "Bonus" : "Mejora"),"Gain"),((Lang.English ? "Bonus cap" : "Tope mejora"),"Limit"),((Lang.English ? "Cost" : "Coste"),"Cost"),("Subtotal","Total")})
            grid.Columns.Add(new DataGridTextColumn{Header=label,Binding=new Binding(key),Width=new DataGridLength(key=="Label"?1.5:1,DataGridLengthUnitType.Star)});
        p.Children.Add(grid);
        Caption(p,(Lang.English ? "Subtotal includes base stats and seeds only. Each HP or attack point costs 2 points. Other stats cost 1." : "El subtotal suma la base y las simientes. Excluye habilidades y equipo. Cada PV o punto de ataque cuesta 2 puntos. Los demás cuestan 1."));
        Caption(p,(Lang.English ? "Simulate using a super seed" : "Simular una supersimiente en el juego"));
        var pick=new ComboBox{ItemsSource=rows,DisplayMemberPath="Label",Padding=new Thickness(6)};
        p.Children.Add(pick);
        var note=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,6),MinHeight=58,FontWeight=FontWeights.SemiBold};
        p.Children.Add(note);
        pick.SelectionChanged+=(_,_)=>{if(pick.SelectedIndex>=0)note.Text=m.Forecast(pick.SelectedIndex);};
        pick.SelectedIndex=Math.Max(0,Array.FindIndex(rows,r=>r.Gain<r.Limit));
        Caption(p,(Lang.English ? "Read-only preview. Leaves items and save data unchanged." : "Vista previa de solo lectura. No consume objetos ni modifica la partida."));
        DialogFor(p);
    }
}
