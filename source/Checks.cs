using System.ComponentModel;

namespace DQMJoker3Pro;

internal sealed class Stock : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public uint Id { get; }
    readonly NameValueInfo entry; public string Name=>entry.Name; public string CategoryLabel=>Lang.Text(Category);
    public uint Initial { get; }
    private uint Address => 0x1E140 + 2 * Id;
    string[] Row=>GameTables.Items[Id];
    public string Category=>Row[2];
    public uint Limit=>uint.Parse(Row[3]);
    public string Search=>Name+" "+entry.Spanish+" "+Row[4];
    public string Help=>(Limit==0?(Lang.English ? "Unknown cap · read only" : "Sin límite documentado · solo lectura"):(Lang.English ? $"Maximum {Limit}" : $"Máximo {Limit}"))+(Row[5] is "" or "-"?"":"   ·   "+Lang.Name("help"+Id,Row[5]));
    public bool Editable=>Limit>0 && Category is not ("Accesorios" or "Sellos" or "Sistema") && Initial<=Limit;
    public string Status => !Editable ? (Lang.English ? "Read only" : "Solo lectura") : Quantity != Initial ? (Lang.English ? "Modified" : "Modificado") : "";
    public Stock(NameValueInfo item)
    {
        Id = item.Value;
        entry = item;
        Initial = Quantity;
    }
    public uint Quantity
    {
        get => SaveData.Instance().ReadNumber(Address, 2);
        set
        {
            if (!Editable || value > Limit || value == Quantity) return;
            SaveData.Instance().WriteNumber(Address, 2, value);
            PropertyChanged?.Invoke(this,new(nameof(Quantity)));
            PropertyChanged?.Invoke(this,new(nameof(Status)));
        }
    }
}

internal sealed record Finding(Monster Target, string Display, string Rank, string Slots, string Cost, string Notes)
{
    public string State => Notes.Contains((Lang.English ? "Risk ·" : "Riesgo ·")) ? (Lang.English ? "High risk" : "Riesgo alto") : Notes.Length == 0 ? (Lang.English ? "No warnings" : "Sin avisos") : (Lang.English ? "Review" : "Revisar");
    public static Finding Check(Monster m)
    {
        var info = Info.Instance();
        var notes = new List<string>();
        var species = info.Search(info.Type, m.Type.Value);
        if (species == null) notes.Add((Lang.English ? $"Unknown species ({m.Type.Value})" : $"Especie desconocida ({m.Type.Value})"));
        var traits = m.Propertys.Select(p=>p.Value).ToArray();
        var size = traits[0];
        int extra = size switch {70 or 71=>0,72=>1,73=>2,74=>3,_=>-1};
        int maxSkills = m.AbilitySlots;
        int maxTraits = 3 + extra + (m.Plus >= 25 ? 1 : 0) + (m.Plus >= 50 ? 1 : 0) + (m.Plus >= 100 ? 1 : 0);
        int levelCap = m.LevelLimit;
        if(m.DoubleStar && m.Plus!=100)notes.Add((Lang.English ? "★★ flag requires +100" : "Marca ★★ con valor distinto de +100"));
        if(m.DoubleStar && m.Lv==120 && m.NextExp!=0)notes.Add((Lang.English ? $"Level 120 with nonzero EXP threshold · {m.Exp:N0} / {m.NextExp:N0} · check in game" : $"Nivel 120 con umbral de EXP no nulo · {m.Exp:N0} / {m.NextExp:N0} · comprobar en el juego"));
        if(m.Plus>100 || m.Lv>levelCap)notes.Add((Lang.English ? $"Level or synthesis exceeds limit · max {levelCap}. Check advanced mode" : $"Nivel o síntesis fuera del límite · máximo {levelCap}. Revisar modo avanzado"));
        else if (m.Lv < 1 || m.Lv > levelCap) notes.Add((Lang.English ? $"Level {m.Lv} outside 1–{levelCap}" : $"Nivel {m.Lv} fuera de 1–{levelCap}"));
        if (m.MaxHP == 0) notes.Add((Lang.English ? "Max HP is zero" : "PV máximos a cero"));
        if(m.ExperienceNote() is {Length:>0} xp)notes.Add(xp);
        notes.AddRange(m.DiagnosticNotes());
        if (m.NextExp > 0 && m.Exp >= m.NextExp && m.Lv < levelCap) notes.Add((Lang.English ? "EXP reaches or exceeds next threshold" : "Experiencia igual o superior al siguiente umbral registrado"));
        var active = traits.Where(x=>x!=0).ToArray();
        var skills = m.Skills.Where(s=>s.ID!=0).ToArray();
        if (extra < 0) notes.Add((Lang.English ? "Missing size in first trait" : "Falta un tamaño reconocido en el primer rasgo"));
        else
        {
            if (active.Length != maxTraits) notes.Add((Lang.English ? $"{active.Length} traits out of {maxTraits} expected for this size and synthesis" : $"Rasgos {active.Length} de {maxTraits} habituales para este tamaño y síntesis"));
            if (m.Skills.Skip(maxSkills).Any(s=>s.ID!=0)) notes.Add((Lang.English ? "Skill outside available slots" : "Habilidad fuera de las ranuras de este tamaño y modalidad"));
        }
        if (traits.Skip(1).Any(t=>t is >=70 and <=74)) notes.Add((Lang.English ? "Size outside first slot" : "Tamaño fuera de la primera posición"));
        if (active.Distinct().Count()!=active.Length) notes.Add((Lang.English ? "Duplicate traits" : "Rasgos repetidos"));
        if (skills.Select(s=>s.ID).Distinct().Count()!=skills.Length) notes.Add((Lang.English ? "Duplicate skills" : "Habilidades repetidas"));
        if (skills.Length==0) notes.Add((Lang.English ? "No skills" : "Sin habilidades"));
        if (m.Skills.Any(s=>s.ID==0 && s.Point!=0)) notes.Add((Lang.English ? "Points in empty slot" : "Hay puntos en una ranura vacía"));
        foreach(var s in skills)
            if (info.Search(info.Skill,s.ID)==null) notes.Add((Lang.English ? $"Unknown skill ({s.ID})" : $"Habilidad desconocida ({s.ID})"));
        foreach(var t in active)
            if (info.Search(info.Property,t)==null) notes.Add((Lang.English ? $"Unknown trait ({t})" : $"Rasgo desconocido ({t})"));
        var b=m.Estimate;
        if (!b.Complete) notes.Add((Lang.English ? "Partial cost. Missing reference data" : "Coste parcial. Faltan valores de referencia"));
        if (b.Standard>0 && b.Total>b.Advanced) notes.Add((Lang.English ? "Exceeds advanced budget" : "Supera incluso el presupuesto avanzado"));
        else if(!m.DoubleStar && b.Standard>0 && b.Total>b.Standard)notes.Add((Lang.English ? "Above normal cost. Check advanced unlock" : "Coste superior al normal. Comprobar el desbloqueo avanzado"));
        if (m.Reference is {Traits.Length:9} profile && !active.Contains(profile.Traits[1]))
            notes.Add((Lang.English ? "Missing fixed trait · " : "Falta el rasgo fijo de referencia · ")+Profile.Name(profile.Traits[1]));
        if (active.Count(t=>t is >=1 and <=7 or >=95 and <=98)>1)notes.Add((Lang.English ? "Multiple AI patterns" : "Varias pautas de acciones de IA"));
        if (active.Count(t=>t is >=75 and <=78)>1)notes.Add((Lang.English ? "Multiple metal bodies" : "Varios cuerpos metálicos"));
        if (active.Count(t=>t is >=250 and <=254)>1)notes.Add((Lang.English ? "Multiple hit counts" : "Varias cantidades de ataques seguidos"));
        if (active.Count(t=>t is >=134 and <=137)>1)notes.Add((Lang.English ? "Multiple turn order modifiers" : "Varios modificadores de orden de acción"));
        if (active.Count(t=>t is >=175 and <=184)>1)notes.Add((Lang.English ? "Multiple basic attack effects. Check combination" : "Varios efectos de ataque normal. Revisa la combinación"));
        if (active.Any(t=>t is >=95 and <=98))notes.Add((Lang.English ? "No growth reference for AI pattern" : "Patrón de IA sin referencia de crecimiento"));
        var limits=m.Limits();
        var higher=limits.Where(x=>x.Current>x.Actual).Select(x=>x.Stat).ToArray();
        if(higher.Length!=0)notes.Add((Lang.English ? "Above estimated cap · " : "Superan la estimación de crecimiento · ")+string.Join(", ",higher));
        if (species!=null && !Species.CanStore(m.Type.Value))notes.Add((Lang.English ? "Species outside playable catalogue" : "Especie fuera del catálogo jugable de referencia"));
        if ((m.Ancestor(0,0)==0)!=(m.Ancestor(1,0)==0))notes.Add((Lang.English ? "Missing parent" : "Falta un progenitor"));
        for(int i=0;i<2;i++)
        {
            if((m.Ancestor(i,1)==0)!=(m.Ancestor(i,2)==0))notes.Add((Lang.English ? $"Branch {i+1} has only one grandparent" : $"Rama {i+1} con un solo abuelo"));
            for(int j=0;j<3;j++)
                if(m.Ancestor(i,j)!=0 && !Species.All.ContainsKey(m.Ancestor(i,j)))notes.Add((Lang.English ? $"Unknown ancestor in branch {i+1}" : $"Antepasado sin identificar en rama {i+1}"));
        }
        string label = string.IsNullOrWhiteSpace(m.Name) ? $"ID {m.Type.Value}" : m.Name;
        return new(m, $"#{m.Serial} · {label} · {species?.Name ?? "?"}", m.PlusLabel,
            extra<0 ? "—" : $"{skills.Length}/{maxSkills}", b.Standard==0 ? "—" : $"{b.Value} / {b.Standard} / {b.Advanced}",
            string.Join(" · ",notes));
    }
}
