using System.IO;
namespace DQMJoker3Pro;

internal sealed record ManualRow(string Group,string Name,string Alias,string Category,string Mp,string Element,string Scope,string Limit,string Description,string Original,string Id)
{
    public string Search => $"{Name} {Alias} {Category} {Element} {Scope} {Description} {Id}";
    public string Facts=>string.Join("    ·    ",new[]{Category,Mp==""?"":(Lang.English ? "MP " : "PM ")+Mp,Element,Scope,Limit==""?"":(Lang.English ? "Limit " : "Límite ")+Limit,Id==""?"":"ID "+Id}.Where(t=>t!=""));
}
internal sealed record Profile(uint Id,uint[] Traits,string Tree,string Merge,string Partner,string Alternative,string Comparison,string English)
{
    public static IEnumerable<string[]> Read(string file)
    {
        using var r=new StreamReader(typeof(Profile).Assembly.GetManifestResourceStream(file)!);
        while(r.ReadLine() is string line)yield return line.Split('\t');
    }
    public static readonly Dictionary<uint,Profile> All=Read("Profiles").Select(c=>new Profile(uint.Parse(c[0]),
        c[1]==""?[]:c[1].Split(',').Select(uint.Parse).ToArray(),c[2],c[3],c[4],c[5],c[6],c[7])).ToDictionary(x=>x.Id);
    public static List<ManualRow> Book=>Lang.English?EnglishBook.Value:SpanishBook;
    static readonly Lazy<List<ManualRow>> EnglishBook=new(()=>Read("EnglishBook").Select(c=>new ManualRow(c[0],c[1],c[2],c[3],c[4],c[5],c[6],c[7],c[8].Replace('|','\n'),c[9],c[10])).ToList());
    static readonly List<ManualRow> SpanishBook=Read("Manual").Select(c=>new ManualRow(c[0],c[1],c[2],c[3],c[4],c[5],c[6],c[7],c[0]=="Árboles de habilidades"?c[8].Replace('|','\n'):c[8],c[9],c[10])).ToList();
    public static readonly Dictionary<uint,ManualRow> Glossary=SpanishBook.Where(x=>x.Id!="").GroupBy(x=>uint.Parse(x.Id)).ToDictionary(x=>x.Key,x=>x.First());
    public static string Name(uint id)=>Info.Instance().Search(Info.Instance().Property,id)?.Name??$"ID {id}";
    public static string Price(uint id)=>id==0?"":TraitCosts.Values.TryGetValue(id,out var n)?$"{n} pt":"? pt";
    public static int Extra(uint size)=>size switch{70 or 71=>0,72=>1,73=>2,74=>3,_=>-1};
    public static int Stages(uint plus)=>(plus>=25?1:0)+(plus>=50?1:0)+(plus>=100?1:0);
    public uint[] Natural(uint size,uint plus)
    {
        if(Traits.Length!=9 || Extra(size)<0 || plus>100)return [];
        int core=3+Extra(size);
        var list=Traits.Take(core).Concat(Traits.Skip(6).Take(Stages(plus))).ToArray();
        list[0]=size;
        if(list.Any(t=>t==0) || list.Distinct().Count()!=list.Length)return [];
        Array.Resize(ref list,9);
        return list;
    }
    public string Description
    {
        get
        {
            string[] labels=[(Lang.English ? "Size" : "Tamaño"),(Lang.English ? "Fixed" : "Fijo"),(Lang.English ? "Initial" : "Inicial"),"Mega","Giga",(Lang.English ? "Ultra-giant" : "Ultragiga"),"+25","+50","+100"];
            return string.Join("\n",new[]{Tree==""?"":(Lang.English ? "Natural tree · " : "Árbol natural · ")+Lang.Name("term"+Tree,Tree),
                Traits.Length==9?string.Join("\n",Traits.Select((v,i)=>$"{labels[i]} · {Name(v)}")):(Lang.English ? "Unverified traits" : "Rasgos sin verificar"),
                Merge==""?"":(Lang.English ? "\nCombo ability · " : "\nTécnica de combinación · ")+Lang.Name("term"+Merge,Merge),Partner==""?"":(Lang.English ? "Combo trait · " : "Rasgo de combinación · ")+Lang.Name("term"+Partner,Partner),
                Alternative==""?"":(Lang.English ? "\nAlternative spreadsheet recipe (unverified)\n" : "\nOtra receta de la hoja (sin verificar)\n")+Lang.Name("alt"+Id,Alternative),
                Comparison==""?"":"\n"+Comparison}.Where(x=>x!=""));
        }
    }
}

internal sealed record Budget(int Total,int Standard,bool Complete,int Used,int Slots)
{
    public int Advanced=>Standard*6/5;
    public string Value=>Complete?Total.ToString():Total+"*";
    public string Summary=>Standard==0?(Lang.English ? "Choose a size in the first row" : "Elige un tamaño en la primera fila"):(Lang.English ? $"Cost {Value}   ·   Normal {Standard}   ·   Advanced {Advanced}   ·   Traits {Used}/{Slots}" : $"Coste {Value}   ·   Normal {Standard}   ·   Avanzado {Advanced}   ·   Rasgos {Used}/{Slots}");
    public string Advice=>Standard==0?"":!Complete?(Lang.English ? "* Partial estimate. Some trait costs are unknown." : "* Estimación parcial. Hay rasgos sin coste conocido."):Total>Advanced?(Lang.English ? "Above both caps." : "Supera ambos límites."):Total>Standard?(Lang.English ? "Requires advanced budget." : "Requiere presupuesto avanzado."):(Lang.English ? $"{Standard-Total} normal and {Advanced-Total} advanced points left." : $"Quedan {Standard-Total} puntos normales y {Advanced-Total} avanzados.");
    public static Budget For(uint[] ids,uint plus)
    {
        var billed=ids.Skip(1).Where(x=>x!=0).ToArray();
        int n=Profile.Extra(ids[0]);
        return new(billed.Sum(x=>TraitCosts.Values.GetValueOrDefault(x)),n switch{0=>30,1=>40,2=>45,3=>50,_=>0},
            billed.All(TraitCosts.Values.ContainsKey),ids.Count(x=>x!=0),3+n+Profile.Stages(plus));
    }
}
internal partial class Monster
{
    public uint[] TraitIds=>Propertys.Select(x=>x.Value).ToArray();
    public Profile? Reference=>Profile.All.GetValueOrDefault(Type.Value);
    public Budget Estimate=>Budget.For(TraitIds,Plus);
    public string LiveSummary=>Estimate.Summary;
    public string LiveAdvice=>DoubleStar && Estimate.Complete ? (Lang.English ? $"★★ · Trait balance {Estimate.Advanced-Estimate.Total} points" : $"★★ · Saldo de rasgos {Estimate.Advanced-Estimate.Total} puntos") : Estimate.Advice;
    public string FixedLabel=>Reference is {Traits.Length:9}?(Lang.English ? "Fixed species trait · " : "Fijo de la especie · ")+Profile.Name(Reference.Traits[1]):(Lang.English ? "Unconfirmed fixed trait" : "Rasgo fijo sin confirmar");
    public uint[] Restoration()
    {
        var ids=Reference?.Natural(Propertys[0].Value,Plus)??[];
        if(ids.Length!=9)return [];
        // Algunos registros conservan huecos entre los rasgos de tamaño y los de síntesis.
        var old=TraitIds;
        if(old.Count(t=>t!=0)==ids.Count(t=>t!=0) && old[1]!=0 && old[2]!=0)
        {
            int cursor=0;
            return old.Select(v=>v==0?0u:ids[cursor++]).ToArray();
        }
        return ids;
    }
    public void RestoreNatural()
    {
        var next=Restoration();
        if(next.Length!=9)throw new InvalidDataException((Lang.English ? "Check species, size and synthesis." : "Comprueba la especie, el tamaño y la síntesis."));
        for(int i=1;i<9;i++)if(Propertys[i].Value!=next[i])Propertys[i].Value=next[i];
    }
    void RefreshCosts()
    {
        foreach(var name in new[]{nameof(Body),nameof(BodyLabel),nameof(SizeWarning),nameof(StatMeters),nameof(LiveSummary),nameof(LiveAdvice),nameof(FixedLabel),nameof(StageInfo),nameof(ShownSkills)})
            PropertyChanged?.Invoke(this,new(name));
    }
}
