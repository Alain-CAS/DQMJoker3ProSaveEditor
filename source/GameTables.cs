namespace DQMJoker3Pro;

internal static class GameTables
{
    static readonly string[][] data=Profile.Read("GameHelp").ToArray();
    public static readonly Dictionary<uint,string[]> Items=data.Where(r=>r[0]=="I").ToDictionary(r=>uint.Parse(r[1]));
    static readonly Dictionary<uint,string[]> skills=data.Where(r=>r[0]=="S").ToDictionary(r=>uint.Parse(r[1]));
    static readonly Dictionary<uint,string[]> traits=data.Where(r=>r[0]=="F").ToDictionary(r=>uint.Parse(r[1]));
    static readonly uint[][] xp=Profile.Read("Experience").Select(r=>r.Select(uint.Parse).ToArray()).ToArray();
    static readonly Dictionary<uint,uint> curves=xp.Where(r=>r[0]!=0).ToDictionary(r=>r[0],r=>r[1]);
    static readonly uint[][] levels=xp.Where(r=>r[0]==0).ToArray();
    public static string SkillText(uint id)=>skills.TryGetValue(id,out var r)?(Lang.English ? $"Point cap · {r[2]}\n" : $"Máximo de puntos · {r[2]}\n")+Lang.Name("points"+id,r[3]).Replace('|','\n'):"";
    public static string TraitText(uint id)=>traits.TryGetValue(id,out var r)?Lang.Name("trait"+id,r[2]):Profile.Glossary.GetValueOrDefault(id)?.Description??Profile.Name(id);
    static readonly uint[][] points=Profile.Read("GamePoints").Select(r=>r.Select(uint.Parse).ToArray()).ToArray();
    public static uint Points(uint level)=>level is >=1 and <=120?points[level-1][2]:0;
    public static uint Threshold(uint id,uint lv)=>lv<120 && curves.TryGetValue(id,out uint c)?levels[lv][c]:0;
}
internal partial class Monster
{
    public string ExperienceNote()
    {
        if(Lv<1 || Lv>120 || GameTables.Threshold(Type.Value,1)==0)return "";
        var min=GameTables.Threshold(Type.Value,Lv-1);
        var next=GameTables.Threshold(Type.Value,Lv);
        if(Exp<min)return (Lang.English ? $"EXP below level {Lv} minimum · {Exp:N0} of {min:N0}" : $"EXP inferior al inicio de nivel {Lv} · {Exp:N0} de {min:N0}");
        if(Lv<LevelLimit && next!=0 && NextExp!=next)return (Lang.English ? $"EXP threshold mismatch · save {NextExp:N0} · game {next:N0}" : $"Umbral de EXP distinto del juego · guardado {NextExp:N0} · tabla {next:N0}");
        if(Lv<LevelLimit && next!=0 && Exp>=next)return (Lang.English ? $"EXP above level {Lv} range" : $"EXP por encima del intervalo del nivel {Lv}");
        return "";
    }
    public string ExperienceText()
    {
        if(Lv<1 || Lv>120 || GameTables.Threshold(Type.Value,1)==0)return (Lang.English ? "No EXP curve available." : "Sin curva para esta ficha.");
        var next=GameTables.Threshold(Type.Value,Lv);
        string target=Lv>=LevelLimit?(Lang.English ? "Level cap reached" : "Tope de nivel alcanzado"):(Lang.English ? $"Next level {next:N0} · {Math.Max(0L,(long)next-Exp):N0} remaining" : $"Siguiente nivel {next:N0} · faltan {Math.Max(0L,(long)next-Exp):N0}");
        return (Lang.English ? $"Current EXP {Exp:N0} · Level starts at {GameTables.Threshold(Type.Value,Lv-1):N0}\n{target}\nSaved threshold {NextExp:N0}\nSkill points by level · {GameTables.Points(Lv)} (excluding inheritance and extras)" : $"EXP actual {Exp:N0} · Inicio del nivel {GameTables.Threshold(Type.Value,Lv-1):N0}\n{target}\nUmbral del guardado {NextExp:N0}\nPuntos de habilidad acumulados según la tabla de nivel · {GameTables.Points(Lv)} (sin herencia ni extras)")+(ExperienceNote()==""?"":"\n"+ExperienceNote());
    }
}
