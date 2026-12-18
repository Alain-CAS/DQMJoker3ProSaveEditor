using System.IO;
using System.Security.Cryptography;

namespace DQMJoker3Pro;

internal sealed record Change(string When,string What,string Was,string Now);
internal sealed record Specimen(uint Serial,byte[] Row)
{
    public uint Id=>BitConverter.ToUInt16(Row,24);
    public string Name=>System.Text.Encoding.Unicode.GetString(Row,0,22).TrimEnd('\0');
    public string Label=>(Lang.English ? $"{Species.Resolve(Id)?.Name??Id.ToString()} · {Name} · Lv. {Row[42]} · {((Row[61]&4)!=0?"★★":"+"+Row[56])} · No. {Serial}" : $"{Species.Resolve(Id)?.Name??Id.ToString()} · {Name} · Nv. {Row[42]} · {((Row[61]&4)!=0?"★★":"+"+Row[56])} · n.º {Serial}");
    public static bool Blank(byte[] r)=>r[52]==0 && r[53]==0 && r[58]==0 && r[59]==0 && (r[60]&252)==0 && (r[61]&251)==0 && r[62]==0 && r[63]==0;
    public static bool Typical(byte[] r)=>r[58] is >=128 and <=137 && r[61]<8 && r[62]==0;
    public static bool SameMark(byte[] a,byte[] b)=>a.AsSpan(52,2).SequenceEqual(b.AsSpan(52,2)) && a.AsSpan(58,6).SequenceEqual(b.AsSpan(58,6));
    public static Specimen[] Load(string filename)
    {
        var save=SaveData.ReadCopy(filename);
        return Enumerable.Range(0,500).Select(i=>0x3e8u+240u*(uint)i).Select(a=>new Specimen(save.ReadNumber(a,4),save.ReadValue(a+4,236)))
            .Where(s=>s.Id!=0&&s.Serial!=0).ToArray();
    }
    public byte[] OriginalPacket()
    {
        if(!Typical(Row)||!Species.CanStore(Id)||Row[42] is <1 or >120)
            throw new InvalidDataException((Lang.English ? "Unrecognised internal data or species outside the catalogue." : "Registro sin datos internos reconocibles o fuera del catálogo."));
        return Monster.PackRecord(Serial,Row);
    }
}

internal partial class SaveData
{
    internal HashSet<uint> Preserved=new();
    internal byte[]? Start;
    internal Dictionary<uint,Specimen>? Baseline;
    public List<Change> History {get;}=new();
    public void CompareWith(string path)
    {
        Baseline=path==""?null:Specimen.Load(path).GroupBy(x=>x.Serial).Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>g.Single());
    }
    void ResetLog(){pendingCodes.Clear();History.Clear();Preserved.Clear();Start=mBuffer?.ToArray();Baseline=null;}
    static Dictionary<int,string> fields=>new(){
        [0]=(Lang.English ? "Serial number" : "Serie"),[4]=(Lang.English ? "Nickname" : "Apodo"),[28]=(Lang.English ? "Species" : "Especie"),[30]=(Lang.English ? "Base HP" : "PV base"),[32]=(Lang.English ? "Base MP" : "PM base"),[34]=(Lang.English ? "Current HP" : "PV actuales"),[36]=(Lang.English ? "Current MP" : "PM actuales"),
        [38]=(Lang.English ? "Attack" : "Ataque"),[40]=(Lang.English ? "Defence" : "Defensa"),[42]=(Lang.English ? "Agility" : "Agilidad"),[44]=(Lang.English ? "Wisdom" : "Sabiduría"),[46]=(Lang.English ? "Level" : "Nivel"),[48]=(Lang.English ? "EXP" : "EXP"),[58]=(Lang.English ? "Free points" : "Puntos libres"),[60]=(Lang.English ? "Synthesis" : "Síntesis"),[65]=(Lang.English ? "★★ status" : "Estado ★★")
    };
    void Log(uint a,byte[] before)
    {
        if(mBuffer==null || before.AsSpan().SequenceEqual(mBuffer.AsSpan((int)a,before.Length)))return;
        var after=mBuffer.AsSpan((int)a,before.Length).ToArray();
        string label=$"0x{a:X}";bool name=false;
        if(a>=0x3e8 && a<0x3e8+500*240){
            int offset=((int)a-0x3e8)%240;
            UpdateEditedCode((int)a,offset,before);
            string field=offset switch{
                4 when before.Length==236=>(Lang.English ? "Full record" : "Registro completo"),
                >=68 and <86=>(Lang.English ? "Trait " : "Rasgo ")+((offset-68)/2+1),
                >=86 and <110=>(Lang.English ? "Tree " : "Árbol ")+((offset-86)/4+1)+((offset-86)%4==2?(Lang.English ? " · points" : " · puntos"):""),
                >=144 and <208=>(Lang.English ? "Pedigree +" : "Linaje +")+(offset-144),
                _=>fields.GetValueOrDefault(offset,(Lang.English ? "Block +" : "Bloque +")+offset)
            };
            name=offset==4&&before.Length<=24;
            label=(Lang.English ? $"Slot {(a-0x3e8)/240+1} · {field}" : $"Plaza {(a-0x3e8)/240+1} · {field}");
        }else if(a>=0x1e140&&a<0x1ea74){
            var info=Info.Instance();label=(Lang.English ? "Bag · " : "Bolsa · ")+(info.Search(info.Item,(a-0x1e140)/2)?.Name??label);
        }else if(a==0x1c8)label=(Lang.English ? "Gold" : "Dinero");
        string Value(byte[] v)=>name?System.Text.Encoding.Unicode.GetString(v).TrimEnd('\0'):v.Length switch{
            1=>v[0].ToString(),2=>BitConverter.ToUInt16(v).ToString(),4=>BitConverter.ToUInt32(v).ToString(),
            236=>(Species.Resolve(BitConverter.ToUInt16(v,24))?.Name??(Lang.English ? "Empty" : "Vacío"))+(Lang.English ? " · Lv. " : " · Nv. ")+v[42],
            _=>Convert.ToHexString(v.Take(12).ToArray())+(v.Length>12?"…":"")};
        History.Add(new(DateTime.Now.ToString("HH:mm:ss"),label,Value(before),Value(after)));
    }
}

internal partial class Monster
{
    public string CompareNote()
    {
        byte[] now=Data.ReadValue(mAddress,236);
        if(!Specimen.Typical(now)&&!EmptyPattern)return (Lang.English ? "Unusual data format · limited sample" : "Formato interno atípico · muestra limitada");
        byte[]? was=null;
        if(Data.Baseline!=null){
            var identical=Data.Baseline.Values.FirstOrDefault(x=>x.Serial!=Serial && x.Id==Type.Value && now.AsSpan().SequenceEqual(x.Row));
            if(identical!=null)return (Lang.English ? $"Risk · identical record with different serial number in backup (No. {identical.Serial} vs No. {Serial}). Check in game" : $"Riesgo · registro idéntico con otra serie en la copia (n.º {identical.Serial} frente a n.º {Serial}). Comprueba la validez en el juego");
            if(!Data.Baseline.TryGetValue(Serial,out var s))return (Lang.English ? "No unique serial in reference" : "Sin serie única en la referencia");
            if(s.Id!=Type.Value||!s.Row.AsSpan(140,64).SequenceEqual(now.AsSpan(140,64)))return (Lang.English ? "Different species or pedigree in reference" : "Referencia con otra especie o linaje");
            was=s.Row;
        }else if(Data.Start is {} start && BitConverter.ToUInt32(start,(int)mAddress-4)==Serial)
            was=start.AsSpan((int)mAddress,236).ToArray();
        if(was==null||was.SequenceEqual(now))return "";
        if(((was[61]^now[61])&4)!=0)return (Lang.English ? "★★ mode differs from reference. Check in game" : "Modalidad ★★ diferente de la referencia. Comprobar en el juego");
        var delta=new List<string>();
        int[] offsets=[24,26,28,34,36,38,40,42,44,56,128,130,132,134,136,138];
        string[] labels=[(Lang.English ? "species" : "especie"),(Lang.English ? "HP" : "PV"),(Lang.English ? "MP" : "PM"),(Lang.English ? "attack" : "ataque"),(Lang.English ? "defence" : "defensa"),(Lang.English ? "agility" : "agilidad"),(Lang.English ? "wisdom" : "sabiduría"),(Lang.English ? "level" : "nivel"),(Lang.English ? "EXP" : "EXP"),(Lang.English ? "synthesis" : "síntesis"),(Lang.English ? "HP seeds" : "sim. PV"),(Lang.English ? "MP seeds" : "sim. PM"),(Lang.English ? "ATK seeds" : "sim. ATQ"),(Lang.English ? "DEF seeds" : "sim. DEF"),(Lang.English ? "AGI seeds" : "sim. AGI"),(Lang.English ? "WIS seeds" : "sim. SAB")];
        uint V(byte[] r,int o)=>o switch{42 or 56=>r[o],44=>BitConverter.ToUInt32(r,o),_=>BitConverter.ToUInt16(r,o)};
        for(int i=0;i<offsets.Length;i++){
            int o=offsets[i];var old=V(was,o);var current=V(now,o);
            if(old!=current)delta.Add($"{labels[i]} {old} → {current}");
        }
        if(delta.Count>0 && CodeMatches())return (Lang.English ? "Code matches · " : "Código coherente · ")+string.Join(", ",delta);
        if(delta.Count>0 && Specimen.SameMark(was,now))return (Lang.English ? "Risk · outdated internal data · " : "Riesgo · datos internos sin actualizar · ")+string.Join(", ",delta);
        if(Data.Baseline!=null)return (Lang.English ? "Differs from backup · " : "Difiere de la copia · ")+(delta.Count>0?string.Join(", ",delta):(Lang.English ? "other fields" : "otros campos"));
        return "";
    }
}
