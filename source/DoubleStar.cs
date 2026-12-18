using System.IO;
using System.Windows;
namespace DQMJoker3Pro;

internal partial class Monster
{
    // Bit independiente de los dos bits inferiores del byte de estado.
    public bool DoubleStar=>(Data.ReadNumber(mAddress+61,1)&4)!=0;
    public bool StandardMode=>!DoubleStar;
    public int LevelLimit=>DoubleStar?120:Plus switch{<4=>50,<10=>75,_=>100};
    public int AbilitySlots=>3+Profile.Extra(Propertys[0].Value)+(DoubleStar?1:0);
    public IEnumerable<Skill> ShownSkills=>Skills.Take(AbilitySlots==7||Skills[6].ID!=0||Skills[6].Point!=0?7:6);
    public string StageInfo=>(Lang.English ? $"{PlusLabel} · Max level {LevelLimit} · {AbilitySlots} trees · Max cost {(DoubleStar?Estimate.Advanced:Estimate.Standard)}" : $"{PlusLabel} · Nivel máx. {LevelLimit} · {AbilitySlots} árboles · Coste máx. {(DoubleStar?Estimate.Advanced:Estimate.Standard)}");
    public string DowngradeIssue()
    {
        if(Lv>100)return (Lang.English ? "Level exceeds 100." : "El nivel supera 100.");
        if(Skills.Skip(3+Profile.Extra(Propertys[0].Value)).Any(s=>s.ID!=0||s.Point!=0))return (Lang.English ? "Extra skill slot contains data." : "Hay datos en una ranura adicional de habilidades.");
        if(Estimate.Standard>0 && Estimate.Total>Estimate.Standard)return (Lang.English ? "Traits exceed normal cost." : "Los rasgos superan el coste normal.");
        return "";
    }
    public void SetDoubleStar(bool enable)
    {
        if(DoubleStar==enable)return;
        if(enable && Plus!=100)throw new InvalidDataException((Lang.English ? "Select +100 before enabling double star." : "Selecciona +100 antes de activar la doble estrella."));
        if(!enable && DowngradeIssue() is {Length:>0} issue)throw new InvalidDataException(issue);
        Data.WriteBit(mAddress+61,2,enable);
        StageChanged();
    }
    void StageChanged()
    {
        foreach(string s in new[]{nameof(DoubleStar),nameof(StandardMode),nameof(PlusLabel),nameof(LevelLimit),nameof(AbilitySlots),nameof(ShownSkills),nameof(StageInfo)})
            PropertyChanged?.Invoke(this,new(s));
        RefreshCosts();
    }
}
public partial class MainWindow
{
    void FilterStars(object sender,RoutedEventArgs e)=>RefreshTab();
    void StarsClick(object sender,RoutedEventArgs e)
    {
        if(Pick() is not Monster m)return;
        bool enable=!m.DoubleStar;
        var panel=PanelFor((Lang.English ? "★★ synthesis · " : "Síntesis ★★ · ")+m.Name,(Lang.English ? $"No. {m.Serial} · {m.StageInfo}\nThis save contains {Model.Monsters.Count(x=>x.DoubleStar)} monsters marked ★★." : $"N.º {m.Serial} · {m.StageInfo}\nEn esta partida hay {Model.Monsters.Count(x=>x.DoubleStar)} ejemplares con marca ★★."));
        Caption(panel,Monster.StoryStars()+(Lang.English ? "\nEstimated story progress. Only this monster will change." : "\nLectura estimada de la historia. Esta ventana solo cambia la ficha individual."));
        Caption(panel,(Lang.English ? "Double star raises the level cap to 120, adds a skill tree and increases the trait budget by 20%. Estimated growth is 10% above +100." : "La doble estrella amplía el nivel máximo a 120, añade un árbol de habilidades y eleva el presupuesto de rasgos un 20 %. Se estima un 10 % más de crecimiento respecto a +100."));
        Caption(panel,(Lang.English ? "Experimental. Story progress, EXP and stats remain unchanged. The monster may become invalid. Test on a copy." : "Edición experimental individual. No desbloquea la historia, no recalcula experiencia ni atributos y puede invalidar al ejemplar. Prueba en una copia."));
        string reason=enable?(m.Plus==100?"":(Lang.English ? "Select +100 under Synthesis first and check traits." : "Primero selecciona +100 en Síntesis y revisa sus rasgos.")):m.DowngradeIssue();
        if(reason!=""){Caption(panel,reason);DialogFor(panel);return;}
        Caption(panel,enable?(Lang.English ? "Apply enables ★★ for this monster." : "Aplicar activará ★★ en este ejemplar."):(Lang.English ? "Apply removes ★★ and keeps +100." : "Aplicar quitará ★★ y mantendrá +100."));
        DialogFor(panel,()=>{if(Confirm(enable?(Lang.English ? "Enable ★★ for this monster?" : "¿Activar ★★ en este ejemplar?"):(Lang.English ? "Return to +100 without double star?" : "¿Volver a +100 sin doble estrella?")))m.SetDoubleStar(enable);});
    }
}
