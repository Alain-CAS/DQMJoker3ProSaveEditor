namespace DQMJoker3Pro;

internal sealed record DuoLine(string Label,string First,string Second,string Result);
internal static class Planner
{
    static string Name(uint id)=>Species.Resolve(id)?.Name??(id==0?(Lang.English ? "Unknown" : "Desconocido"):$"ID {id}");
    static string SkillName(uint id)=>Info.Instance().Search(Info.Instance().Skill,id)?.Name??$"ID {id}";
    public static string Describe(Monster m)=>(Lang.English ? $"{Name(m.Type.Value)} · {m.Name} · Lv. {m.Lv} · {m.PlusLabel} · {m.Squad} #{m.Serial}" : $"{Name(m.Type.Value)} · {m.Name} · Nv. {m.Lv} · {m.PlusLabel} · {m.Squad} #{m.Serial}");
    public static uint Plus(Monster a,Monster b)=>Math.Min(100u,a.Plus+b.Plus+((a.Lv+b.Lv) switch{<=30=>1u,<=75=>6u,_=>11u}));
    public static DuoLine[] Matrix(Monster a,Monster b)
    {
        if(a.Serial==b.Serial)throw new ArgumentException((Lang.English ? "Select two different monsters." : "Selecciona dos ejemplares distintos."));
        var rows=new List<DuoLine>();
        var x=a.SeedRows();var y=b.SeedRows();
        rows.Add(new((Lang.English ? "Level" : "Nivel"),a.Lv.ToString(),b.Lv.ToString(),"1"));
        rows.Add(new((Lang.English ? "Synthesis" : "Síntesis"),a.PlusLabel,b.PlusLabel,Plus(a,b)==100?"+100 / ★★":"+"+Plus(a,b)));
        for(int i=0;i<6;i++)rows.Add(new(x[i].Label,x[i].Base.ToString(),y[i].Base.ToString(),((x[i].Base+y[i].Base)/4).ToString()));
        var seed=x.Select((r,i)=>Math.Min(r.Limit,r.Gain+y[i].Gain)).ToArray();
        long cost=seed.Select((v,i)=>(long)v*(i is 0 or 2?2:1)).Sum();
        int remaining=(int)Math.Max(0,cost-600);
        var results=seed.Select(v=>v.ToString()).ToArray();
        foreach(var group in Enumerable.Range(0,6).Where(i=>seed[i]>0).GroupBy(i=>(int)seed[i]*(i is 0 or 2?2:1)).OrderBy(g=>g.Key)){
            if(remaining==0)break;
            int volume=group.Count()*group.Key;
            foreach(int i in group)results[i]=remaining>=volume?"0":group.Count()>1?(Lang.English ? "Variable" : "Variable"):((group.Key-remaining)/(i is 0 or 2?2.0:1)).ToString("0.#");
            remaining-=Math.Min(volume,remaining);
        }
        for(int i=0;i<6;i++)rows.Add(new((Lang.English ? "Seed " : "Sim. ")+x[i].Label,x[i].Gain.ToString(),y[i].Gain.ToString(),results[i]));
        rows.Add(new((Lang.English ? "Seed cost" : "Coste simientes"),a.SeedCost.ToString(),b.SeedCost.ToString(),cost>600?$"{cost} → 600":cost.ToString()));
        rows.Add(new((Lang.English ? "Free points" : "Puntos libres"),a.SkillPoint.ToString(),b.SkillPoint.ToString(),a.Skills.Concat(b.Skills).Any(s=>s.Point!=0)?(Lang.English ? "Based on trees" : "Según árboles"):((a.SkillPoint+b.SkillPoint)/2).ToString()));
        return rows.ToArray();
    }
    public static string Details(Monster a,Monster b)
    {
        string Parent(Monster m){
            var trees=m.Skills.Where(s=>s.ID!=0).Select(s=>$"{SkillName(s.ID)} ({s.Point})");
            return Describe(m)+(Lang.English ? "\nTraits · " : "\nRasgos · ")+string.Join(", ",m.TraitIds.Where(t=>t!=0).Select(Profile.Name))+
              (Lang.English ? "\nTrees · " : "\nÁrboles · ")+string.Join(", ",trees)+"\n"+Finding.Check(m).State+" · "+Finding.Check(m).Notes;
        }
        var keys=a.Skills.Concat(b.Skills).Select(s=>s.ID).Where(v=>v!=0).Distinct().Select(SkillName);
        var matches=Breeding.All.Values.SelectMany(z=>z.Formulas.Where(f=>f.Four?
            f.Fits(a.Ancestor(0,0),a.Ancestor(1,0),b.Ancestor(0,0),b.Ancestor(1,0)):f.Fits(a.Type.Value,b.Type.Value))
            .Select(f=>Name(z.Id)+(f.Origin=="D"?(Lang.English ? " (game)" : " (juego)"):f.Origin=="G"?"":(Lang.English ? " (alternative)" : " (alternativa)")))).Distinct().ToArray();
        return (a.Lv<10||b.Lv<10?(Lang.English ? "A parent is below level 10. Simulation only.\n" : "Algún progenitor no alcanza el nivel 10. Solo simulación.\n"):"")+
            (Lang.English ? "Matching recipes · " : "Recetas compatibles · ")+(matches.Length==0?(Lang.English ? "None documented. Generic combinations may exist." : "Ninguna documentada. Puede haber cruces genéricos."):string.Join(", ",matches))+
            (Lang.English ? "\nPossible parent trees · " : "\nÁrboles de los padres que puedes considerar · ")+string.Join(", ",keys)+
            (Lang.English ? "\nFinal selection and skill evolution depend on the game.\n\nA · " : "\nLa selección final y las evoluciones de habilidades dependen del juego.\n\nA · ")+Parent(a)+"\n\nB · "+Parent(b);
    }
    public static string Routes(uint target,Monster[] list)
    {
        var formulas=Breeding.All[target].Formulas;
        if(formulas.Length==0)return (Lang.English ? "No recipes found for this species. Check its entry for other sources." : "Sin recetas en el catálogo para esta especie. Consulta su ficha para buscar otras vías de obtención.");
        var owned=list.Where(m=>Species.All.ContainsKey(m.Type.Value)).OrderBy(m=>m.EmptyPattern).ThenByDescending(m=>m.Lv).ToArray();
        bool Accept(string part,Monster m)=>part==m.Type.Value.ToString()||part=="@"+Species.All[m.Type.Value].Family;
        string Part(string s)=>s.StartsWith('@')?(Lang.English ? "Family " : "Familia ")+s[1..]:Name(uint.Parse(s));
        var lines=new List<string>();
        foreach(var f in formulas){
            lines.Add(f.Label);
            if(f.Four){
                var pairs=new List<string>();
                for(int i=0;i<owned.Length;i++)for(int j=0;j<i;j++){
                    var a=owned[i];var b=owned[j];
                    if(a.Ancestor(0,0)==0||b.Ancestor(0,0)==0)continue;
                    if(f.Fits(a.Ancestor(0,0),a.Ancestor(1,0),b.Ancestor(0,0),b.Ancestor(1,0)))pairs.Add($"#{a.Serial} + #{b.Serial}");
                }
                lines.Add(pairs.Count>0?(Lang.English ? "Pairs with these grandparents · " : "Parejas con esos abuelos · ")+string.Join(", ",pairs.Take(20)):(Lang.English ? "Missing parents with this pedigree. The following are grandparents, not direct parents." : "Faltan progenitores con esa genealogía. Los siguientes son abuelos, no padres directos."));
            }
            var used=new HashSet<uint>();var parts=f.Parts;
            var found=new Monster?[parts.Length];
            foreach(int j in Enumerable.Range(0,parts.Length).OrderBy(j=>parts[j].StartsWith('@'))){
                found[j]=owned.FirstOrDefault(m=>!used.Contains(m.Serial)&&Accept(parts[j],m));
                if(found[j]!=null)used.Add(found[j]!.Serial);
            }
            for(int j=0;j<parts.Length;j++){
                if(found[j] is {} m)lines.Add((Lang.English ? "  Available · " : "  Disponible · ")+Describe(m)+" · "+Finding.Check(m).State);
                else lines.Add((Lang.English ? "  Missing · " : "  Falta · ")+Part(parts[j]));
            }
            if(!f.Four && found[0] is {} x && found[1] is {} y){
                lines.Add((Lang.English ? "  Estimated offspring · +" : "  Estimación de la cría · +")+Plus(x,y)+" · "+string.Join(" · ",Matrix(x,y).Skip(2).Take(6).Select(r=>r.Label+" "+r.Result)));
                if(x.Lv<10||y.Lv<10)lines.Add((Lang.English ? "  Raise both to at least level 10." : "  Sube ambos al nivel 10 como mínimo."));
            }
            var seen=new HashSet<uint>{target};
            void Expand(string part,int depth){
                if(depth>3||part.StartsWith('@')||!uint.TryParse(part,out uint id)||!seen.Add(id))return;
                var options=Breeding.All[id].Formulas.Select(r=>{
                    var pool=new HashSet<uint>(used);
                    var missing=new List<string>();var have=new List<string>();
                    foreach(var q in r.Parts.OrderBy(t=>t.StartsWith('@'))){
                        var pick=owned.FirstOrDefault(v=>!pool.Contains(v.Serial)&&Accept(q,v));
                        if(pick==null)missing.Add(q);else{pool.Add(pick.Serial);have.Add("#"+pick.Serial);}
                    }
                    return (r,missing,have);
                }).OrderBy(v=>v.missing.Count).ThenBy(v=>v.r.Origin).Take(2).ToList();
                foreach(var (r,missing,have) in options){
                    lines.Add(new string(' ',depth*3)+Name(id)+" ← "+r.Label+"\n"+new string(' ',depth*3)+
                        (have.Count==0?"":(Lang.English ? "Available " : "Disponibles ")+string.Join(", ",have)+" · ")+(missing.Count==0?(Lang.English ? "All components" : "Todos los componentes"):(Lang.English ? "Missing " : "Falta ")+string.Join(", ",missing.Select(Part))));
                    foreach(var v in missing)Expand(v,depth+1);
                }
            }
            for(int j=0;j<parts.Length;j++)if(found[j]==null)Expand(parts[j],1);
            lines.Add("");
        }
        return string.Join("\n",lines);
    }
}
