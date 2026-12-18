using System.Buffers.Binary;
using System.IO;
using System.Security.Cryptography;
using System.Text;
namespace DQMJoker3Pro;

internal partial class Monster
{
    public int Position
    {
        get
        {
            uint serial=Serial;
            if(serial!=0)
                for(int i=0;i<8;i++)
                    if(Data.ReadNumber(0x3c0u+4u*(uint)i,4)==serial)return i;
            return 8+(int)Slot;
        }
    }
    public string Squad=>Position switch{<4=>(Lang.English ? "Active" : "Titular"),<8=>(Lang.English ? "Substitute" : "Suplente"),_=>(Lang.English ? "Reserve" : "Reserva")};
}

internal sealed record Formula(string Origin,string[] Parts)
{
    public bool Four=>Parts.Length==4;
    public string Label=>(Origin=="D"?(Lang.English ? "Game" : "Juego"):Origin=="G"?(Lang.English ? "Guide" : "Guía"):(Lang.English ? "Unverified alternative" : "Alternativa sin verificar"))+(Four?(Lang.English ? " · Grandparents · " : " · Abuelos · "):(Lang.English ? " · Parents · " : " · Padres · "))+
        string.Join(" + ",Parts.Select(x=>x.StartsWith('@')?(Lang.English ? "Family " : "Familia ")+Lang.Text(x[1..]):Species.All[uint.Parse(x)].Name));
    public bool Fits(params uint[] ids)
    {
        if(ids.Length!=Parts.Length || ids.Any(x=>!Species.All.ContainsKey(x)))return false;
        bool Match(int i,int mask)
        {
            if(i==Parts.Length)return true;
            for(int j=0;j<ids.Length;j++)
            {
                if((mask&(1<<j))!=0)continue;
                if((Parts[i]==ids[j].ToString()||Parts[i]=="@"+Species.All[ids[j]].Family) && Match(i+1,mask|(1<<j)))return true;
            }
            return false;
        }
        return Match(0,0);
    }
    public uint[] Resolve(uint child)=>Parts.Select(x=>x.StartsWith('@')?
        Species.All.Values.First(s=>s.Family==x[1..] && s.Id!=child).Id:uint.Parse(x)).ToArray();
}

internal sealed record Breeding(uint Id,uint Skill,Formula[] Formulas)
{
    public static readonly Dictionary<uint,Breeding> All=Profile.Read("Recipes").Select(c=>
        new Breeding(uint.Parse(c[0]),uint.Parse(c[1]),c.Skip(2).Select(v=>{
            var p=v.Split('|');return new Formula(p[0],p[1..]);}).ToArray())).ToDictionary(x=>x.Id);
    static Formula? Pair(uint species,uint a,uint b)=>All[species].Formulas.FirstOrDefault(x=>x.Fits(a,b));
    public static uint[] Grandparents(uint parent)
    {
        var formula=All.GetValueOrDefault(parent)?.Formulas.FirstOrDefault(x=>!x.Four && x.Origin is "D" or "G");
        return formula?.Resolve(parent)??[0u,0u];
    }
    public uint[] Suggest(int index)
    {
        if(index<0)return new uint[6];
        var f=Formulas[index];var ids=f.Resolve(Id);
        if(!f.Four)return [ids[0],..Grandparents(ids[0]),ids[1],..Grandparents(ids[1])];
        uint Parent(uint a,uint b)=>All.Keys.FirstOrDefault(k=>k!=Id && Pair(k,a,b)?.Origin is "D" or "G",a);
        return [Parent(ids[0],ids[1]),ids[0],ids[1],Parent(ids[2],ids[3]),ids[2],ids[3]];
    }
    public static void Check(uint[] line)
    {
        if(line.Length!=6||line.Any(i=>i!=0&&!Species.All.ContainsKey(i)))throw new InvalidDataException((Lang.English ? "Unknown ancestor species." : "Especie de antepasado no reconocida."));
        if((line[0]==0)!=(line[3]==0))throw new InvalidDataException((Lang.English ? "Select both parents or neither." : "Selecciona ambos padres o ninguno."));
        foreach(int i in new[]{0,3})
            if((line[i+1]==0)!=(line[i+2]==0)||line[i]==0&&line[i+1]!=0)
                throw new InvalidDataException((Lang.English ? "Complete each pair of grandparents or leave both blank. Each branch requires a parent." : "Completa la pareja de abuelos de cada rama o deja ambas casillas vacías. Cada rama necesita su progenitor."));
    }
    public string Assess(uint[] line)
    {
        Check(line);
        if(line[0]==0)return (Lang.English ? "No pedigree. Origin unverified." : "Sin genealogía. La vía de obtención de esta especie queda sin comprobar.");
        var f=Formulas.FirstOrDefault(x=>x.Four?x.Fits(line[1],line[2],line[4],line[5]):x.Fits(line[0],line[3]));
        string status=f==null?(Lang.English ? "Combination missing from available recipes." : "La combinación no figura en las recetas disponibles."):
            (f.Origin=="D"?(Lang.English ? "Matches the game table" : "Coincide con la tabla del juego"):f.Origin=="G"?(Lang.English ? "Matches the guide" : "Coincide con la guía"):(Lang.English ? "Only matches an unverified alternative" : "Solo coincide con una alternativa sin verificar"))+(f.Four?(Lang.English ? " through all four grandparents." : " por los cuatro abuelos."):(Lang.English ? " through both parents." : " por los dos padres."));
        foreach(int i in new[]{0,3})
        {
            var branch=line[i+1]==0?(Lang.English ? "no grandparents" : "sin abuelos"):Pair(line[i],line[i+1],line[i+2])?.Origin switch{
                "D"=>(Lang.English ? "in-game pair" : "pareja del juego"),"G"=>(Lang.English ? "guide pair" : "pareja de la guía"),"H"=>(Lang.English ? "unverified alternative" : "alternativa sin verificar"),_=>(Lang.English ? "unconfirmed pairing" : "cruce sin confirmar")};
            status+=$"\n{Species.All[line[i]].Name} · {branch}";
        }
        return status;
    }
    public static string Short(uint id)
    {
        string n=Species.All[id].Name;
        return n[..Math.Min(n.Length,11)].Trim();
    }
    public Draft Plan(string name,uint[] line,uint skill)=>PlanStage(name,line,skill,false);
    public Draft PlanStage(string name,uint[] line,uint skill,bool advanced)=>PlanSized(name,line,skill,advanced,Profile.All[Id].Traits[0]);
    public Draft PlanSized(string name,uint[] line,uint skill,bool advanced,uint size)
    {
        Check(line);
        name=name.Trim();
        if(name.Length is 0 or >11 || name.Any(char.IsControl)||name.Any(char.IsSurrogate))throw new InvalidDataException((Lang.English ? "Use a nickname of 1 to 11 characters." : "Usa un apodo de 1 a 11 caracteres."));
        var info=Info.Instance();
        var tree=info.Search(info.Skill,skill);
        if(skill==0||tree==null)throw new InvalidDataException((Lang.English ? "Select a valid skill tree." : "Selecciona un árbol de habilidades válido."));
        var sp=Species.All[Id];var pf=Profile.All[Id];
        uint plus=line[0]==0?0u:1u+(line[1]!=0?1u:0u)+(line[4]!=0?1u:0u);
        if(advanced)plus=100;
        if(!Monster.AllowedTrait(0,size))throw new InvalidDataException(Lang.English?"Choose a size.":"Selecciona un tamaño.");
        var traits=pf.Natural(size,plus);
        string warning=advanced?(Lang.English ? "Manual ★★. Level cap 120. Pedigree and eligibility unverified.\n" : "★★ manual. Nivel máximo 120. El linaje propuesto no garantiza la síntesis ni la validez.\n"):"";
        if(traits.Length==0)
        {
            traits=pf.Traits.Take(3+Profile.Extra(size)).Concat(pf.Traits.Skip(6).Take(Profile.Stages(plus))).ToArray();
            traits[0]=size;
            Array.Resize(ref traits,9);
            warning=(Lang.English ? "Provisional traits. Species reference is ambiguous.\n" : "Rasgos provisionales. La referencia de esta especie es ambigua.\n");
        }
        if(skill!=Skill)warning+=(Lang.English ? "Selected tree unverified for this species.\n" : "El árbol elegido no se ha verificado para esta especie.\n");
        // Aproximación inicial, no una curva de crecimiento extraída del juego.
        var stats=sp.Base.Select(v=>(uint)Math.Max(1,v/100)).ToArray();
        if(size==70)for(int i=0;i<6;i++)stats[i]=Math.Max(1u,stats[i]*4/5);
        if(size>=72){stats[0]=stats[0]*(size-69)/2;stats[1]=stats[1]*(size==72?14u:size==73?17u:20u)/10;}
        uint metal=traits.FirstOrDefault(t=>t is >=75 and <=78);
        if(metal!=0)stats[0]=Math.Max(1u,stats[0]/(metal-73));
        var b=Budget.For(traits,plus);
        if(Monster.BudgetWarning(traits,plus,advanced) is {Length:>0} issue)warning+="⚠ "+issue+"\n";
        string preview=Monster.BodyText(size)+(Lang.English?" spaces":" plazas")+"\n"+(Lang.English ? $"Level 1 · +{plus} · {tree.Name} (0 points)\nHP {stats[0]}   MP {stats[1]}   ATK {stats[2]}   DEF {stats[3]}   AGI {stats[4]}   WIS {stats[5]}\n" : $"Nivel 1 · +{plus} · {tree.Name} (0 puntos)\nPV {stats[0]}   PM {stats[1]}   ATQ {stats[2]}   DEF {stats[3]}   AGI {stats[4]}   SAB {stats[5]}\n")+
            string.Join(" · ",traits.Where(t=>t!=0).Select(Profile.Name))+"\n"+b.Summary+"\n"+warning+Assess(line);
        byte[] raw=new byte[236];
        void Put(int index,uint value)=>BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(index),checked((ushort)value));
        void Text(int index,string value)=>Encoding.Unicode.GetBytes(value).CopyTo(raw,index);
        Text(0,name);Put(24,Id);Put(26,stats[0]);Put(28,stats[1]);
        for(int i=0;i<6;i++)Put(30+2*i,stats[i]);
        raw[42]=1;Put(48,GameTables.Threshold(Id,1));raw[56]=(byte)plus;raw[57]=(byte)(line[0]==0?0:line[1]!=0||line[4]!=0?2:1);if(advanced)raw[61]|=4;
        for(int i=0;i<9;i++)Put(64+2*i,traits[i]);
        Put(82,skill);
        foreach(int k in new[]{0,3})
        {
            if(line[k]==0)continue;
            int p=k==0?140:172;
            Put(p,line[k]);Text(p+2,Short(line[k]));Put(p+26,line[k+1]);Put(p+28,line[k+2]);
            Put(p+30,line[k+1]==0?1u:2u);
        }
        return new Draft(preview,[.."J3PMON01"u8,..raw,..SHA256.HashData(raw)]);
    }
}
internal sealed record Draft(string Summary,byte[] Packet);
