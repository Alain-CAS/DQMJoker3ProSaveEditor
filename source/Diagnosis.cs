using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace DQMJoker3Pro;

internal partial class Monster
{
    static readonly Dictionary<uint,string[]> trees=Profile.Read("SkillCaps").ToDictionary(r=>uint.Parse(r[0]));
    static uint CapOf(Skill s)=>trees.TryGetValue(s.ID,out var row)?uint.Parse(row[1]):0;
    static uint Excess(Skill s)=>CapOf(s) is uint cap && cap>0 && s.Point>cap?s.Point-cap:0;
    public uint Refund=>(uint)Skills.Sum(s=>(int)Excess(s));
    uint Bonus(string stat)
    {
        uint total=0;
        foreach(var s in Skills)
            if(trees.TryGetValue(s.ID,out var row))
                foreach(var entry in row.Skip(2)){
                    var b=entry.Split(',');
                    if(b[1]==stat && s.Point>=uint.Parse(b[0]))total+=uint.Parse(b[2]);
                }
        return total;
    }
    // Hipótesis para síntesis ordinaria. Nunca sobrescribir los metadatos de los padres.
    uint Stamp(int i)=>Data.ReadNumber(Branch(i)+30,2);
    public uint[] Candidates()
    {
        if(Plus>100 || Ancestor(0,0)==0 || Ancestor(1,0)==0 ||
            Stamp(0) is <1 or >101 || Stamp(1) is <1 or >101)return [];
        uint sum=Stamp(0)+Stamp(1)-2;
        return new uint[]{1,6,11}.Select(x=>Math.Min(100u,sum+x)).Distinct().ToArray();
    }
    public IEnumerable<string> DiagnosticNotes()
    {
        if(Data.Start is {} initial && BitConverter.ToUInt32(initial,(int)mAddress-4)==0 && Serial!=0)
            yield return Data.Preserved.Contains(Serial)?(Lang.English ? "Original serial transfer · check in game" : "Transferencia con serie original · verificar en el juego"):CodeMatches()?(Lang.English ? "New calculated code · check in game" : "Alta con código calculado · comprobar en el juego"):(Lang.English ? "Risk · missing original serial. The game may reject this monster and its offspring" : "Riesgo · alta sin serie original. El juego puede rechazar al ejemplar y su descendencia");
        if(CompareNote() is {Length:>0} difference)yield return difference;
        if(EmptyPattern)yield return (Lang.English ? "Risk · missing internal data · rebuild available" : "Riesgo · Campos internos a cero · reconstrucción disponible"); else if(!CodeMatches())yield return (Lang.English ? "Risk · code mismatch" : "Riesgo · el código no coincide con la ficha");
        foreach(var s in Skills.Where(s=>Excess(s)>0))
            yield return (Lang.English ? $"Tree {s.ID} · {s.Point} of {CapOf(s)} points" : $"Árbol {s.ID} · {s.Point} puntos de {CapOf(s)}");
        if(!SeedsValid)yield return (Lang.English ? "Seeds exceed individual or 600-point limit" : "Simientes por encima del límite individual o de los 600 puntos");
        if(HP>MaxHP+SeedGain(0)+Bonus("H"))yield return (Lang.English ? $"HP {HP} exceeds base and known bonuses · check equipment" : $"PV {HP} sobre base y bonificaciones conocidas · revisar equipo");
        if(MP>MaxMP+SeedGain(1)+Bonus("M"))yield return (Lang.English ? $"MP {MP} exceeds base and known bonuses · check equipment" : $"PM {MP} sobre base y bonificaciones conocidas · revisar equipo");
        var options=Candidates();
        if(options.Length>0 && !options.Contains(Plus))yield return (Lang.English ? "Unusual synthesis for estimated pedigree (experimental)" : "Síntesis atípica según el linaje estimado (experimental)");
    }
    public bool CanChange(uint value)=>!DoubleStar && Lv==1 && Exp==0 && !Candidates().Contains(Plus) && Candidates().Contains(value)
        && Reference?.Natural(TraitIds[0],value).Length==9 &&
        TraitIds.Where(t=>t!=0).SequenceEqual(Reference.Natural(TraitIds[0],Plus).Where(t=>t!=0))
        && TraitIds[0]!=0;
    public void Repair(bool refund,uint value)
    {
        if(refund && (Refund==0 || SkillPoint+Refund>999))throw new InvalidDataException((Lang.English ? "Refund would exceed the 999-point limit." : "No se pueden devolver los puntos sin exceder el límite de 999."));
        if(value!=Plus && !CanChange(value))throw new InvalidDataException((Lang.English ? "Cannot apply this synthesis value." : "No se puede aplicar este valor de síntesis."));
        if(refund){
            uint back=Refund;
            foreach(var s in Skills.Where(s=>Excess(s)>0))s.Point=CapOf(s);
            SkillPoint+=back;
        }
        if(value!=Plus){Plus=value;RestoreNatural();}
    }
    public string Report()
    {
        var lines=new List<string>{StageInfo};
        if(EmptyPattern)lines.Add((Lang.English ? "Missing code. Try Rebuild selected on a copy.\n" : "Falta el código. Prueba Reconstruir selección en una copia.\n"));
        var info=Info.Instance();
        foreach(var s in Skills.Where(s=>s.ID!=0))
            lines.Add($"{info.Search(info.Skill,s.ID)?.Name??s.ID.ToString()}   ·   {s.Point} / {(CapOf(s)==0?(Lang.English ? "no reference" : "sin referencia"):CapOf(s).ToString())}");
        lines.Add((Lang.English ? $"\nCurrent HP {HP}  ·  base {MaxHP} + {SeedGain(0)} from seeds + {Bonus("H")} from trees\nCurrent MP {MP}  ·  base {MaxMP} + {SeedGain(1)} from seeds + {Bonus("M")} from trees" : $"\nPV actuales {HP}  ·  base {MaxHP} + {SeedGain(0)} de simientes + {Bonus("H")} de árboles\nPM actuales {MP}  ·  base {MaxMP} + {SeedGain(1)} de simientes + {Bonus("M")} de árboles"));
        lines.Add((Lang.English ? $"Seeds · {SeedCost} of 600 points" : $"Simientes · {SeedCost} de 600 puntos"));
        lines.Add((Lang.English ? "Estimated bonuses exclude accessories. HP and MP stay unchanged." : "Las bonificaciones son estimaciones sin accesorios. No se modifican los PV ni los PM."));
        var opts=Candidates();
        if(opts.Length==0)lines.Add((Lang.English ? "\nInsufficient data to estimate synthesis." : "\nSin datos suficientes para estimar la síntesis."));
        else{
            lines.Add((Lang.English ? $"\nEstimated parents +{Stamp(0)-1} and +{Stamp(1)-1}. Possible normal synthesis by combined parent level." : $"\nProgenitores estimados en +{Stamp(0)-1} y +{Stamp(1)-1}. Síntesis ordinaria posible según la suma de niveles de ambos padres."));
            lines.Add(string.Join("    ·    ",new[]{(Lang.English ? "Up to 30" : "Hasta 30"),"31–75",(Lang.English ? "76 or more" : "76 o más")}.Select((t,i)=>t+" → +"+opts[Math.Min(i,opts.Length-1)])));
            lines.Add((Lang.English ? "Experimental pedigree estimate. Special methods or previous edits may affect accuracy." : "Lectura experimental del linaje. Puede fallar con métodos especiales o ediciones previas."));
        }
        return string.Join("\n",lines);
    }
}
public partial class MainWindow
{
    void RepairClick(object sender,RoutedEventArgs e)
    {
        if(ReviewGrid.SelectedItem is not Finding f){MessageBox.Show((Lang.English ? "Select a review row." : "Selecciona una fila de la revisión."));return;}
        var m=f.Target;
        var p=PanelFor((Lang.English ? "Diagnosis · " : "Diagnóstico · ")+m.Name,(Lang.English ? $"{m.Squad}   ·   No. {m.Serial}   ·   Level {m.Lv}   ·   EXP {m.Exp}   ·   {m.PlusLabel}   ·   {m.SkillPoint} free points\n\n" : $"{m.Squad}   ·   N.º {m.Serial}   ·   Nivel {m.Lv}   ·   EXP {m.Exp}   ·   {m.PlusLabel}   ·   {m.SkillPoint} puntos libres\n\n")+m.Report());
        if(f.Notes.Length!=0)Caption(p,f.Notes);
        var back=new CheckBox{Content=(Lang.English ? $"Refund {m.Refund} excess points to this monster" : $"Devolver {m.Refund} puntos sobrantes a la reserva de puntos del monstruo"),Margin=new Thickness(0,10,0,0)};
        bool canRefund=m.Refund>0 && m.SkillPoint+m.Refund<=999;
        if(canRefund)p.Children.Add(back);
        else if(m.Refund>0)Caption(p,(Lang.English ? "Refund would exceed 999 free points." : "Devolución bloqueada porque se superarían los 999 puntos libres."));
        var choices=m.Candidates().Where(m.CanChange).ToArray();
        var pick=new ComboBox{Margin=new Thickness(0,6,0,0),Padding=new Thickness(5)};
        pick.Items.Add((Lang.English ? "Keep synthesis and traits" : "Conservar síntesis y rasgos"));
        foreach(var n in choices)pick.Items.Add((Lang.English ? $"Try +{n} and adjust natural traits" : $"Probar +{n} y ajustar los rasgos naturales"));
        pick.SelectedIndex=0;
        if(choices.Length>0){
            Caption(p,(Lang.English ? "Test on a copy. Keep synthesis if parent levels are unknown." : "Solo para una prueba en una copia. Si desconoces los niveles de los padres, conserva la síntesis."));
            p.Children.Add(pick);
        }
        if(!canRefund && choices.Length==0){
            Caption(p,(Lang.English ? "No automatic fix available. Confirm eligibility in game." : "Sin corrección automática propuesta. La revisión local no certifica la validez en el juego."));
            DialogFor(p);return;
        }
        DialogFor(p,()=>{
            bool refund=back.IsChecked==true;
            uint n=pick.SelectedIndex>0?choices[pick.SelectedIndex-1]:m.Plus;
            if(!refund && n==m.Plus)return;
            string Names(uint[] a)=>string.Join(", ",a.Where(v=>v!=0).Select(Profile.Name));
            string msg=refund?(Lang.English ? $"Free points from {m.SkillPoint} to {m.SkillPoint+m.Refund}. Only excess points are removed.\n" : $"Puntos libres de {m.SkillPoint} a {m.SkillPoint+m.Refund}. Se recortan solo los excesos.\n"):"";
            if(n!=m.Plus)msg+=(Lang.English ? $"Synthesis +{m.Plus} → +{n}\n{Names(m.TraitIds)}\n→ {Names(m.Reference!.Natural(m.TraitIds[0],n))}\n" : $"Síntesis +{m.Plus} → +{n}\n{Names(m.TraitIds)}\n→ {Names(m.Reference!.Natural(m.TraitIds[0],n))}\n");
            if(!Confirm(msg+(Lang.English ? "Apply to " : "¿Aplicar a ")+m.Name+(Lang.English ? " in memory? Save a copy to test." : " en memoria? Guarda una copia para probarlo.")))return;
            m.Repair(refund,n);
            RefreshTab();
            ReviewGrid.SelectedItem=ReviewGrid.Items.Cast<Finding>().First(x=>x.Target==m);
            ReviewGrid.ScrollIntoView(ReviewGrid.SelectedItem);
        });
    }
}
