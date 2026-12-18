using System.IO;
namespace DQMJoker3Pro;

internal sealed record Seal(uint Address,uint Serial,uint Owner,uint Kind)
{
    public string Name => Gear.Item(Kind);
    public string Label => Serial==0 ? (Lang.English ? "— Empty —" : "— Vacío —") : $"#{Serial}   {Name}";
}
internal sealed record Gear(uint Address,uint Serial,uint Kind,uint Slots)
{
    static SaveData D=>SaveData.Instance();
    public static string Item(uint kind)=>Info.Instance().Search(Info.Instance().Item,kind)?.Name??$"ID {kind}";
    public string Name=>Item(Kind);
    public string Details=>string.Join("   ·   ",Kinds().Where(k=>k!=0).Select(k=>Item(k).Replace((Lang.English ? "Seal · " : "Sello · "),"")));
    uint[] Kinds()=>[D.ReadNumber(Address+8,2),D.ReadNumber(Address+10,2),D.ReadNumber(Address+12,2)];
    public static List<Gear> Inventory()
    {
        List<Gear> result=[];
        for(uint a=0x1ea74;a<0x1f0b4;a+=16)
        {
            uint serial=D.ReadNumber(a,4);
            if(serial!=0)result.Add(new(a,serial,D.ReadNumber(a+4,2),D.ReadNumber(a+6,1)));
        }
        return result;
    }
    public static List<Seal> Seals()
    {
        List<Seal> result=[];
        for(uint a=0x1f0b8;a<0x1f6f8;a+=16)
        {
            uint serial=D.ReadNumber(a,4);
            if(serial!=0)result.Add(new(a,serial,D.ReadNumber(a+4,4),D.ReadNumber(a+10,2)));
        }
        return result;
    }
    public Seal[] Assigned()
    {
        var pool=Seals().Where(s=>s.Owner==Serial).ToList();
        var result=new Seal[3];
        var kinds=Kinds();
        for(int i=0;i<3;i++)
        {
            if(kinds[i]==0){result[i]=new(0,0,0,0);continue;}
            var match=pool.FirstOrDefault(x=>x.Kind==kinds[i] && D.ReadNumber(x.Address+9,1)==i) ?? pool.FirstOrDefault(x=>x.Kind==kinds[i]);
            if(match==null)throw new InvalidDataException((Lang.English ? "Seal links do not match this accessory." : "Los sellos de esta pieza no coinciden con la tabla de vínculos."));
            result[i]=match;
            pool.Remove(match);
        }
        if(pool.Count>0 || Slots>3 || Inventory().Count(x=>x.Serial==Serial)!=1)
            throw new InvalidDataException((Lang.English ? "Unable to verify this accessory." : "No se puede confirmar la estructura de esta pieza."));
        return result;
    }
    public static bool IsSeal(uint id)=>id>=301 && id<=376 && Info.Instance().Item.Any(x=>x.Value==id);
    public static void Transform(Seal s,uint kind)
    {
        if(!IsSeal(kind)||s.Owner!=0||!Seals().Contains(s)||Seals().Count(x=>x.Serial==s.Serial)!=1)throw new InvalidDataException((Lang.English ? "Choose a free seal." : "Elige un sello libre."));
        D.WriteNumber(s.Address+10,2,kind);
        GearAudit.UpdateSeal(s.Address);
    }
    public void Apply(uint kind,uint[] serials)
    {
        if(kind<195 || kind>288 || !Info.Instance().Item.Any(x=>x.Value==kind) || !Inventory().Contains(this))
            throw new InvalidDataException((Lang.English ? "Unknown accessory." : "Accesorio no reconocido."));
        var old=Assigned();
        var all=Seals();
        if(serials.Length!=3 || serials.Skip((int)Slots).Any(x=>x!=0) ||
            serials.Where(x=>x!=0).Distinct().Count()!=serials.Count(x=>x!=0))
            throw new InvalidDataException((Lang.English ? "Respect the slot limit and use each seal only once." : "Respeta las ranuras y usa cada sello una sola vez."));
        List<Seal> next=[];
        foreach(uint uid in serials)
        {
            if(uid==0){next.Add(new(0,0,0,0));continue;}
            var matches=all.Where(s=>s.Serial==uid).ToArray();
            if(matches.Length!=1 || !IsSeal(matches[0].Kind) || (matches[0].Owner!=0 && matches[0].Owner!=Serial))
                throw new InvalidDataException((Lang.English ? "Seal already in use or invalid." : "El sello ya se usa en otro accesorio o no es válido."));
            next.Add(matches[0]);
        }
        if(old.Any(s=>s.Serial!=0 && all.Count(x=>x.Serial==s.Serial)!=1))
            throw new InvalidDataException(Lang.English?"Duplicate seal ID.":"Identificador de sello duplicado.");
        var copies=GearAudit.Wearers(Serial).ToArray();
        foreach(var s in old.Where(s=>s.Serial!=0 && !serials.Contains(s.Serial))){
            D.WriteNumber(s.Address+4,4,0);
            D.WriteNumber(s.Address+9,1,0);
            GearAudit.UpdateSeal(s.Address);
        }
        D.WriteNumber(Address+4,2,kind);
        for(int i=0;i<3;i++)
        {
            D.WriteNumber(Address+8+2*(uint)i,2,next[i].Kind);
            if(next[i].Serial!=0){
                D.WriteNumber(next[i].Address+4,4,Serial);
                D.WriteNumber(next[i].Address+9,1,(uint)i);
                GearAudit.UpdateSeal(next[i].Address);
            }
        }
        GearAudit.UpdateGear(Address);
        foreach(var copy in copies)D.WriteValue(copy.Address,D.ReadValue(Address,16));
    }
}
