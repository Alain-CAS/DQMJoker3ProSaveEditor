using System.IO;
using System.Security.Cryptography;
using System.Buffers.Binary;
using System.Text;
namespace DQMJoker3Pro;

internal sealed record Species(uint Id,int Number,string Rank,int[] Base,uint Picture,string Family,int Page,string English,string SpanishDetails,uint[] Aliases)
{
    public string Details=>Lang.Name("details"+Id,SpanishDetails).Replace("\\n","\n");
    public string SearchNames=>Name+" "+English+" "+Family+" "+Lang.Text(Family)+" "+Info.Instance().Search(Info.Instance().Type,Id)?.Spanish;
    public string Extended => Profile.All[Id].Description;
    public string Source => (Lang.English ? $"Oscar Brock’s guide · p. {Page} · ID {Picture}" : $"Guía de Oscar Brock · pág. {Page} · ID {Picture}");
    public string Subtitle => (Lang.English ? $"{Lang.Text(Family)}   ·   Rank {Rank}" : $"{Family}   ·   Rango {Rank}");
    static readonly Dictionary<uint,Species> lookup = new();
    public static Species? Resolve(uint id)=>lookup.GetValueOrDefault(id);
    public static bool CanStore(uint id)=>All.ContainsKey(id)||id is 876 or 877 or 878;
    public string Name => Info.Instance().Search(Info.Instance().Type,Id)?.Name ?? $"ID {Id}";
    public string Label => $"{Name}  ·  {Id}";
    public bool Owned => SaveData.Instance().ReadBit(0x1FC7C+Id/8, Id%8);
    public bool Encounter => SaveData.Instance().ReadBit(0x1FCFC+Id/8, Id%8);
    public string Observed => Encounter ? (Lang.English ? "Yes" : "Sí") : "—";
    public void SetEncounter(bool on) => SaveData.Instance().WriteBit(0x1FCFC+Id/8,Id%8,on);
    public bool AlternativeOnly=>!Owned && Aliases.Any(i=>SaveData.Instance().ReadBit(0x1FC7C+i/8,i%8));
    public string State => Owned ? (Lang.English ? "Registered" : "Registrado") : AlternativeOnly?(Lang.English ? "Alternate ID" : "ID alternativo"):(Lang.English ? "Missing" : "Pendiente");
    public void Register(bool on) => SaveData.Instance().WriteBit(0x1FC7C+Id/8,Id%8,on);
    public static readonly Dictionary<uint,Species> All = Load();
    private static Dictionary<uint,Species> Load()
    {
        using var r=new StreamReader(typeof(Species).Assembly.GetManifestResourceStream("Catalog")!);
        var map=new Dictionary<uint,Species>();
        while (r.ReadLine() is string line)
        {
            var c=line.Split('\t');
            var id=uint.Parse(c[0]);
            var sp=new Species(id,int.Parse(c[1]),c[2],c.Skip(3).Take(6).Select(int.Parse).ToArray(),
                uint.Parse(c[9]),c[10],int.Parse(c[11]),c[12],c[13].Replace("\\n","\n"),
                c[14].Split(',',StringSplitOptions.RemoveEmptyEntries).Select(uint.Parse).ToArray());
            map.Add(id,sp);
            lookup.Add(id,sp);
            foreach(uint alias in sp.Aliases)lookup.Add(alias,sp);
        }
        return map;
    }
}
internal sealed record Ceiling(string Stat,uint Current,int Base,int Actual,int Full,int Advanced);
internal partial class Monster
{
    private static SaveData Data => SaveData.Instance();
    public uint Serial => Data.ReadNumber(mAddress-4,4);
    public uint Slot => (mAddress-0x3ec)/240;
    public uint Ancestor(int branch,int pos) => Data.ReadNumber(Branch(branch)+(pos switch{0=>0u,1=>26u,2=>28u,_=>throw new ArgumentException()}),2);
    private uint Branch(int branch)=>branch is 0 or 1 ? mAddress+140+(uint)branch*32 : throw new ArgumentException();
    public string ParentName(int branch)=>Data.ReadText(Branch(branch)+2,22);
    public void WriteFamily(uint[] ids,string[] names)
    {
        if(ids.Length!=6||names.Length!=2)throw new ArgumentException();
        for(int i=0;i<2;i++)
        {
            int k=3*i;
            if(names[i].Length>11 || names[i].Any(char.IsControl) || names[i].Any(char.IsSurrogate))
                throw new InvalidDataException((Lang.English ? "Check parent nicknames." : "Comprueba los apodos de los progenitores."));
            if(ids[k]==0 && (ids[k+1]!=0||ids[k+2]!=0||names[i].Length!=0))
                throw new InvalidDataException((Lang.English ? "A branch without a parent cannot have grandparents or a nickname." : "No puede haber abuelos ni apodo en una rama sin progenitor."));
            for(int j=0;j<3;j++)
                if(ids[k+j]!=0 && !Species.All.ContainsKey(ids[k+j]) && ids[k+j]!=Ancestor(i,j))
                    throw new InvalidDataException((Lang.English ? "Unknown ancestor species." : "Especie de antepasado no reconocida."));
        }
        if((ids[0]==0)!=(ids[3]==0))throw new InvalidDataException((Lang.English ? "Select both parents or clear both branches." : "Selecciona ambos progenitores o vacía las dos ramas."));
        for(int i=0;i<2;i++)
        {
            uint p=Branch(i);
            int k=i*3;
            Data.WriteNumber(p,2,ids[k]);
            if(ParentName(i)!=names[i])Data.WriteText(p+2,24,names[i]);
            Data.WriteNumber(p+26,2,ids[k+1]);
            Data.WriteNumber(p+28,2,ids[k+2]);
            // El último par de bytes se conserva. No inferimos su significado.
        }
    }

    private static readonly int[][] Actions = {
        [90,80,80,70,65,60,55], [85,70,70,55,48,40,33],
        [93,86,86,79,76,72,69], [90,79,79,69,63,58,53],
        [94,88,88,82,79,76,73], [91,82,82,73,69,64,60],
        [95,90,90,85,83,80,78], [93,85,85,78,74,70,66]
    };
    public List<Ceiling> Limits()=>LimitsFor(TraitIds);
    List<Ceiling> LimitsFor(uint[] ids)
    {
        if(Species.Resolve(Type.Value) is not Species sp||sp.Base.Length!=6)return [];
        var ts=ids.Select(t=>(int)t).ToArray();
        int size=ts[0];
        var ai=ts.Where(t=>t is >=1 and <=7).ToArray();
        var metal=ts.Where(t=>t is >=75 and <=78).ToArray();
        if(size<70 || size>74 || ai.Length>1 || metal.Length>1 || ts.Any(t=>t is >=95 and <=98))return [];
        bool heavy=metal.FirstOrDefault()>=76;
        string[] labels=[(Lang.English ? "HP" : "PV"),(Lang.English ? "MP" : "PM"),(Lang.English ? "Attack" : "Ataque"),(Lang.English ? "Defence" : "Defensa"),(Lang.English ? "Agility" : "Agilidad"),(Lang.English ? "Wisdom" : "Sabiduría")];
        uint[] current=[MaxHP,MaxMP,Offense,Defense,Speed,Wise];
        List<Ceiling> rows=[];
        for(int i=0;i<6;i++)
        {
            decimal v=sp.Base[i];
            if(size==70)v*=0.8m;
            else if(size>71 && i<2)v*=i==0 ? 1m+0.5m*(size-71) : size switch{72=>1.4m,73=>1.7m,_=>2m};
            if(i==0)
            {
                v*=metal.FirstOrDefault() switch {75=>0.5m,76=>0.33m,77=>0.25m,78=>0.2m,_=>1m};
                if(ts.Contains(158))v*=0.88m;
                if(ts.Contains(159))v*=0.75m;
            }
            if(ai.Length>0 && (!heavy || i is not (3 or 4)))
                v*=Actions[Math.Max(0,size-71)*2+(heavy?1:0)][ai[0]-1]/100m;
            int Cap(decimal scale){
                // Observed in game for normal-sized double-star tanks. Keep other estimates unchanged.
                if(i==0 && scale==1.1m && size==71 && ai.Length==0 && ts.Contains(158) && ts.Contains(159)){
                    if(Type.Value==528 && ts.Contains(78))return 289;
                    if(Type.Value==41 && ts.Contains(77))return 181;
                }
                return (int)decimal.Ceiling(v*scale);
            }
            rows.Add(new(labels[i],current[i],sp.Base[i],Cap(DoubleStar?1.1m:Plus<100?0.75m:1m),Cap(1),Cap(1.1m)));
        }
        return rows;
    }
    public byte[] Package()
    {
        // Excluye el número de serie local y la cabecera de la partida.
        byte[] payload=Data.ReadValue(mAddress,236);
        return [.. "J3PMON01"u8, .. payload, .. SHA256.HashData(payload)];
    }
    public byte[] ExportWithSerial()=>PackRecord(Serial,Data.ReadValue(mAddress,236));
    public static byte[] PackRecord(uint serial,byte[] payload)
    {
        if(serial is 0 or uint.MaxValue || payload.Length!=236)throw new InvalidDataException((Lang.English ? "Unsupported serial or record." : "Serie o registro no compatible."));
        byte[] record=new byte[240];
        BinaryPrimitives.WriteUInt32LittleEndian(record,serial);
        payload.CopyTo(record,4);
        return [.."J3PMON02"u8,..record,..SHA256.HashData(record)];
    }
    public static HashSet<uint> Occupied()
    {
        var ids=new HashSet<uint>{0,uint.MaxValue};
        for(uint i=0;i<500;i++)ids.Add(Data.ReadNumber(0x3e8+240*i,4));
        for(uint i=0;i<8;i++)ids.Add(Data.ReadNumber(0x3c0+4*i,4));
        return ids;
    }
    public static uint PacketSerial(byte[] package)
    {
        if(package.Length==280 && package.AsSpan(0,8).SequenceEqual("J3PMON02"u8) &&
            SHA256.HashData(package.AsSpan(8,240)).AsSpan().SequenceEqual(package.AsSpan(248)))
        {
            uint serial=BinaryPrimitives.ReadUInt32LittleEndian(package.AsSpan(8));
            if(serial is 0 or uint.MaxValue)throw new InvalidDataException((Lang.English ? "Reserved serial number." : "Serie reservada."));
            if(Occupied().Contains(serial))throw new InvalidDataException((Lang.English ? $"Serial {serial} already in use in this save or party. No monster added." : $"La serie {serial} ya está ocupada en la partida o en el equipo. No se ha añadido ningún ejemplar."));
            return serial;
        }
        if(package.Length==276 && package.AsSpan(0,8).SequenceEqual("J3PMON01"u8) &&
            SHA256.HashData(package.AsSpan(8,236)).AsSpan().SequenceEqual(package.AsSpan(244)))return 0;
        throw new InvalidDataException((Lang.English ? "Damaged or incompatible monster file." : "Archivo de monstruo dañado o de otra versión."));
    }
    public static Monster Insert(byte[] package)=>InsertImpl(package,false);
    public static Monster InsertNew(byte[] package)=>InsertImpl(package,true);
    static Monster InsertImpl(byte[] package,bool create)
    {
        uint requested=PacketSerial(package);
        var payload=requested==0?package[8..244]:package[12..248];
        uint id=BinaryPrimitives.ReadUInt16LittleEndian(payload.AsSpan(24));
        if(!Species.CanStore(id)||payload[42] is <1 or >120)
            throw new InvalidDataException((Lang.English ? "Unsupported species or level." : "La especie o el nivel no pertenecen al catálogo compatible."));
        uint free=0, last=Data.ReadNumber(0x3bc,4);
        for(uint i=0;i<500;i++)
        {
            uint addr=0x3e8+i*240;
            uint serial=Data.ReadNumber(addr,4);
            last=Math.Max(last,serial);
            if(free==0 && serial==0 && Data.ReadValue(addr,240).All(b=>b==0))free=addr;
        }
        for(uint i=0;i<8;i++)
        {
            uint member=Data.ReadNumber(0x3c0+4*i,4);
            if(member!=uint.MaxValue && member!=0)last=Math.Max(last,member);
        }
        if(free==0 || (requested==0 && last>=uint.MaxValue-1))throw new InvalidDataException((Lang.English ? "No empty slot with an available ID." : "No hay una plaza vacía con identificador disponible."));
        uint next=requested==0?last+1:requested;
        if(create && requested==0)payload=WithCode(next,payload);
        Data.WriteValue(free+4,payload);
        Data.WriteNumber(free,4,next);
        Data.WriteNumber(0x3bc,4,Math.Max(last,next));
        Data.WriteBit(0x1FC7C+id/8,id%8,true);
        if(requested!=0)Data.Preserved.Add(requested);
        return new Monster(free+4);
    }
}
